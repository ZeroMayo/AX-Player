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
using PrismPlayer.App.Audio;
using PrismPlayer.App.Config;
using PrismPlayer.App.Extensions;
using PrismPlayer.App.Graphics;
using PrismPlayer.App.Graphics.Containers;
using PrismPlayer.App.Graphics.UserInterface;
using PrismPlayer.App.Graphics.Videos;
using PrismPlayer.App.Input.Binding;
using PrismPlayer.App.Localisation;
using PrismPlayer.App.Online;
using PrismPlayer.App.Overlays;
using PrismPlayer.App.Overlays.OSD;
using PrismPlayer.App.Utils;
using osu.Framework;
using osu.Framework.Allocation;
using osu.Framework.Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Input.Events;
using osu.Framework.Logging;
using osu.Framework.Threading;
using osuTK.Graphics;
using YoutubeExplode.Converter;
using YoutubeExplode.Videos.ClosedCaptions;
using YoutubeExplode.Videos.Streams;
using static PrismPlayer.App.Graphics.Videos.YouTubeVideoPlayer.KeyBindingAnimations;
using Language = PrismPlayer.App.Localisation.Language;

namespace PrismPlayer.App.Screens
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
        /// Creates the player of the currently loaded video and makes it the current source. The live chat replay and the
        /// SponsorBlock segments are usually already being fetched, so the player can start with them instead of waiting
        /// for another request.
        /// </summary>
        private void createVideoPlayer(string videoFile, ClosedCaptionTrack captionTrack, string srv3Contents, double pausedTime)
        {
            var player = new YouTubeVideoPlayer(videoFile, getCachedAudioFile(videoId), captionTrack, srv3Contents, videoData, pausedTime,
                preloadedLiveChatReplay: getOrStartLiveChatReplayPreload(videoId),
                preloadedSponsorBlockSegments: getPreloadedSponsorBlockSegments(videoId))
            {
                RelativeSizeAxes = Axes.Both,
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
            };

            currentVideoSource = player;

            // Segments that arrive after the player was created (or when the categories change) mark the seek bar.
            player.OnSponsorBlockSegmentsChanged = _ => Schedule(() =>
            {
                if (currentVideoSource == player)
                    updateSponsorBlockMarkers(player);
            });

            // SponsorBlock chapters arrive after the player was created as well, so the dots are refreshed then.
            player.OnChaptersChanged = _ => Schedule(() =>
            {
                if (currentVideoSource == player)
                    updateChapters(player);
            });

            updateSponsorBlockMarkers(player);
            updateChapters(player);
        }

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
                updatePresence();
            };

            currentVideoSource.PlaybackSpeed.BindValueChanged(speed =>
            {
                updatePlaybackSpeedDisplay();
            });

            if (timestampInURL(videoUrl))
                Schedule(() => seekTo(parseTimestampFromURL(videoUrl)));

            configureVideoCompleted(currentVideoSource);
            currentVideoSource.OnUpdateAction = updateCustomMix;
            queueNextPlaylistVideoForCustomMix();

            updatePresence();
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

        private readonly ConcurrentDictionary<string, byte> playlistVideoCachesInProgress = new ConcurrentDictionary<string, byte>();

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
            cancelCustomMix();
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
                    _ = getOrStartLiveChatReplayPreload(this.videoId);
                    preloadSponsorBlockSegments(this.videoId);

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

                    // The markers of the previous video are laid out with its length, so both go away together.
                    Schedule(() =>
                    {
                        videoDurationBindable.Value = 0;
                        updateSponsorBlockMarkers(null);
                        updateChapters(null);
                    });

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

                            // Video-only reloads normally keep the existing audio cache entry. If it has
                            // gone missing, restore it before constructing a player that opens the file.
                            if (!MediaCache.TryGetFile(MediaCacheKind.AudioStream, this.videoId, out _))
                            {
                                try
                                {
                                    await downloadAudioAsync(streamManifest, audioStreamInfo, this.videoId, audioDownloadProgress);
                                }
                                catch (Exception e)
                                {
                                    Logger.Error(e, e.GetDescription());
                                    Schedule(() =>
                                    {
                                        notificationOverlay.Push(new PushNotificationContainer(MaterialSymbols.Filled.MinusCircle, Color4.Red, e.Message, AXPlayerStrings.General));
                                        thumbnailContainer.Hide();
                                        videoLoadingProgressBase.Hide();
                                        loadBtnOverlayShow.Enabled.Value = true;
                                    });

                                    isVideoLoading = false;
                                    return;
                                }
                            }

                            if (!MediaCache.TryGetFile(MediaCacheKind.AudioStream, this.videoId, out _))
                            {
                                Logger.Log($"Audio cache is unavailable for {this.videoId}; playback cannot start.", LoggingTarget.Runtime, LogLevel.Error);
                                Schedule(() =>
                                {
                                    thumbnailContainer.Hide();
                                    videoLoadingProgressBase.Hide();
                                    loadBtnOverlayShow.Enabled.Value = true;
                                });

                                isVideoLoading = false;
                                return;
                            }

                            createVideoPlayer(videoFile, captionTrack, srv3Contents, pausedTime);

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

                            createVideoPlayer(videoFile, captionTrack, srv3Contents, pausedTime);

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
        private PrismPlayerApp game { get; set; }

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
