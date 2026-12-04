// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AXPlayer.App.Audio;
using AXPlayer.App.Config;
using AXPlayer.App.Extensions;
using AXPlayer.App.Graphics;
using AXPlayer.App.Graphics.Containers;
using AXPlayer.App.Graphics.UserInterface;
using AXPlayer.App.Graphics.Videos;
using AXPlayer.App.Input.Binding;
using AXPlayer.App.Localisation;
using AXPlayer.App.Online;
using AXPlayer.App.Overlays;
using AXPlayer.App.Overlays.OSD;
using AXPlayer.App.Utils;
using osu.Framework;
using osu.Framework.Allocation;
using osu.Framework.Audio.Track;
using osu.Framework.Extensions;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Input.Events;
using osu.Framework.Logging;
using osu.Framework.Threading;
using osuTK.Graphics;
using YoutubeExplode.Converter;
using YoutubeExplode.Videos.ClosedCaptions;
using YoutubeExplode.Videos.Streams;
using static AXPlayer.App.Graphics.Videos.YouTubeVideoPlayer.KeyBindingAnimations;
using Language = AXPlayer.App.Localisation.Language;

namespace AXPlayer.App.Screens
{
    public partial class MainAppView
    {
        /// <summary>
        /// The file name used for the cached audio of a video. Desktop hosts convert the audio to OGG,
        /// which BASS decodes reliably. Mobile hosts download the original MP4/AAC stream instead,
        /// since they cannot execute an external ffmpeg.
        /// </summary>
        private string getCachedAudioFileName() => app.SupportsExternalMediaTools ? "audio.ogg" : "audio.m4a";

        private string getCachedAudioFile(string id) => MediaCache.TryGetFile(MediaCacheKind.AudioStream, id, out string path) ? path : null;

        /// <summary>
        /// The cached video file of a video, or <c>null</c> when it has not been cached.
        /// </summary>
        private string getCachedVideoFile(string id) => MediaCache.TryGetFile(MediaCacheKind.VideoStream, id, out string path) ? path : null;

        /// <summary>
        /// Whether everything a load of the given type needs is already on disk, so a failed refresh does
        /// not have to take the video down.
        /// </summary>
        private bool hasCachedMedia(string id, LoadType loadType)
        {
            bool hasAudio = MediaCache.TryGetFile(MediaCacheKind.AudioStream, id, out _);
            bool hasVideo = MediaCache.TryGetFile(MediaCacheKind.VideoStream, id, out _);

            return loadType switch
            {
                LoadType.Full => hasAudio && hasVideo,
                LoadType.AudioOnly => hasAudio,
                LoadType.VideoOnly => hasVideo,
                _ => false,
            };
        }

        /// <summary>
        /// Picks an audio stream that is guaranteed to be decodable on the current platform.
        /// Mobile hosts rely on BASS's built-in MP4/AAC support, so opus/webm audio is replaced.
        /// </summary>
        private IAudioStreamInfo ensureAndroidCompatibleAudio(IEnumerable<IAudioStreamInfo> streams, IAudioStreamInfo selected)
        {
            if (app.SupportsExternalMediaTools || selected == null || selected.AudioCodec.Contains("mp4a"))
                return selected;

            List<IAudioStreamInfo> candidates = streams.Where(s => s.AudioCodec.Contains("mp4a")).ToList();

            if (candidates.Count == 0)
                return selected;

            return candidates.FirstOrDefault(s => s.IsAudioLanguageDefault == true) as IAudioStreamInfo
                   ?? (IAudioStreamInfo)candidates.TryGetWithHighestBitrate();
        }

        /// <summary>
        /// Picks a video stream that is guaranteed to be decodable on the current platform.
        /// Mobile hosts prefer H.264 in MP4, which is widely hardware accelerated.
        /// </summary>
        private IVideoStreamInfo ensureAndroidCompatibleVideo(IEnumerable<IVideoStreamInfo> streams, IVideoStreamInfo selected, string preferredQuality)
        {
            if (app.SupportsExternalMediaTools || selected == null || selected.VideoCodec.Contains("avc1"))
                return selected;

            List<IVideoStreamInfo> candidates = streams.Where(s => s.VideoCodec.Contains("avc1")).ToList();

            if (candidates.Count == 0)
                return selected;

            IVideoStreamInfo preferred = !string.IsNullOrEmpty(preferredQuality)
                ? candidates.FirstOrDefault(s => s.VideoQuality.Label.Contains(preferredQuality))
                : null;

            return preferred ?? (IVideoStreamInfo)candidates.TryGetWithHighestVideoQuality();
        }

        private async Task downloadAudioStreamAsync(IAudioStreamInfo stream, string id, IProgress<double> progress)
        {
            string file = Path.Combine(MediaCache.GetStagingDirectory(id), getCachedAudioFileName());

            // The cache writer serialises downloads of the same video and clears the temporary files an
            // interrupted download leaves behind (see CachedMediaFileWriter).
            await CachedMediaFileWriter.WriteAsync(file, target => downloadStreamAsync(stream, target, progress));

            await MediaCache.StoreAsync(MediaCacheKind.AudioStream, id, file).ConfigureAwait(false);
        }

        private async Task<string> downloadVideoStreamAsync(IVideoStreamInfo stream, string id, IProgress<double> progress)
        {
            string file = Path.Combine(MediaCache.GetStagingDirectory(id), stream.VideoCodec.Contains("avc1") ? "video.mp4" : "video.webm");

            await CachedMediaFileWriter.WriteAsync(file, target => downloadStreamAsync(stream, target, progress));

            string stored = await MediaCache.StoreAsync(MediaCacheKind.VideoStream, id, file).ConfigureAwait(false);

            return stored ?? file;
        }

        private async Task downloadStreamAsync(IStreamInfo stream, string file, IProgress<double> progress)
        {
            if (app.SupportsExternalMediaTools)
                await app.YouTubeClient.Videos.DownloadAsync([stream], new ConversionRequestBuilder(file).SetFFmpegPath(app.GetFFmpegPath()).Build(), progress);
            else
                await app.YouTubeClient.Videos.Streams.DownloadAsync(stream, file, progress);
        }

        private Task downloadAudioAsync(StreamManifest manifest, IAudioStreamInfo selected, string id, IProgress<double> progress)
            => downloadAudioStreamAsync(ensureAndroidCompatibleAudio(manifest.GetAudioOnlyStreams(), selected), id, progress);

        private Task<string> downloadVideoAsync(StreamManifest manifest, IVideoStreamInfo selected, string id, IProgress<double> progress)
            => downloadVideoStreamAsync(ensureAndroidCompatibleVideo(manifest.GetVideoOnlyStreams(), selected, settingsContainer.VideoQualitySettings.Current.Value), id, progress);

        private void addVideoToScreen()
        {
            //Task.Run(async () => await api.SendPlayerResponseAsync(videoId));

            string audioFile = getCachedAudioFile(videoId);

            AudioNormalization audioNormalization = new AudioNormalization(audioFile);

            if (audioNormalization.IntegratedLoudness == null)
            {
                Logger.Log($"Failed to calculate audio normalization values for {api.GetChannel(videoData.Snippet.ChannelId).Snippet.Title} - {videoData.Snippet.Title}", LoggingTarget.Runtime, LogLevel.Error);
            }

            app.CurrentTrackNormalizeVolume.Value = audioNormalization?.IntegratedLoudnessInVolumeOffset ?? AudioNormalizationManager.FALLBACK_VOLUME;

            videoContainer.Add(currentVideoSource);

            recordWatchHistory(videoId);

            videoLoadingProgressBase.Hide();
            Schedule(() => videoLoadingProgress.Text = "");

            videoProgress.BindValueChanged(seek =>
            {
                if (currentVideoSource != null && currentVideoSource.IsPlaying() == false)
                    seekTo(seek.NewValue * 1000);
            });

            // The playback speed is applied from the single binding registered during load,
            // so re-registering it for every video would leave stale handlers behind.
            setPlaybackSpeed(playbackSpeed.Value);
            updatePlaybackSpeedDisplay();

            currentVideoSource.OnSeekAction = () =>
            {
                updatePresence(discordRichPresence.Value);
            };

            currentVideoSource.PlaybackSpeed.BindValueChanged(speed =>
            {
                updatePlaybackSpeedDisplay();
            });

            if (timestampInURL(videoUrl))
                Schedule(() => seekTo(parseTimestampFromURL(videoUrl)));

            configureVideoCompleted(currentVideoSource);
            currentVideoSource.OnUpdateAction = updateSmartMix;
            queueNextPlaylistVideoForCrossfade();

            updatePresence(discordRichPresence.Value);
        }

        private void configureVideoCompleted(YouTubeVideoPlayer source)
        {
            source.OnVideoCompleted = () =>
            {
                if (smartMixOutgoing == source && smartMixIncoming != null)
                {
                    if (repeat.Value)
                    {
                        cancelSmartMix();
                    }
                    else if (smartMixIncoming.IsReady && smartMixStarted)
                    {
                        finishSmartMix();
                        return;
                    }
                    else
                    {
                        cancelSmartMix();
                    }
                }

                if (source != currentVideoSource)
                    return;

                if (repeat.Value)
                {
                    source.Play();
                    return;
                }

                if (playlists == null || playlists.Count == 0 || playlistItemIndex >= playlists.Count - 1)
                    return;

                playlistItemIndex++;
                string nextVideoId = playlists[playlistItemIndex].Snippet.ResourceId.VideoId;
                Schedule(() => SetVideoSource(nextVideoId));
            };
        }

        private void updateSmartMix()
        {
            bool enabled = appGlobalConfig.Get<bool>(AXPlayerSetting.SmartMixEnabled);

            // The setting can be toggled from the settings overlay while a transition is already prepared.
            if (enabled != lastSmartMixEnabled)
            {
                lastSmartMixEnabled = enabled;
                refreshSmartMixProcessor();
                refreshPlaylistSmartMixItems();
            }

            if (smartMixPreviewActive)
                return;

            double configuredDuration = Math.Clamp(appGlobalConfig.Get<float>(AXPlayerSetting.SmartMixDuration), 1f, 12f);
            bool trimSilence = appGlobalConfig.Get<bool>(AXPlayerSetting.SmartMixSilenceTrim);

            if (!enabled || playlists == null || repeat.Value || currentVideoSource == null || playlistItemIndex >= playlists.Count - 1)
            {
                cancelSmartMix();
                return;
            }

            if (smartMixStarted)
            {
                updateSmartMixProgress();
                return;
            }

            double remaining = currentVideoSource.VideoProgress.MaxValue - currentVideoSource.VideoProgress.Value;
            double prepareLead = Math.Clamp(configuredDuration + smart_mix_prepare_padding_seconds, 10, 20);

            if (smartMixIncoming == null && !smartMixPreparing && remaining > 0 && remaining <= prepareLead && DateTime.UtcNow >= smartMixNextPrepareAttemptUtc)
                beginSmartMixPreparation(configuredDuration, trimSilence);

            if (smartMixIncoming == null || smartMixPlan == null)
                return;

            double audibleRemaining = currentVideoSource.VideoProgress.MaxValue - currentVideoSource.VideoProgress.Value - smartMixPlan.OutgoingTailSilence;

            if (!smartMixStarted && currentVideoSource.IsPlaying() && audibleRemaining <= smartMixPlan.Duration)
            {
                if (!smartMixIncoming.IsReady)
                    return;

                startSmartMix(configuredDuration);
            }

            if (!smartMixStarted && remaining > prepareLead + 1)
                cancelSmartMix();
        }

        private void updateSmartMixProgress()
        {
            if (smartMixPreviewActive)
                return;

            if (smartMixOutgoing == null || smartMixIncoming == null || smartMixPlan == null)
            {
                cancelSmartMix();
                return;
            }

            if (smartMixOutgoing.IsPlaying())
            {
                if (!smartMixIncoming.IsPlaying())
                    smartMixIncoming.Play();

                (double progress, double easedProgress) = calculateSmartMixProgress();
                double fadeAngle = easedProgress * Math.PI / 2;

                smartMixOutgoing.Alpha = (float)(1 - easedProgress);
                smartMixOutgoing.Scale = new osuTK.Vector2((float)(1 - easedProgress * 0.035));
                smartMixOutgoing.SetTransitionVolume(Math.Cos(fadeAngle));
                smartMixIncoming.Alpha = (float)easedProgress;
                smartMixIncoming.Scale = new osuTK.Vector2((float)(1.045 - easedProgress * 0.045));
                smartMixIncoming.SetTransitionVolume(Math.Sin(fadeAngle));

                if (appGlobalConfig.Get<bool>(AXPlayerSetting.SmartMixEnabled))
                    smartMixProcessor?.SetBlend(smartMixOutgoingProfile, Math.Cos(fadeAngle), smartMixIncomingProfile, Math.Sin(fadeAngle));

                if (!smartMixSourceSwitched && progress >= 0.5)
                    switchSmartMixSource();

                if (progress >= 1)
                    finishSmartMix();
            }
            else
            {
                // The outgoing track stopped before the fade reached its end. When it simply ended (or the
                // incoming track is already the current source) the crossfade is over, so the transition is
                // completed instead of pausing the incoming track: pausing it stopped the video the user is
                // watching the moment the crossfade ended.
                bool outgoingReachedEnd = smartMixOutgoing.HasReachedEnd;

                if (SmartMixPlayback.ShouldCompleteTransition(outgoingReachedEnd, smartMixSourceSwitched))
                {
                    YouTubeVideoPlayer incoming = smartMixIncoming;
                    finishSmartMix();

                    // The outgoing track ended on its own, so the pause that kept the preloaded preview in
                    // sync with it must not carry over to the track that is playing now.
                    if (outgoingReachedEnd && incoming.IsPlaybackAvailable && !incoming.IsPlaying())
                        incoming.Play();

                    return;
                }

                // Before the midpoint the incoming track is only a preloaded preview, so it follows the
                // paused or seeking outgoing track to stay in sync.
                if (smartMixIncoming.IsPlaying())
                    smartMixIncoming.Pause();
            }
        }

        private void beginSmartMixPreparation(double configuredDuration, bool trimSilence)
        {
            if (playlists == null || currentVideoSource == null || playlistItemIndex + 1 >= playlists.Count)
                return;

            int capturedIndex = playlistItemIndex;
            YouTubeVideoPlayer outgoing = currentVideoSource;
            string nextVideoId = playlists[capturedIndex + 1].Snippet.ResourceId.VideoId;

            smartMixOutgoingProfile = currentSmartMixProfile;
            smartMixIncomingProfile = smartMixConfigManager.GetProfile(nextVideoId);

            if (string.IsNullOrEmpty(nextVideoId))
            {
                smartMixNextPrepareAttemptUtc = DateTime.UtcNow.AddSeconds(2);
                return;
            }

            // Never read files that are still being written by the background cache download.
            if (playlistVideoCachesInProgress.ContainsKey(nextVideoId))
            {
                smartMixNextPrepareAttemptUtc = DateTime.UtcNow.AddSeconds(1);
                return;
            }

            string audioFile = getCachedAudioFile(nextVideoId);
            string cachedVideoFile = getCachedVideoFile(nextVideoId);

            if (cachedVideoFile == null || audioFile == null)
            {
                // The next track is not cached yet. Download it in the background and try again shortly.
                queuePlaylistVideoCache(capturedIndex + 1);
                smartMixNextPrepareAttemptUtc = DateTime.UtcNow.AddSeconds(1.5);
                return;
            }

            string currentAudioFile = getCachedAudioFile(videoId);
            string ffmpegPath = app.GetFFmpegPath();
            double outgoingDuration = outgoing.VideoProgress.MaxValue;
            double previousNormalizeVolume = app.CurrentTrackNormalizeVolume.Value;
            int attemptId = ++smartMixGeneration;

            smartMixPreparing = true;
            smartMixPreviousNormalizeVolume = previousNormalizeVolume;
            smartMixNextPrepareAttemptUtc = DateTime.MaxValue;

            Task.Run(async () =>
            {
                SmartMixAnalysis outgoingAnalysis = SmartMixAnalysis.Empty;
                SmartMixAnalysis incomingAnalysis = SmartMixAnalysis.Empty;
                Google.Apis.YouTube.v3.Data.Video nextVideoData = null;

                // Loudness analysis can take longer than the silence analysis, so run it separately and
                // do not block creating the incoming player on it.
                Task<double?> normalizeVolumeTask = Task.Run(() => analyseCrossfadeNormalizeVolume(audioFile));

                try
                {
                    Task<SmartMixAnalysis> outgoingAnalysisTask = SmartMixAnalyzer.AnalyseAsync(currentAudioFile, ffmpegPath);
                    Task<SmartMixAnalysis> incomingAnalysisTask = SmartMixAnalyzer.AnalyseAsync(audioFile, ffmpegPath);

                    await Task.WhenAll(outgoingAnalysisTask, incomingAnalysisTask).ConfigureAwait(false);

                    outgoingAnalysis = await outgoingAnalysisTask.ConfigureAwait(false);
                    incomingAnalysis = await incomingAnalysisTask.ConfigureAwait(false);
                    nextVideoData = api.GetVideo(nextVideoId);
                }
                catch (Exception e)
                {
                    Logger.Error(e, e.GetDescription());
                }

                Schedule(() =>
                {
                    if (attemptId != smartMixGeneration)
                        return;

                    smartMixPreparing = false;

                    if (!ReferenceEquals(currentVideoSource, outgoing) || playlistItemIndex != capturedIndex)
                    {
                        smartMixNextPrepareAttemptUtc = DateTime.MinValue;
                        return;
                    }

                    if (nextVideoData == null)
                    {
                        smartMixNextPrepareAttemptUtc = DateTime.UtcNow.AddSeconds(2);
                        return;
                    }

                    try
                    {
                        SmartMixPlan plan = SmartMixPlan.Create(outgoingAnalysis, incomingAnalysis, configuredDuration, outgoingDuration, trimSilence);

                        smartMixPlan = plan;
                        smartMixVideoId = nextVideoId;
                        smartMixVideoData = nextVideoData;
                        smartMixNormalizeVolume = null;
                        smartMixOutgoing = outgoing;
                        smartMixIncoming = new YouTubeVideoPlayer(cachedVideoFile, audioFile, null, string.Empty, nextVideoData, plan.IncomingStartOffset, 0, true, false, preloadedLiveChatReplay: getOrStartLiveChatReplayPreload(nextVideoId))
                        {
                            RelativeSizeAxes = Axes.Both,
                            Alpha = 0,
                            Anchor = Anchor.Centre,
                            Origin = Anchor.Centre,
                            Scale = new osuTK.Vector2(1.045f),
                            OnSeekAction = () => updatePresence(discordRichPresence.Value),
                        };
                        smartMixStarted = false;
                        smartMixSourceSwitched = false;
                        videoContainer.Add(smartMixIncoming);
                    }
                    catch (Exception e)
                    {
                        Logger.Error(e, e.GetDescription());
                        cancelSmartMix();
                    }
                });

                double? incomingNormalizeVolume = await normalizeVolumeTask.ConfigureAwait(false);

                Schedule(() =>
                {
                    if (attemptId != smartMixGeneration || incomingNormalizeVolume == null)
                        return;

                    smartMixNormalizeVolume = incomingNormalizeVolume;

                    // If the crossfade already completed before loudness analysis finished, still apply
                    // the correct normalisation for the track that is now playing.
                    if (videoId == nextVideoId && smartMixIncoming == null)
                        app.CurrentTrackNormalizeVolume.Value = incomingNormalizeVolume.Value;
                });
            });
        }

        private static double? analyseCrossfadeNormalizeVolume(string audioFile)
        {
            try
            {
                AudioNormalization normalization = new AudioNormalization(audioFile);
                return normalization.IntegratedLoudnessInVolumeOffset ?? AudioNormalizationManager.FALLBACK_VOLUME;
            }
            catch (Exception e)
            {
                Logger.Error(e, e.GetDescription());
                return null;
            }
        }

        private void startSmartMix(double configuredDuration)
        {
            if (smartMixIncoming == null || smartMixPlan == null || currentVideoSource == null)
                return;

            double audibleRemaining = currentVideoSource.VideoProgress.MaxValue - currentVideoSource.VideoProgress.Value - smartMixPlan.OutgoingTailSilence;
            smartMixDurationSeconds = Math.Clamp(Math.Min(configuredDuration, Math.Max(0.8, audibleRemaining)), 0.8, configuredDuration);
            smartMixStarted = true;
            smartMixIncoming.SetPlaybackSpeed(playbackSpeed.Value);
            smartMixIncoming.Play();
            cacheFollowingPlaylistVideo();
        }

        private void cacheFollowingPlaylistVideo() => queuePlaylistVideoCache(playlistItemIndex + 2);

        private void queueNextPlaylistVideoForCrossfade()
        {
            if (!appGlobalConfig.Get<bool>(AXPlayerSetting.SmartMixEnabled))
                return;

            queuePlaylistVideoCache(playlistItemIndex + 1);
        }

        private void queuePlaylistVideoCache(int playlistIndex)
        {
            if (playlists == null || playlistIndex < 0 || playlistIndex >= playlists.Count)
                return;

            string targetVideoId = playlists[playlistIndex].Snippet.ResourceId.VideoId;
            if (string.IsNullOrEmpty(targetVideoId) || !playlistVideoCachesInProgress.TryAdd(targetVideoId, 0))
                return;

            string preferredVideoQuality = settingsContainer.VideoQualitySettings.Current.Value;
            AudioQuality preferredAudioQuality = audioQuality.Value;
            bool useOriginalAudio = alwaysUseOriginalAudio.Value;
            string preferredAudioLanguage = appGlobalConfig.Get<Language>(AXPlayerSetting.AudioLanguage).ToString();

            Task.Run(async () =>
            {
                try
                {
                    await cachePlaylistVideoAsync(targetVideoId, preferredVideoQuality, preferredAudioQuality, useOriginalAudio, preferredAudioLanguage);
                }
                catch (Exception e)
                {
                    Logger.Error(e, e.GetDescription());
                }
                finally
                {
                    playlistVideoCachesInProgress.TryRemove(targetVideoId, out _);
                }
            });
        }

        private async Task cachePlaylistVideoAsync(string targetVideoId, string preferredVideoQuality, AudioQuality preferredAudioQuality, bool useOriginalAudio, string preferredAudioLanguage)
        {
            string videoUrl = $"https://youtube.com/watch?v={targetVideoId}";
            bool hasAudio = MediaCache.TryGetFile(MediaCacheKind.AudioStream, targetVideoId, out _);
            bool hasVideo = MediaCache.TryGetFile(MediaCacheKind.VideoStream, targetVideoId, out _);

            if (hasAudio && hasVideo)
                return;

            var manifest = await app.YouTubeClient.Videos.Streams.GetManifestAsync(videoUrl);
            List<IAudioStreamInfo> audioStreams = manifest.GetAudioOnlyStreams().Cast<IAudioStreamInfo>().ToList();
            if (audioStreams.Count == 0)
                return;

            IAudioStreamInfo selectedAudioStream = selectPlaylistCacheAudioStream(audioStreams, preferredAudioQuality, useOriginalAudio, preferredAudioLanguage);
            selectedAudioStream = ensureAndroidCompatibleAudio(audioStreams, selectedAudioStream);

            IEnumerable<IVideoStreamInfo> videoStreams = manifest.GetVideoOnlyStreams();
            List<IVideoStreamInfo> webmStreams = videoStreams
                .Where(stream => stream.Container == YoutubeExplode.Videos.Streams.Container.WebM)
                .ToList();

            List<IVideoStreamInfo> availableVideoStreams;

            if (app.SupportsExternalMediaTools)
                availableVideoStreams = webmStreams.Count > 0 ? webmStreams : videoStreams.ToList();
            else
                availableVideoStreams = videoStreams.Where(stream => stream.VideoCodec.Contains("avc1")).ToList();

            if (availableVideoStreams.Count == 0)
                availableVideoStreams = videoStreams.ToList();

            if (availableVideoStreams.Count == 0)
                return;

            IVideoStreamInfo selectedVideoStream = availableVideoStreams
                .FirstOrDefault(stream => !string.IsNullOrEmpty(preferredVideoQuality) && stream.VideoQuality.Label.Contains(preferredVideoQuality))
                ?? availableVideoStreams.TryGetWithHighestVideoQuality();

            if (!hasAudio)
                await downloadAudioStreamAsync(selectedAudioStream, targetVideoId, null);

            if (!hasVideo)
                await downloadVideoStreamAsync(selectedVideoStream, targetVideoId, null);
        }

        private IAudioStreamInfo selectPlaylistCacheAudioStream(IEnumerable<IAudioStreamInfo> availableStreams, AudioQuality preferredAudioQuality, bool useOriginalAudio, string preferredAudioLanguage)
        {
            List<IAudioStreamInfo> streams = availableStreams.ToList();
            IEnumerable<IAudioStreamInfo> preferredLanguageStreams;
            if (useOriginalAudio)
            {
                preferredLanguageStreams = streams.Where(stream => stream.IsAudioLanguageDefault == true);
            }
            else
            {
                preferredLanguageStreams = streams.Where(stream => stream.AudioLanguage.HasValue && stream.AudioLanguage.Value.Code.Contains(preferredAudioLanguage));
            }

            List<IAudioStreamInfo> languageMatches = preferredLanguageStreams.ToList();
            if (languageMatches.Count == 0)
                languageMatches = streams.Where(stream => stream.IsAudioLanguageDefault == true).ToList();
            if (languageMatches.Count == 0)
                languageMatches = streams.ToList();

            string preferredCodec = preferredAudioQuality == AudioQuality.PreferMp4a
                ? "mp4a"
                : preferredAudioQuality == AudioQuality.PreferOpus ? "opus" : null;
            List<IAudioStreamInfo> codecMatches = preferredCodec == null
                ? languageMatches
                : languageMatches.Where(stream => stream.AudioCodec.Contains(preferredCodec)).ToList();
            if (codecMatches.Count == 0)
                codecMatches = languageMatches;

            if (preferredAudioQuality == AudioQuality.LowQuality)
                return codecMatches[0];

            return (IAudioStreamInfo)codecMatches.TryGetWithHighestBitrate();
        }

        private void finishSmartMix()
        {
            if (smartMixIncoming == null || smartMixOutgoing == null)
                return;

            if (!smartMixSourceSwitched)
                switchSmartMixSource();

            smartMixIncoming.Alpha = 1;
            smartMixIncoming.Scale = new osuTK.Vector2(1);
            smartMixIncoming.SetTransitionVolume(1);
            smartMixOutgoing.SetTransitionVolume(0);
            smartMixOutgoing.Expire();

            // Apply the incoming track's loudness normalisation only after the outgoing track has
            // been removed, since normalisation is applied globally to all tracks.
            if (smartMixNormalizeVolume.HasValue)
                app.CurrentTrackNormalizeVolume.Value = smartMixNormalizeVolume.Value;

            if (playlistItemIndex >= 0 && playlistItemIndex < playlistItemViews.Count)
            {
                foreach (PlaylistItemView playlistItemView in playlistItemViews)
                {
                    playlistItemView.UpdateState(false);
                }

                playlistItemViews[playlistItemIndex].UpdateState(true);
            }

            currentSmartMixProfile = smartMixIncomingProfile;
            clearSmartMixState();
            refreshSmartMixProcessor();
        }

        private void switchSmartMixSource()
        {
            if (smartMixIncoming == null || smartMixOutgoing == null || smartMixSourceSwitched)
                return;

            currentVideoSource = smartMixIncoming;
            videoId = smartMixVideoId;
            videoData = smartMixVideoData;
            currentSmartMixProfile = smartMixIncomingProfile;
            playlistItemIndex++;
            configureVideoCompleted(smartMixIncoming);
            smartMixIncoming.OnUpdateAction = updateSmartMix;
            smartMixOutgoing.OnUpdateAction = null;
            smartMixOutgoing.DeactivateMediaSession();
            smartMixIncoming.ActivateMediaSession();
            smartMixSourceSwitched = true;
            queueNextPlaylistVideoForCrossfade();

            if (playlistItemIndex >= 0 && playlistItemIndex < playlistItemViews.Count)
            {
                foreach (PlaylistItemView playlistItemView in playlistItemViews)
                {
                    playlistItemView.UpdateState(false);
                }

                playlistItemViews[playlistItemIndex].UpdateState(true);
            }

            updateVideoMetadata(videoId);

            recordWatchHistory(videoId);
            updatePresence(discordRichPresence.Value);
        }

        private void cancelSmartMix()
        {
            // If the incoming track is already the current one, complete the transition instead of
            // removing the track that is currently playing.
            if (smartMixSourceSwitched && smartMixIncoming != null)
            {
                finishSmartMix();
                return;
            }

            smartMixGeneration++;
            smartMixPreparing = false;

            if (smartMixIncoming != null)
                smartMixIncoming.Expire();

            if (smartMixOutgoing != null)
            {
                smartMixOutgoing.Alpha = 1;
                smartMixOutgoing.Scale = new osuTK.Vector2(1);
                smartMixOutgoing.SetTransitionVolume(1);
                app.CurrentTrackNormalizeVolume.Value = smartMixPreviousNormalizeVolume;
            }

            smartMixOutgoingProfile = default;
            smartMixIncomingProfile = default;
            clearSmartMixState();
            refreshSmartMixProcessor();
        }

        private void clearSmartMixState()
        {
            smartMixOutgoing = null;
            smartMixIncoming = null;
            smartMixVideoId = string.Empty;
            smartMixVideoData = null;
            smartMixPlan = null;
            smartMixNormalizeVolume = null;
            smartMixStarted = false;
            smartMixSourceSwitched = false;
            smartMixPreparing = false;
            smartMixNextPrepareAttemptUtc = DateTime.MinValue;
        }

        private void initialiseSmartMixProcessor()
        {
            if (smartMixProcessor != null)
                return;

            smartMixProcessor = new SmartMixProcessor(audio.TrackMixer);
            smartMixProcessor.Attach();

            lastSmartMixEnabled = appGlobalConfig.Get<bool>(AXPlayerSetting.SmartMixEnabled);
            refreshSmartMixProcessor();

            appGlobalConfig.GetBindable<bool>(AXPlayerSetting.SmartMixEnabled).BindValueChanged(e =>
            {
                lastSmartMixEnabled = e.NewValue;
                refreshSmartMixProcessor();
                refreshPlaylistSmartMixItems();
            });
        }

        private void configureSmartMixEditor()
        {
            if (smartMixEditorOverlay == null)
                return;

            smartMixEditorOverlay.PreviewRequested += startSmartMixPreview;
            smartMixEditorOverlay.PreviewStopRequested += () => stopSmartMixPreview(true);
            smartMixEditorOverlay.PreviewProfileChanged += updateSmartMixPreviewProfile;
            smartMixEditorOverlay.ProfileApplied += applySmartMixProfile;
            smartMixEditorOverlay.Closed += () => closeSmartMixEditor(true);
        }

        /// <summary>
        /// Pushes the profile that should currently be audible to the mixer. A crossfade blends the
        /// profiles of the outgoing and incoming videos along the same equal-power envelope that is used
        /// for the transition itself.
        /// </summary>
        private void refreshSmartMixProcessor()
        {
            if (smartMixProcessor == null || smartMixPreviewActive)
                return;

            if (!appGlobalConfig.Get<bool>(AXPlayerSetting.SmartMixEnabled))
            {
                smartMixProcessor.SetNeutral();
                return;
            }

            if (smartMixStarted && smartMixPlan != null && smartMixOutgoing != null)
            {
                (_, double easedProgress) = calculateSmartMixProgress();
                double fadeAngle = easedProgress * Math.PI / 2;

                smartMixProcessor.SetBlend(smartMixOutgoingProfile, Math.Cos(fadeAngle), smartMixIncomingProfile, Math.Sin(fadeAngle));
                return;
            }

            smartMixProcessor.SetProfile(currentSmartMixProfile);
        }

        private (double progress, double easedProgress) calculateSmartMixProgress()
        {
            double outgoingRemaining = smartMixOutgoing.VideoProgress.MaxValue - smartMixOutgoing.VideoProgress.Value;
            double audibleRemaining = outgoingRemaining - smartMixPlan.OutgoingTailSilence;
            double progress = Math.Clamp(1 - audibleRemaining / Math.Max(0.1, smartMixDurationSeconds), 0, 1);
            double easedProgress = progress * progress * progress * (progress * (progress * 6 - 15) + 10);

            return (progress, easedProgress);
        }

        private void openSmartMixEditor(PlaylistItemView itemView)
        {
            if (playlists == null || itemView.Index < 0 || itemView.Index >= playlists.Count)
                return;

            string id = playlists[itemView.Index].Snippet.ResourceId.VideoId;

            if (string.IsNullOrEmpty(id))
                return;

            string title = itemView.Data?.Snippet?.Title ?? id;

            Schedule(() =>
            {
                if (smartMixEditorOverlay == null || isDownloading)
                    return;

                smartMixEditorReturnToPlaylist = playlistOverlay != null && playlistOverlay.IsVisible;

                stopSmartMixPreview(true);
                hideOverlays();

                smartMixEditorOverlay.ShowFor(id, title, smartMixConfigManager.GetProfile(id), appGlobalConfig.Get<bool>(AXPlayerSetting.SmartMixEnabled));
                showOverlayContainer(smartMixEditorOverlay);
            });
        }

        private void closeSmartMixEditor(bool returnToPlaylist)
        {
            if (smartMixEditorOverlay == null)
                return;

            stopSmartMixPreview(true);

            bool reopenPlaylist = returnToPlaylist && smartMixEditorReturnToPlaylist;
            smartMixEditorReturnToPlaylist = false;

            if (smartMixEditorOverlay.IsVisible)
                hideOverlayContainer(smartMixEditorOverlay);

            if (reopenPlaylist && playlistOverlay != null && playlists != null && playlists.Count > 0)
                showOverlayContainer(playlistOverlay);
        }

        private void startSmartMixPreview(string id, SmartMixProfile profile)
        {
            Schedule(() =>
            {
                if (smartMixEditorOverlay == null)
                    return;

                // The editor keeps requesting a preview while its axes change; only the profile has to move.
                if (smartMixPreviewActive)
                {
                    smartMixProcessor?.SetProfile(profile);
                    return;
                }

                string audioFile = getCachedAudioFile(id);

                if (string.IsNullOrEmpty(audioFile))
                {
                    beginSmartMixPreviewAudioLoad(id);
                    return;
                }

                startSmartMixPreviewFromFile(id, audioFile, profile);
            });
        }

        /// <summary>
        /// Downloads the audio of a video that was never played before so the editor can still preview it.
        /// The download uses the same cache as normal playback, so a later play does not need to fetch it again.
        /// </summary>
        private void beginSmartMixPreviewAudioLoad(string id)
        {
            if (smartMixPreviewAudioLoadingId == id)
                return;

            smartMixPreviewAudioLoadingId = id;
            int generation = ++smartMixPreviewAudioGeneration;

            smartMixEditorOverlay?.SetPreviewPreparing();
            smartMixEditorOverlay?.SetStatus(AXPlayerStrings.SmartMixPreviewPreparing, Color4Extensions.FromHex("66ccff"));

            Task.Run(async () =>
            {
                string audioFile = null;

                try
                {
                    string url = $"https://youtube.com/watch?v={id}";
                    StreamManifest manifest = await app.YouTubeClient.Videos.Streams.GetManifestAsync(url);
                    IAudioStreamInfo selected = (IAudioStreamInfo)manifest.GetAudioOnlyStreams().TryGetWithHighestBitrate();

                    if (selected == null)
                        throw new InvalidOperationException("The video does not expose an audio stream.");

                    await downloadAudioAsync(manifest, selected, id, new Progress<double>());
                    audioFile = getCachedAudioFile(id);
                }
                catch (Exception e)
                {
                    Logger.Error(e, e.GetDescription());
                }

                Schedule(() => completeSmartMixPreviewAudioLoad(generation, id, audioFile));
            });
        }

        private void completeSmartMixPreviewAudioLoad(int generation, string id, string audioFile)
        {
            if (generation != smartMixPreviewAudioGeneration)
                return;

            smartMixPreviewAudioLoadingId = string.Empty;

            if (smartMixEditorOverlay == null || !smartMixEditorOverlay.IsVisible || smartMixEditorOverlay.VideoId != id)
                return;

            // The audio may have been cached by a normal playback while the preview was being prepared;
            // in that case the preview is already running and must not be started a second time.
            if (smartMixPreviewActive)
                return;

            if (string.IsNullOrEmpty(audioFile))
            {
                smartMixEditorOverlay.SetPreviewActive(false);
                smartMixEditorOverlay.SetStatus(AXPlayerStrings.SmartMixPreviewUnavailable, Color4Extensions.FromHex("ffcc22"));
                return;
            }

            startSmartMixPreviewFromFile(id, audioFile, smartMixEditorOverlay.Profile);
        }

        private void startSmartMixPreviewFromFile(string id, string audioFile, SmartMixProfile profile)
        {
            if (smartMixEditorOverlay == null)
                return;

            try
            {
                smartMixPreviewStream = File.OpenRead(audioFile);
                smartMixPreviewTrack = trackStore.GetFromStream(smartMixPreviewStream, $"smart-mix-preview-{id}");

                if (smartMixPreviewTrack == null)
                {
                    smartMixEditorOverlay.SetStatus(AXPlayerStrings.SmartMixPreviewUnavailable, Color4Extensions.FromHex("ffcc22"));
                    return;
                }
            }
            catch (Exception e)
            {
                Logger.Error(e, e.GetDescription());
                stopSmartMixPreview(false);
                smartMixEditorOverlay.SetStatus(AXPlayerStrings.SmartMixPreviewUnavailable, Color4Extensions.FromHex("ffcc22"));
                return;
            }

            smartMixPreviewTrack.Start();

            smartMixPreviewWasPlaying = currentVideoSource != null && currentVideoSource.IsPlaying();

            if (smartMixPreviewWasPlaying)
                currentVideoSource.Pause();

            // The crossfade may have a second viewer preloaded and audible at this point; a preview
            // must not be mixed with it.
            if (smartMixOutgoing != null && smartMixOutgoing.IsPlaybackAvailable && smartMixOutgoing.IsPlaying())
                smartMixOutgoing.Pause();

            if (smartMixIncoming != null && smartMixIncoming.IsPlaybackAvailable && smartMixIncoming.IsPlaying())
                smartMixIncoming.Pause();

            smartMixPreviewActive = true;
            smartMixProcessor?.SetProfile(profile);
            smartMixEditorOverlay.SetPreviewActive(true);
        }

        private void stopSmartMixPreview(bool resumePlayback)
        {
            smartMixPreviewAudioGeneration++;
            smartMixPreviewAudioLoadingId = string.Empty;

            if (!smartMixPreviewActive && smartMixPreviewTrack == null)
            {
                smartMixPreviewWasPlaying = false;
                smartMixEditorOverlay?.SetPreviewActive(false);
                smartMixEditorOverlay?.SetStatus(null);
                return;
            }

            smartMixPreviewActive = false;

            try
            {
                smartMixPreviewTrack?.Stop();
            }
            catch (Exception e)
            {
                Logger.Error(e, e.GetDescription());
            }

            smartMixPreviewTrack?.Dispose();
            smartMixPreviewTrack = null;

            smartMixPreviewStream?.Dispose();
            smartMixPreviewStream = null;

            bool shouldResume = resumePlayback && smartMixPreviewWasPlaying;
            smartMixPreviewWasPlaying = false;

            if (shouldResume && currentVideoSource != null && currentVideoSource.IsPlaybackAvailable && !currentVideoSource.IsPlaying())
                currentVideoSource.Play();

            smartMixEditorOverlay?.SetPreviewActive(false);
            refreshSmartMixProcessor();
        }

        private void updateSmartMixPreviewProfile(string id, SmartMixProfile profile)
        {
            if (!smartMixPreviewActive)
                return;

            smartMixProcessor?.SetProfile(profile);
        }

        private void applySmartMixProfile(string id, SmartMixProfile profile)
        {
            Schedule(() =>
            {
                stopSmartMixPreview(true);
                smartMixConfigManager.SetProfile(id, profile);

                if (id == videoId)
                    currentSmartMixProfile = profile;

                refreshSmartMixItem(id);

                smartMixEditorOverlay?.NotifyProfileSaved();
                refreshSmartMixProcessor();
            });
        }

        /// <summary>
        /// Reapplies the Smart Mix styling of every playlist row after the global setting changed.
        /// </summary>
        private void refreshPlaylistSmartMixItems()
        {
            Schedule(() =>
            {
                foreach (PlaylistItemView item in playlistItemViews)
                    item.RefreshSmartMix();
            });
        }

        /// <summary>
        /// Reapplies the Smart Mix styling of the row for the given video after its profile was saved.
        /// </summary>
        private void refreshSmartMixItem(string id)
        {
            foreach (PlaylistItemView item in playlistItemViews)
            {
                if (item.Data?.Id != id)
                    continue;

                item.RefreshSmartMix();
                return;
            }
        }

        private void seekTo(double pos)
        {
            currentVideoSource?.SeekTo(pos);
        }

        private void setPlaybackSpeed(double speed)
        {
            YouTubeVideoPlayer source = currentVideoSource;

            // A disposed player no longer owns its playback clock, so forwarding speed changes to it
            // can throw and abort the remaining playbackSpeed bindings (including the speed display).
            if (source == null || !source.IsPlaybackAvailable || source.PlaybackSpeed == null)
                return;

            source.SetPlaybackSpeed(speed);
        }

        private void playVideo()
        {
            currentVideoSource.Play();
        }

        private string videoUrl = string.Empty;
        private string videoId = string.Empty;
        private double pausedTime = 0;

        private string videoFile = string.Empty;

        private const double smart_mix_prepare_padding_seconds = 8;
        private YouTubeVideoPlayer smartMixOutgoing;
        private YouTubeVideoPlayer smartMixIncoming;
        private string smartMixVideoId = string.Empty;
        private Google.Apis.YouTube.v3.Data.Video smartMixVideoData;
        private SmartMixPlan smartMixPlan;
        private double? smartMixNormalizeVolume;
        private double smartMixPreviousNormalizeVolume = 1;
        private double smartMixDurationSeconds = 4;
        private bool smartMixStarted;
        private bool smartMixSourceSwitched;
        private bool smartMixPreparing;
        private int smartMixGeneration;
        private DateTime smartMixNextPrepareAttemptUtc = DateTime.MinValue;
        private readonly ConcurrentDictionary<string, byte> playlistVideoCachesInProgress = new ConcurrentDictionary<string, byte>();

        private SmartMixProcessor smartMixProcessor;
        private SmartMixProfile currentSmartMixProfile;
        private SmartMixProfile smartMixOutgoingProfile;
        private SmartMixProfile smartMixIncomingProfile;

        private Track smartMixPreviewTrack;
        private FileStream smartMixPreviewStream;
        private bool smartMixPreviewActive;
        private bool smartMixPreviewWasPlaying;
        private string smartMixPreviewAudioLoadingId = string.Empty;
        private int smartMixPreviewAudioGeneration;
        private bool smartMixEditorReturnToPlaylist;
        private bool lastSmartMixEnabled;

        [Resolved]
        private SmartMixConfigManager smartMixConfigManager { get; set; } = null!;

        [Resolved]
        private ITrackStore trackStore { get; set; } = null!;

        [Resolved]
        private AXPlayerConfigManager appGlobalConfig { get; set; }

        private string srv3Contents;

        //we need to download subtitles to preload subtitles
        private async void downloadSubtitles(bool forceRefresh = false)
        {
            if (string.IsNullOrEmpty(videoUrl))
                return;

            // Android and other mobile hosts have no yt-dlp. Captions are still fetched through
            // the YouTube API while loading the video, so only the srv3 dump is skipped here.
            if (!app.SupportsExternalMediaTools)
                return;

            // A previous run already downloaded every language. Re-running yt-dlp for the same video is
            // slow and needs the network, so the existing files are used as they are.
            if (!forceRefresh && MediaCache.HasCachedSubtitles(this.videoId))
                return;

            string subtitleDirectory = Path.Combine(MediaCache.GetStagingDirectory(this.videoId), "subtitles");

            try
            {
                if (Directory.Exists(subtitleDirectory))
                    Directory.Delete(subtitleDirectory, true);
            }
            catch (Exception e)
            {
                Logger.Error(e, $"Failed to clear the subtitle staging folder [{subtitleDirectory}].");
            }

            Directory.CreateDirectory(subtitleDirectory);

            string forceOverwrites = forceRefresh ? " --force-overwrites" : string.Empty;

            if (RuntimeInfo.OS == RuntimeInfo.Platform.Windows)
            {
                string args = $"--sub-langs all --write-subs --write-auto-subs --skip-download{forceOverwrites} --sub-format srv3 {videoUrl} -o \"%(id)s.%(ext)s\" -P {subtitleDirectory}";

                ProcessStartInfo processStartInfo = new ProcessStartInfo(app.GetYtDlpPath(), args)
                {
                    CreateNoWindow = true
                };

                using (Process process = Process.Start(processStartInfo))
                {
                    await process.WaitForExitAsync();
                }
            } else if (RuntimeInfo.OS == RuntimeInfo.Platform.Linux)
            {
                string args = $"-c \"yt-dlp --sub-langs all --write-subs --write-auto-subs --skip-download{forceOverwrites} --sub-format srv3 {videoUrl} -o '%(id)s.%(ext)s' -P {subtitleDirectory}\"";

                ProcessStartInfo processStartInfo = new ProcessStartInfo("bash", args)
                {
                    CreateNoWindow = true
                };

                using (Process process = Process.Start(processStartInfo))
                {
                    await process.WaitForExitAsync();
                }
            }

            await MediaCache.StoreSubtitleDirectoryAsync(this.videoId, subtitleDirectory);
        }

        public void SetVideoSource(string videoId, bool clearCache = false, LoadType loadType = LoadType.Full)
        {
            cancelSmartMix();
            srv3Contents = string.Empty;
            videoIdBox.Text = string.Empty;

            if (resetPlaybackSpeedWhenLoadingAVideo.Value)
            {
                if (playbackSpeed.Value != 1)
                {
                    Schedule(() =>
                    {
                        playbackSpeed.Value = 1;
                        osd.Display(new SpeedChangeToast(playbackSpeed.Value));
                    });
                }
            }

            if (loadVideoContainer.IsVisible == true)
            {
                Schedule(() => hideOverlayContainer(loadVideoContainer));
            }
            if (searchContainer.IsVisible == true)
            {
                Schedule(() => hideOverlayContainer(searchContainer));
            }
            if (playlistOverlay.IsVisible == true)
            {
                Schedule(() => hideOverlayContainer(playlistOverlay));
            }

            if (isVideoLoading)
                return;

            videoLoadProcess?.Cancel();

            videoLoadProcess = new CancellationTokenSource();
            CancellationToken cancellationToken = videoLoadProcess.Token;
            Task.Run(() =>
            {
                isVideoLoading = true;
                Schedule(async () =>
                {
                    loadBtnOverlayShow.Enabled.Value = false;
                    if (string.IsNullOrEmpty(videoId))
                    {
                        Schedule(() =>
                        {
                            //notificationOverlay.Push(new PushNotificationContainer(MaterialSymbols.Filled.MinusCircle, Color4.Red, AXPlayerStrings.NoVideoIdError, AXPlayerStrings.General));
                            newToastOverlay.ShowToast(AXPlayerStrings.NoVideoIdError);
                        });
                        /*
                        ToastBase toast = new ToastWithIcon(NekoPlayerStrings.General, NekoPlayerStrings.NoVideoIdError, MaterialSymbols.Filled.MinusCircle);

                        onScreenDisplay.Display(toast);
                        */
                        return;
                    }

                    try
                    {
                        YoutubeExplode.Videos.VideoId.Parse(videoId);
                    }
                    catch (Exception e)
                    {
                        return;
                    }
                    this.videoId = YoutubeExplode.Videos.VideoId.Parse(videoId);
                    currentSmartMixProfile = smartMixConfigManager.GetProfile(videoId);
                    refreshSmartMixProcessor();
                    _ = getOrStartLiveChatReplayPreload(this.videoId);
                    /*
                    resetLiveChatReplay();

                    if (liveChatReplayOverlay != null && liveChatReplayOverlay.IsVisible)
                        loadLiveChatReplay();
                    */
                    //ClearPlaylistItems();
                    if (currentVideoSource != null)
                        currentVideoSource.OnUpdateAction = null;

                    pausedTime = clearCache ? currentVideoSource.VideoProgress.Value : 0;
                    Schedule(() => currentVideoSource?.Expire());
                    commentsSort.UnbindEvents();

                    if (playlists.Count > 0)
                    {
                        if (playlistItemIndex == playlists.Count - 1)
                        {
                            Schedule(() => nextVideoButton.Enabled.Value = false);
                        }
                        else
                        {
                            Schedule(() => nextVideoButton.Enabled.Value = true);
                        }

                        if (playlistItemIndex == 0)
                        {
                            Schedule(() => prevVideoButton.Enabled.Value = false);
                        }
                        else
                        {
                            Schedule(() => prevVideoButton.Enabled.Value = true);
                        }
                    }
                    else
                    {
                        Schedule(() => prevVideoButton.Enabled.Value = false);
                        Schedule(() => nextVideoButton.Enabled.Value = false);
                    }

                    if (playlistItemIndex >= 0 && playlistItemIndex < playlistItemViews.Count)
                    {
                        foreach (PlaylistItemView playlistItemView in playlistItemViews)
                        {
                            playlistItemView.UpdateState(false);
                        }

                        playlistItemViews[playlistItemIndex].UpdateState(true);
                    }

                    foreach (var item in commentContainer.Children)
                    {
                        Schedule(() => item.Expire());
                    }

                    Schedule(() => videoProgress.Value = 0);

                    if (clearCache == true)
                    {
                        await Task.Delay(1000); // Wait for any ongoing operations to complete
                        switch (loadType)
                        {
                            case LoadType.Full:
                                MediaCache.Remove(MediaCacheKind.AudioStream, this.videoId, deleteFile: true);
                                MediaCache.Remove(MediaCacheKind.VideoStream, this.videoId, deleteFile: true);
                                break;
                            case LoadType.VideoOnly:
                                MediaCache.Remove(MediaCacheKind.VideoStream, this.videoId, deleteFile: true);
                                break;
                            case LoadType.AudioOnly:
                                MediaCache.Remove(MediaCacheKind.AudioStream, this.videoId, deleteFile: true);
                                break;
                        }
                    }

                    if (videoId.Length != 0)
                    {
                        Google.Apis.YouTube.v3.Data.Video videoData = api.GetVideo(this.videoId);

                        videoLoadingProgressBase.Show();
                        videoLoadingProgress.Text = AXPlayerStrings.Preparing;
                        IProgress<double> audioDownloadProgress = new Progress<double>((percent) => Schedule(() => videoLoadingProgress.Text = AXPlayerStrings.DownloadingAudioStream($"{(percent * 100):N0}%")));
                        IProgress<double> videoDownloadProgress = new Progress<double>((percent) => Schedule(() => videoLoadingProgress.Text = AXPlayerStrings.DownloadingVideoStream($"{(percent * 100):N0}%")));

                        //spinnerShow = Scheduler.AddDelayed(spinner.Show, 0);

                        Schedule(() => videoProgress.MaxValue = 1);

                        if (AXPlayerDescriptionParser.IsYouTubeVideo(videoId))
                        {
                            if (timestampInURL(videoId))
                                videoUrl = videoId;
                            else
                                videoUrl = $"https://youtube.com/watch?v={this.videoId}";
                        }
                        else
                        {
                            videoUrl = $"https://youtube.com/watch?v={this.videoId}";
                        }

                        copyVideoUrlButton.Enabled.Value = true;

                        downloadSubtitles(clearCache);

                        if (loadType == LoadType.Full)
                        {
                            Schedule(() => updateVideoMetadata(this.videoId));
                        }
                        Schedule(() => thumbnailContainer.Show());

                        try
                        {
                            if (loadType == LoadType.Full)
                                await settingsContainer.AudioQualitySettings.RefreshAudioStreamList(videoUrl);
                        }
                        catch (Exception e)
                        {
                            Logger.Error(e, e.GetDescription());
                        }

                        try
                        {
                            await settingsContainer.VideoQualitySettings.RefreshQualityList(videoUrl);
                        }
                        catch (Exception e)
                        {
                            Logger.Error(e, e.GetDescription());
                        }

                        settingsContainer.VideoQualitySettingsCore.Show();
                        settingsContainer.AudioQualitySettingsCore.Show();

                        settingsContainer.CaptionLangOptionsEnabled.Value = true;

                        isVideoLoading = true;
                        if (true) // reuse cached streams and download only the files that are missing
                        {
                            StreamManifest streamManifest;

                            try
                            {
                                streamManifest = await app.YouTubeClient.Videos.Streams.GetManifestAsync(videoUrl);
                            }
                            catch (Exception e)
                            {
                                Schedule(() =>
                                {
                                    notificationOverlay.Push(new PushNotificationContainer(MaterialSymbols.Filled.MinusCircle, Color4.Red, e.Message, AXPlayerStrings.General));
                                });
                                Schedule(() => thumbnailContainer.Hide());
                                isVideoLoading = false;
                                loadBtnOverlayShow.Enabled.Value = true;
                                Schedule(() => videoLoadingProgressBase.Hide());
                                return;
                            }

                            IAudioStreamInfo audioStreamInfo;

                            try
                            {
                                if (audioQuality.Value == Config.AudioQuality.PreferHighQuality)
                                {
                                    if (alwaysUseOriginalAudio.Value == true)
                                    {
                                        Logger.Log($"Preferred audio language is: {videoData.Snippet.DefaultLanguage}");
                                        // Select best audio stream (highest bitrate)
                                        audioStreamInfo = (IAudioStreamInfo)streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.IsAudioLanguageDefault == true)
                                            .TryGetWithHighestBitrate();
                                        //settingsContainer.AudioQualitySettings.Caption = NekoPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                    else
                                    {
                                        Logger.Log($"Preferred audio language is: {appGlobalConfig.Get<Language>(AXPlayerSetting.AudioLanguage).ToString()}");
                                        // Select best audio stream (highest bitrate)
                                        audioStreamInfo = (IAudioStreamInfo)streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.AudioLanguage.Value.Code.Contains(appGlobalConfig.Get<Language>(AXPlayerSetting.AudioLanguage).ToString()))
                                            .TryGetWithHighestBitrate();
                                        //settingsContainer.AudioQualitySettings.Caption = NekoPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                }
                                else if (audioQuality.Value == Config.AudioQuality.PreferMp4a)
                                {
                                    if (alwaysUseOriginalAudio.Value == true)
                                    {
                                        Logger.Log($"Preferred audio language is: {videoData.Snippet.DefaultLanguage}");
                                        // Select best audio stream (highest bitrate)
                                        audioStreamInfo = (IAudioStreamInfo)streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.IsAudioLanguageDefault == true)
                                            .Where(s => s.AudioCodec.Contains("mp4a"))
                                            .TryGetWithHighestBitrate();
                                        //settingsContainer.AudioQualitySettings.Caption = NekoPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                    else
                                    {
                                        Logger.Log($"Preferred audio language is: {appGlobalConfig.Get<Language>(AXPlayerSetting.AudioLanguage).ToString()}");
                                        // Select best audio stream (highest bitrate)
                                        audioStreamInfo = (IAudioStreamInfo)streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.AudioLanguage.Value.Code.Contains(appGlobalConfig.Get<Language>(AXPlayerSetting.AudioLanguage).ToString()))
                                            .Where(s => s.AudioCodec.Contains("mp4a"))
                                            .TryGetWithHighestBitrate();
                                        //settingsContainer.AudioQualitySettings.Caption = NekoPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                }
                                else if (audioQuality.Value == Config.AudioQuality.PreferOpus)
                                {
                                    if (alwaysUseOriginalAudio.Value == true)
                                    {
                                        Logger.Log($"Preferred audio language is: {videoData.Snippet.DefaultLanguage}");
                                        // Select best audio stream (highest bitrate)
                                        audioStreamInfo = (IAudioStreamInfo)streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.IsAudioLanguageDefault == true)
                                            .Where(s => s.AudioCodec.Contains("opus"))
                                            .TryGetWithHighestBitrate();
                                        //settingsContainer.AudioQualitySettings.Caption = NekoPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                    else
                                    {
                                        Logger.Log($"Preferred audio language is: {appGlobalConfig.Get<Language>(AXPlayerSetting.AudioLanguage).ToString()}");
                                        // Select best audio stream (highest bitrate)
                                        audioStreamInfo = (IAudioStreamInfo)streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.AudioLanguage.Value.Code.Contains(appGlobalConfig.Get<Language>(AXPlayerSetting.AudioLanguage).ToString()))
                                            .Where(s => s.AudioCodec.Contains("opus"))
                                            .TryGetWithHighestBitrate();
                                        //settingsContainer.AudioQualitySettings.Caption = NekoPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                }
                                else
                                {
                                    if (alwaysUseOriginalAudio.Value == true)
                                    {
                                        Logger.Log($"Preferred audio language is: {videoData.Snippet.DefaultLanguage}");
                                        // Select best audio stream (highest bitrate)
                                        audioStreamInfo = streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.IsAudioLanguageDefault == true)
                                            .First();
                                        //settingsContainer.AudioQualitySettings.Caption = NekoPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                    else
                                    {
                                        Logger.Log($"Preferred audio language is: {appGlobalConfig.Get<Language>(AXPlayerSetting.AudioLanguage).ToString()}");
                                        // Select best audio stream (highest bitrate)
                                        audioStreamInfo = streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.AudioLanguage.Value.Code.Contains(appGlobalConfig.Get<Language>(AXPlayerSetting.AudioLanguage).ToString()))
                                            .First();
                                        //settingsContainer.AudioQualitySettings.Caption = NekoPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                }
                            }
                            catch (Exception e)
                            {
                                try
                                {
                                    /*
                                    // Select best audio stream (highest bitrate)
                                    audioStreamInfo = streamManifest
                                        .GetAudioOnlyStreams()
                                        .Where(s => s.IsAudioLanguageDefault == true)
                                        .TryGetWithHighestBitrate();
                                    */

                                    if (audioQuality.Value == Config.AudioQuality.PreferHighQuality)
                                    {
                                        audioStreamInfo = (IAudioStreamInfo)streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.IsAudioLanguageDefault == true)
                                            .TryGetWithHighestBitrate();
                                        //settingsContainer.AudioQualitySettings.Caption = NekoPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                    else if (audioQuality.Value == Config.AudioQuality.PreferMp4a)
                                    {
                                        audioStreamInfo = (IAudioStreamInfo)streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.IsAudioLanguageDefault == true)
                                            .Where(s => s.AudioCodec.Contains("mp4a"))
                                            .TryGetWithHighestBitrate();
                                        //settingsContainer.AudioQualitySettings.Caption = NekoPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                    else if (audioQuality.Value == Config.AudioQuality.PreferOpus)
                                    {
                                        audioStreamInfo = (IAudioStreamInfo)streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.IsAudioLanguageDefault == true)
                                            .Where(s => s.AudioCodec.Contains("opus"))
                                            .TryGetWithHighestBitrate();
                                        //settingsContainer.AudioQualitySettings.Caption = NekoPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                    else
                                    {
                                        audioStreamInfo = streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.IsAudioLanguageDefault == true)
                                            .First();
                                        //settingsContainer.AudioQualitySettings.Caption = NekoPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }

                                    Logger.Error(e, e.GetDescription());
                                    Logger.Log($"Prefer default audio language: {videoData.Snippet.DefaultLanguage}");
                                }
                                catch
                                {
                                    Logger.Log($"Prefer default audio language failed.\nFalling back to default audio language.");
                                    // Select best audio stream (highest bitrate)
                                    /*
                                    audioStreamInfo = streamManifest
                                        .GetAudioOnlyStreams()
                                        .TryGetWithHighestBitrate();
                                    */

                                    if (audioQuality.Value == Config.AudioQuality.PreferHighQuality)
                                    {
                                        audioStreamInfo = (IAudioStreamInfo)streamManifest
                                            .GetAudioOnlyStreams()
                                            .TryGetWithHighestBitrate();
                                        //settingsContainer.AudioQualitySettings.Caption = NekoPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                    else if (audioQuality.Value == Config.AudioQuality.PreferMp4a)
                                    {
                                        audioStreamInfo = (IAudioStreamInfo)streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.AudioCodec.Contains("mp4a"))
                                            .TryGetWithHighestBitrate();
                                        //settingsContainer.AudioQualitySettings.Caption = NekoPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                    else if (audioQuality.Value == Config.AudioQuality.PreferOpus)
                                    {
                                        audioStreamInfo = (IAudioStreamInfo)streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.AudioCodec.Contains("opus"))
                                            .TryGetWithHighestBitrate();
                                        //settingsContainer.AudioQualitySettings.Caption = NekoPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                    else
                                    {
                                        audioStreamInfo = streamManifest
                                            .GetAudioOnlyStreams()
                                            .First();
                                        //settingsContainer.AudioQualitySettings.Caption = NekoPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                }
                            }

                            IVideoStreamInfo videoStreamInfo;

                            try
                            {
                                // Select best video stream (1080p60 in this example)
                                videoStreamInfo = streamManifest
                                    .GetVideoOnlyStreams()
                                    .Where(s => s.Container == YoutubeExplode.Videos.Streams.Container.WebM)
                                    .Where(s => s.VideoQuality.Label.Contains(settingsContainer.VideoQualitySettings.Current.Value))
                                    .First();

                                Schedule(() =>
                                {
                                    notificationOverlay.Push(new PushNotificationContainer(MaterialSymbols.Filled.Video, Color4.Green, videoStreamInfo.VideoQuality.Label, AXPlayerStrings.VideoQuality, true));
                                });
                                settingsContainer.VideoQualitySettings.Caption = AXPlayerStrings.VideoQualityWithLabel($"{videoStreamInfo.VideoQuality.Label}, {videoStreamInfo.VideoCodec}, {videoStreamInfo.VideoQuality.Framerate}fps");
                            }
                            catch (Exception e)
                            {
                                try
                                {
                                    Logger.Error(e, e.GetDescription());
                                    // Select best video stream (1080p60 in this example)
                                    videoStreamInfo = streamManifest
                                        .GetVideoOnlyStreams()
                                        .Where(s => s.Container == YoutubeExplode.Videos.Streams.Container.WebM)
                                        .TryGetWithHighestVideoQuality();

                                    Schedule(() =>
                                    {
                                        notificationOverlay.Push(new PushNotificationContainer(MaterialSymbols.Filled.Video, Color4.Green, videoStreamInfo.VideoQuality.Label, AXPlayerStrings.VideoQuality, true));
                                    });
                                    settingsContainer.VideoQualitySettings.Caption = AXPlayerStrings.VideoQualityWithLabel($"{videoStreamInfo.VideoQuality.Label}, {videoStreamInfo.VideoCodec}, {videoStreamInfo.VideoQuality.Framerate}fps");
                                }
                                catch (Exception e2)
                                {
                                    Logger.Error(e2, e2.GetDescription());
                                    // Select best video stream (1080p60 in this example)
                                    videoStreamInfo = streamManifest
                                        .GetVideoOnlyStreams()
                                        .Where(s => s.VideoQuality.Label.Contains(settingsContainer.VideoQualitySettings.Current.Value))
                                        .First();

                                    Schedule(() =>
                                    {
                                        notificationOverlay.Push(new PushNotificationContainer(MaterialSymbols.Filled.Video, Color4.Green, videoStreamInfo.VideoQuality.Label, AXPlayerStrings.VideoQuality, true));
                                    });
                                    settingsContainer.VideoQualitySettings.Caption = AXPlayerStrings.VideoQualityWithLabel($"{videoStreamInfo.VideoQuality.Label}, {videoStreamInfo.VideoCodec}, {videoStreamInfo.VideoQuality.Framerate}fps");
                                }
                            }

                            videoFile = getCachedVideoFile(this.videoId) ?? string.Empty;

                            try
                            {
                                await settingsContainer.CaptionLangDropdown.RefreshCaptionLanguages(videoUrl);
                                captionEnabled.Disabled = false;
                                Schedule(() => captionButton.Enabled.Value = true);
                            }
                            catch (Exception e)
                            {
                                Logger.Error(e, e.GetDescription());
                            }

                            ClosedCaptionTrack captionTrack = null;

                            audioStreamInfo = settingsContainer.AudioQualitySettings.Current.Value;

                            try
                            {
                                if (captionEnabled.Value)
                                {
                                    var trackManifest = await game.YouTubeClient.Videos.ClosedCaptions.GetManifestAsync(videoUrl);

                                    var trackLists = trackManifest.Tracks;

                                    if (trackLists.Count == 0)
                                    {
                                        captionEnabled.Value = false;
                                        captionEnabled.Disabled = true;
                                        Schedule(() => captionButton.Enabled.Value = false);
                                    }

                                    string preferedLang = string.Empty;

                                    if (settingsContainer.CaptionLangDropdown.Current.Value != null)
                                    {
                                        preferedLang = settingsContainer.CaptionLangDropdown.Current.Value.Hl.ToString();
                                    }
                                    else
                                    {
                                        preferedLang = CultureInfo.CurrentCulture.Name;
                                    }

                                    settingsContainer.CaptionLangDropdown.Current.Value = settingsContainer.CaptionLangDropdown.Items.Where(lang => lang.Hl.Contains(preferedLang)).First();

                                    var trackInfo = trackLists.Where(track => track.Language.Code.Contains(preferedLang)).First();

                                    if (trackInfo != null)
                                    {
                                        captionTrack = await game.YouTubeClient.Videos.ClosedCaptions.GetAsync(trackInfo);

                                        if (captionEnabled.Value)
                                        {
                                            Schedule(() =>
                                            {
                                                /*
                                                alert.Text = captionLanguage.Value != ClosedCaptionLanguage.Disabled ? (trackInfo.IsAutoGenerated ? NekoPlayerStrings.SelectedCaptionAutoGen(captionLanguage.Value.GetLocalisableDescription()) : NekoPlayerStrings.SelectedCaption(captionLanguage.Value.GetLocalisableDescription())) : NekoPlayerStrings.SelectedCaption(captionLanguage.Value.GetLocalisableDescription());
                                                alert.Show();
                                                spinnerShow = Scheduler.AddDelayed(alert.Hide, 3000);
                                                */

                                                try
                                                {
                                                    ToastBase toast = new Toast(AXPlayerStrings.CaptionLanguage, settingsContainer.CaptionLangDropdown.Current.Value.Name);
                                                    onScreenDisplay.Display(toast);
                                                }
                                                catch (Exception e)
                                                {
                                                    Logger.Error(e, e.GetDescription());
                                                }
                                            });
                                        }

                                        if (MediaCache.TryGetSubtitle(this.videoId, trackInfo.Language.Code, out string srv3Path))
                                            srv3Contents = File.ReadAllText(srv3Path);
                                    }
                                }
                                else
                                {
                                    srv3Contents = string.Empty;
                                    currentVideoSource?.UpdateCaptionTrack(null, srv3Contents);
                                }
                            }
                            catch (Exception e)
                            {
                                Logger.Error(e, e.GetDescription());
                            }

                            // A normal load reuses the files from the previous run. Only an explicit cache
                            // clearing (a quality change) forces the streams to be downloaded again.
                            string cachedAudioPath = string.Empty;
                            string cachedVideoPath = string.Empty;

                            if (!clearCache)
                            {
                                MediaCache.TryGetFile(MediaCacheKind.AudioStream, this.videoId, out cachedAudioPath);
                                MediaCache.TryGetFile(MediaCacheKind.VideoStream, this.videoId, out cachedVideoPath);
                            }

                            try
                            {
                                switch (loadType)
                                {
                                    case LoadType.Full:
                                    {
                                        if (string.IsNullOrEmpty(cachedAudioPath))
                                            await downloadAudioAsync(streamManifest, audioStreamInfo, this.videoId, audioDownloadProgress);
                                        else
                                            Logger.Log($"Reusing cached audio for {this.videoId}.");

                                        if (string.IsNullOrEmpty(cachedVideoPath))
                                            videoFile = await downloadVideoAsync(streamManifest, videoStreamInfo, this.videoId, videoDownloadProgress);
                                        else
                                        {
                                            videoFile = cachedVideoPath;
                                            Logger.Log($"Reusing cached video for {this.videoId}.");
                                        }

                                        break;
                                    }
                                    case LoadType.AudioOnly:
                                    {
                                        if (string.IsNullOrEmpty(cachedAudioPath))
                                            await downloadAudioAsync(streamManifest, audioStreamInfo, this.videoId, audioDownloadProgress);
                                        else
                                            Logger.Log($"Reusing cached audio for {this.videoId}.");

                                        break;
                                    }
                                    case LoadType.VideoOnly:
                                    {
                                        if (string.IsNullOrEmpty(cachedVideoPath))
                                            videoFile = await downloadVideoAsync(streamManifest, videoStreamInfo, this.videoId, videoDownloadProgress);
                                        else
                                        {
                                            videoFile = cachedVideoPath;
                                            Logger.Log($"Reusing cached video for {this.videoId}.");
                                        }

                                        break;
                                    }
                                }
                            }
                            catch (Exception e)
                            {
                                Logger.Error(e, e.GetDescription());

                                string message = e.Message;

                                if (!hasCachedMedia(this.videoId, loadType))
                                {
                                    Schedule(() =>
                                    {
                                        notificationOverlay.Push(new PushNotificationContainer(MaterialSymbols.Filled.MinusCircle, Color4.Red, message, AXPlayerStrings.General));
                                        thumbnailContainer.Hide();
                                        videoLoadingProgressBase.Hide();
                                        loadBtnOverlayShow.Enabled.Value = true;
                                    });

                                    isVideoLoading = false;
                                    return;
                                }

                                // Everything this load needs is already cached, so a failed refresh (a locked
                                // or read-only file, for example) must not take the video down.
                                if (loadType != LoadType.AudioOnly)
                                    videoFile = getCachedVideoFile(this.videoId) ?? videoFile;

                                Schedule(() =>
                                {
                                    notificationOverlay.Push(new PushNotificationContainer(MaterialSymbols.Filled.ExclamationTriangle, Color4.Orange, message, AXPlayerStrings.General));
                                });
                            }

                            currentVideoSource = new YouTubeVideoPlayer(videoFile, getCachedAudioFile(this.videoId), captionTrack, srv3Contents, videoData, pausedTime, preloadedLiveChatReplay: getOrStartLiveChatReplayPreload(this.videoId))
                            {
                                RelativeSizeAxes = Axes.Both,
                                Anchor = Anchor.Centre,
                                Origin = Anchor.Centre,
                            };

                            //spinnerShow = Scheduler.AddDelayed(spinner.Hide, 0);

                            spinnerShow = Scheduler.AddDelayed(addVideoToScreen, 0);

                            spinnerShow = Scheduler.AddDelayed(() => playVideo(), 0);
                            Schedule(() => thumbnailContainer.Hide());
                            isVideoLoading = false;
                            loadBtnOverlayShow.Enabled.Value = true;
                        }
                        else
                        {
                            await settingsContainer.CaptionLangDropdown.RefreshCaptionLanguages(videoUrl);
                            captionEnabled.Disabled = false;
                            Schedule(() => captionButton.Enabled.Value = true);

                            StreamManifest streamManifest;

                            try
                            {
                                streamManifest = await app.YouTubeClient.Videos.Streams.GetManifestAsync(videoUrl);
                            }
                            catch (Exception e)
                            {
                                Schedule(() =>
                                {
                                    notificationOverlay.Push(new PushNotificationContainer(MaterialSymbols.Filled.MinusCircle, Color4.Red, e.Message, AXPlayerStrings.General));
                                });
                                Schedule(() => thumbnailContainer.Hide());
                                isVideoLoading = false;
                                loadBtnOverlayShow.Enabled.Value = true;
                                Schedule(() => videoLoadingProgressBase.Hide());
                                return;
                            }

                            IAudioStreamInfo audioStreamInfo;

                            try
                            {
                                if (audioQuality.Value == Config.AudioQuality.PreferHighQuality)
                                {
                                    if (alwaysUseOriginalAudio.Value == true)
                                    {
                                        Logger.Log($"Preferred audio language is: {videoData.Snippet.DefaultLanguage}");
                                        // Select best audio stream (highest bitrate)
                                        audioStreamInfo = (IAudioStreamInfo)streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.IsAudioLanguageDefault == true)
                                            .TryGetWithHighestBitrate();
                                        settingsContainer.AudioQualitySettings.Caption = AXPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                    else
                                    {
                                        Logger.Log($"Preferred audio language is: {appGlobalConfig.Get<Language>(AXPlayerSetting.AudioLanguage).ToString()}");
                                        // Select best audio stream (highest bitrate)
                                        audioStreamInfo = (IAudioStreamInfo)streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.AudioLanguage.Value.Code.Contains(appGlobalConfig.Get<Language>(AXPlayerSetting.AudioLanguage).ToString()))
                                            .TryGetWithHighestBitrate();
                                        settingsContainer.AudioQualitySettings.Caption = AXPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                }
                                else if (audioQuality.Value == Config.AudioQuality.PreferMp4a)
                                {
                                    if (alwaysUseOriginalAudio.Value == true)
                                    {
                                        Logger.Log($"Preferred audio language is: {videoData.Snippet.DefaultLanguage}");
                                        // Select best audio stream (highest bitrate)
                                        audioStreamInfo = (IAudioStreamInfo)streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.IsAudioLanguageDefault == true)
                                            .Where(s => s.AudioCodec.Contains("mp4a"))
                                            .TryGetWithHighestBitrate();
                                        settingsContainer.AudioQualitySettings.Caption = AXPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                    else
                                    {
                                        Logger.Log($"Preferred audio language is: {appGlobalConfig.Get<Language>(AXPlayerSetting.AudioLanguage).ToString()}");
                                        // Select best audio stream (highest bitrate)
                                        audioStreamInfo = (IAudioStreamInfo)streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.AudioLanguage.Value.Code.Contains(appGlobalConfig.Get<Language>(AXPlayerSetting.AudioLanguage).ToString()))
                                            .Where(s => s.AudioCodec.Contains("mp4a"))
                                            .TryGetWithHighestBitrate();
                                        settingsContainer.AudioQualitySettings.Caption = AXPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                }
                                else if (audioQuality.Value == Config.AudioQuality.PreferOpus)
                                {
                                    if (alwaysUseOriginalAudio.Value == true)
                                    {
                                        Logger.Log($"Preferred audio language is: {videoData.Snippet.DefaultLanguage}");
                                        // Select best audio stream (highest bitrate)
                                        audioStreamInfo = (IAudioStreamInfo)streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.IsAudioLanguageDefault == true)
                                            .Where(s => s.AudioCodec.Contains("opus"))
                                            .TryGetWithHighestBitrate();
                                        settingsContainer.AudioQualitySettings.Caption = AXPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                    else
                                    {
                                        Logger.Log($"Preferred audio language is: {appGlobalConfig.Get<Language>(AXPlayerSetting.AudioLanguage).ToString()}");
                                        // Select best audio stream (highest bitrate)
                                        audioStreamInfo = (IAudioStreamInfo)streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.AudioLanguage.Value.Code.Contains(appGlobalConfig.Get<Language>(AXPlayerSetting.AudioLanguage).ToString()))
                                            .Where(s => s.AudioCodec.Contains("opus"))
                                            .TryGetWithHighestBitrate();
                                        settingsContainer.AudioQualitySettings.Caption = AXPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                }
                                else
                                {
                                    if (alwaysUseOriginalAudio.Value == true)
                                    {
                                        Logger.Log($"Preferred audio language is: {videoData.Snippet.DefaultLanguage}");
                                        // Select best audio stream (highest bitrate)
                                        audioStreamInfo = streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.IsAudioLanguageDefault == true)
                                            .First();
                                        settingsContainer.AudioQualitySettings.Caption = AXPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                    else
                                    {
                                        Logger.Log($"Preferred audio language is: {appGlobalConfig.Get<Language>(AXPlayerSetting.AudioLanguage).ToString()}");
                                        // Select best audio stream (highest bitrate)
                                        audioStreamInfo = streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.AudioLanguage.Value.Code.Contains(appGlobalConfig.Get<Language>(AXPlayerSetting.AudioLanguage).ToString()))
                                            .First();
                                        settingsContainer.AudioQualitySettings.Caption = AXPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                }
                            }
                            catch (Exception e)
                            {
                                try
                                {
                                    /*
                                    // Select best audio stream (highest bitrate)
                                    audioStreamInfo = streamManifest
                                        .GetAudioOnlyStreams()
                                        .Where(s => s.IsAudioLanguageDefault == true)
                                        .TryGetWithHighestBitrate();
                                    */

                                    if (audioQuality.Value == Config.AudioQuality.PreferHighQuality)
                                    {
                                        audioStreamInfo = (IAudioStreamInfo)streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.IsAudioLanguageDefault == true)
                                            .TryGetWithHighestBitrate();
                                        settingsContainer.AudioQualitySettings.Caption = AXPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                    else if (audioQuality.Value == Config.AudioQuality.PreferMp4a)
                                    {
                                        audioStreamInfo = (IAudioStreamInfo)streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.IsAudioLanguageDefault == true)
                                            .Where(s => s.AudioCodec.Contains("mp4a"))
                                            .TryGetWithHighestBitrate();
                                        settingsContainer.AudioQualitySettings.Caption = AXPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                    else if (audioQuality.Value == Config.AudioQuality.PreferOpus)
                                    {
                                        audioStreamInfo = (IAudioStreamInfo)streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.IsAudioLanguageDefault == true)
                                            .Where(s => s.AudioCodec.Contains("opus"))
                                            .TryGetWithHighestBitrate();
                                        settingsContainer.AudioQualitySettings.Caption = AXPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                    else
                                    {
                                        audioStreamInfo = streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.IsAudioLanguageDefault == true)
                                            .First();
                                        settingsContainer.AudioQualitySettings.Caption = AXPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }

                                    Logger.Error(e, e.GetDescription());
                                    Logger.Log($"Prefer default audio language: {videoData.Snippet.DefaultLanguage}");
                                }
                                catch
                                {
                                    Logger.Log($"Prefer default audio language failed.\nFalling back to default audio language.");
                                    // Select best audio stream (highest bitrate)
                                    /*
                                    audioStreamInfo = streamManifest
                                        .GetAudioOnlyStreams()
                                        .TryGetWithHighestBitrate();
                                    */

                                    if (audioQuality.Value == Config.AudioQuality.PreferHighQuality)
                                    {
                                        audioStreamInfo = (IAudioStreamInfo)streamManifest
                                            .GetAudioOnlyStreams()
                                            .TryGetWithHighestBitrate();
                                        settingsContainer.AudioQualitySettings.Caption = AXPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                    else if (audioQuality.Value == Config.AudioQuality.PreferMp4a)
                                    {
                                        audioStreamInfo = (IAudioStreamInfo)streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.AudioCodec.Contains("mp4a"))
                                            .TryGetWithHighestBitrate();
                                        settingsContainer.AudioQualitySettings.Caption = AXPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                    else if (audioQuality.Value == Config.AudioQuality.PreferOpus)
                                    {
                                        audioStreamInfo = (IAudioStreamInfo)streamManifest
                                            .GetAudioOnlyStreams()
                                            .Where(s => s.AudioCodec.Contains("opus"))
                                            .TryGetWithHighestBitrate();
                                        settingsContainer.AudioQualitySettings.Caption = AXPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                    else
                                    {
                                        audioStreamInfo = streamManifest
                                            .GetAudioOnlyStreams()
                                            .First();
                                        settingsContainer.AudioQualitySettings.Caption = AXPlayerStrings.AudioQualityWithLabel($"{audioStreamInfo.AudioCodec}, {audioStreamInfo.Bitrate.KiloBitsPerSecond:N0}kbps");
                                    }
                                }
                            }

                            IVideoStreamInfo videoStreamInfo;

                            try
                            {
                                // Select best video stream (1080p60 in this example)
                                videoStreamInfo = streamManifest
                                    .GetVideoOnlyStreams()
                                    .Where(s => s.Container == YoutubeExplode.Videos.Streams.Container.WebM)
                                    .Where(s => s.VideoQuality.Label.Contains(settingsContainer.VideoQualitySettings.Current.Value))
                                    .First();

                                Schedule(() =>
                                {
                                    notificationOverlay.Push(new PushNotificationContainer(MaterialSymbols.Filled.Video, Color4.Green, videoStreamInfo.VideoQuality.Label, AXPlayerStrings.VideoQuality, true));
                                });
                                settingsContainer.VideoQualitySettings.Caption = AXPlayerStrings.VideoQualityWithLabel($"{videoStreamInfo.VideoQuality.Label}, {videoStreamInfo.VideoCodec}, {videoStreamInfo.VideoQuality.Framerate}fps");
                            }
                            catch (Exception e)
                            {
                                try
                                {
                                    Logger.Error(e, e.GetDescription());
                                    // Select best video stream (1080p60 in this example)
                                    videoStreamInfo = streamManifest
                                        .GetVideoOnlyStreams()
                                        .Where(s => s.Container == YoutubeExplode.Videos.Streams.Container.WebM)
                                        .TryGetWithHighestVideoQuality();

                                    Schedule(() =>
                                    {
                                        notificationOverlay.Push(new PushNotificationContainer(MaterialSymbols.Filled.Video, Color4.Green, videoStreamInfo.VideoQuality.Label, AXPlayerStrings.VideoQuality, true));
                                    });
                                    settingsContainer.VideoQualitySettings.Caption = AXPlayerStrings.VideoQualityWithLabel($"{videoStreamInfo.VideoQuality.Label}, {videoStreamInfo.VideoCodec}, {videoStreamInfo.VideoQuality.Framerate}fps");
                                }
                                catch (Exception e2)
                                {
                                    Logger.Error(e2, e2.GetDescription());
                                    // Select best video stream (1080p60 in this example)
                                    videoStreamInfo = streamManifest
                                        .GetVideoOnlyStreams()
                                        .Where(s => s.VideoQuality.Label.Contains(settingsContainer.VideoQualitySettings.Current.Value))
                                        .First();

                                    Schedule(() =>
                                    {
                                        notificationOverlay.Push(new PushNotificationContainer(MaterialSymbols.Filled.Video, Color4.Green, videoStreamInfo.VideoQuality.Label, AXPlayerStrings.VideoQuality, true));
                                    });
                                    settingsContainer.VideoQualitySettings.Caption = AXPlayerStrings.VideoQualityWithLabel($"{videoStreamInfo.VideoQuality.Label}, {videoStreamInfo.VideoCodec}, {videoStreamInfo.VideoQuality.Framerate}fps");
                                }
                            }

                            ClosedCaptionTrack captionTrack = null;

                            audioStreamInfo = settingsContainer.AudioQualitySettings.Current.Value;

                            try
                            {
                                if (captionEnabled.Value)
                                {
                                    var trackManifest = await game.YouTubeClient.Videos.ClosedCaptions.GetManifestAsync(videoUrl);

                                    var trackLists = trackManifest.Tracks;

                                    if (trackLists.Count == 0)
                                    {
                                        captionEnabled.Value = false;
                                        captionEnabled.Disabled = true;
                                        Schedule(() => captionButton.Enabled.Value = false);
                                    }

                                    string preferedLang = string.Empty;

                                    if (settingsContainer.CaptionLangDropdown.Current.Value != null)
                                    {
                                        preferedLang = settingsContainer.CaptionLangDropdown.Current.Value.Hl.ToString();
                                    }
                                    else
                                    {
                                        preferedLang = CultureInfo.CurrentCulture.Name;
                                    }

                                    settingsContainer.CaptionLangDropdown.Current.Value = settingsContainer.CaptionLangDropdown.Items.Where(lang => lang.Hl.Contains(preferedLang)).First();

                                    var trackInfo = trackLists.Where(track => track.Language.Code.Contains(preferedLang)).First();

                                    if (trackInfo != null)
                                    {
                                        captionTrack = await game.YouTubeClient.Videos.ClosedCaptions.GetAsync(trackInfo);

                                        if (captionEnabled.Value)
                                        {
                                            Schedule(() =>
                                            {
                                                try
                                                {
                                                    ToastBase toast = new Toast(AXPlayerStrings.CaptionLanguage, settingsContainer.CaptionLangDropdown.Current.Value.Name);
                                                    onScreenDisplay.Display(toast);
                                                }
                                                catch (Exception e)
                                                {
                                                    Logger.Error(e, e.GetDescription());
                                                }
                                            });
                                        }

                                        if (MediaCache.TryGetSubtitle(this.videoId, trackInfo.Language.Code, out string srv3Path))
                                            srv3Contents = File.ReadAllText(srv3Path);
                                    }
                                }
                                else
                                {
                                    srv3Contents = string.Empty;
                                    currentVideoSource?.UpdateCaptionTrack(null, srv3Contents);
                                }
                            }
                            catch (Exception e)
                            {
                                Logger.Error(e, e.GetDescription());
                            }

                            videoFile = getCachedVideoFile(this.videoId) ?? string.Empty;

                            currentVideoSource = new YouTubeVideoPlayer(videoFile, getCachedAudioFile(this.videoId), captionTrack, srv3Contents, videoData, pausedTime, preloadedLiveChatReplay: getOrStartLiveChatReplayPreload(this.videoId))
                            {
                                RelativeSizeAxes = Axes.Both,
                                Anchor = Anchor.Centre,
                                Origin = Anchor.Centre,
                            };

                            //spinnerShow = Scheduler.AddDelayed(spinner.Hide, 0);

                            spinnerShow = Scheduler.AddDelayed(addVideoToScreen, 0);

                            spinnerShow = Scheduler.AddDelayed(() => playVideo(), 0);
                            Schedule(() => thumbnailContainer.Hide());
                            isVideoLoading = false;
                            loadBtnOverlayShow.Enabled.Value = true;
                        }
                    }
                    else
                    {
                        /*
                        Toast toast = new Toast(NekoPlayerStrings.General, NekoPlayerStrings.NoVideoIdError);

                        onScreenDisplay.Display(toast);
                        */
                    }
                });
            }, cancellationToken).FireAndForget();
        }

        [Resolved]
        private OnScreenDisplay onScreenDisplay { get; set; }

        [Resolved]
        private AXPlayerApp game { get; set; }

        public void ShowSettingsOverlayAtName(string name)
        {
            if (!settingsContainer.IsVisible)
                showOverlayContainer(settingsContainer);

            settingsContainer.ShowSettingsOverlayAtName(name);
        }

        public void OnReleased(KeyBindingReleaseEvent<GlobalAction> e)
        {
        }

        public void OpenSettings()
        {
            Schedule(() =>
            {
                hideOverlays();
                showOverlayContainer(settingsContainer);
            });
        }

        public void TogglePreservePitch()
        {
            Schedule(() => adjustPitch.Value = !adjustPitch.Value);
        }

        public void SelectPlaylist(string id)
        {
            Task.Run(async () => SetPlaylist(id));
        }

        public void OpenMyPlaylists()
        {
            Schedule(() =>
            {
                hideOverlays();
                showOverlayContainer(myPlaylistsOverlay);
            });
        }

        public void OpenAudioEffects()
        {
            Schedule(() =>
            {
                hideOverlays();
                showOverlayContainer(audioEffectsOverlay);
            });
        }

        public void SelectVideo(string id)
        {
            Schedule(() => hideOverlays());
            ClearPlaylistItems();
            Task.Run(async () =>
            {
                Schedule(async () =>
                {
                    SetVideoSource(id);
                });
            });
        }

        public enum LoadType
        {
            Full,
            VideoOnly,
            AudioOnly,
        }
    }
}
