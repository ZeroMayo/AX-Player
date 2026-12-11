// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AXPlayer.App.Audio;
using AXPlayer.App.Audio.CustomMix;
using AXPlayer.App.Config;
using AXPlayer.App.Extensions;
using AXPlayer.App.Graphics.UserInterface;
using AXPlayer.App.Graphics.Videos;
using AXPlayer.App.Utils;
using osu.Framework.Extensions;
using osu.Framework.Graphics;
using osu.Framework.Logging;
using osuTK;

namespace AXPlayer.App.Screens
{
    public partial class MainAppView
    {
        /// <summary>
        /// The extra time before a transition in which the next video is downloaded, analysed and preloaded.
        /// </summary>
        private const double custom_mix_prepare_padding_seconds = 8;

        /// <summary>
        /// The largest amount of time before a transition in which preloading starts.
        /// </summary>
        private const double custom_mix_max_prepare_lead_seconds = 60;

        private YouTubeVideoPlayer customMixOutgoing;
        private YouTubeVideoPlayer customMixIncoming;
        private string customMixVideoId = string.Empty;
        private Google.Apis.YouTube.v3.Data.Video customMixVideoData;
        private CustomMixPlan customMixPlan;
        private double? customMixNormalizeVolume;
        private double customMixPreviousNormalizeVolume = 1;
        private bool customMixStarted;
        private bool customMixSourceSwitched;
        private bool customMixPreparing;
        private int customMixGeneration;
        private DateTime customMixNextPrepareAttemptUtc = DateTime.MinValue;
        private CustomMixAudioProcessor customMixAudioProcessor;
        private bool customMixPreviewResumePlayback;

        private readonly List<CustomMixTransitionButton> customMixTransitionButtons = new List<CustomMixTransitionButton>();

        /// <summary>
        /// Players whose video already ended with a transition but whose audio is still heard until the end of its
        /// own track. Only the video of a video ends with the transition, the audio always plays to its end.
        /// </summary>
        private readonly List<YouTubeVideoPlayer> customMixDrainingAudio = new List<YouTubeVideoPlayer>();

        private bool customMixEnabled => appGlobalConfig.Get<bool>(AXPlayerSetting.CustomMixEnabled);

        /// <summary>
        /// Opens the editor for the transition that follows the given playlist item.
        /// </summary>
        private void openCustomMixEditor(int boundaryIndex)
        {
            if (playlists == null || boundaryIndex < 0 || boundaryIndex + 1 >= playlists.Count)
                return;

            string outgoingVideoId = playlists[boundaryIndex].Snippet.ResourceId.VideoId;
            string incomingVideoId = playlists[boundaryIndex + 1].Snippet.ResourceId.VideoId;

            if (string.IsNullOrEmpty(outgoingVideoId) || string.IsNullOrEmpty(incomingVideoId))
                return;

            CustomMixTransition transition = appGlobalConfig.CreateOrLoadCustomMixTransition(outgoingVideoId, incomingVideoId);

            customMixEditorOverlay.SaveAction = value =>
            {
                appGlobalConfig.SaveCustomMixTransition(value);

                // Saving a mix means the user wants to hear it between the videos, so the feature cannot stay off.
                appGlobalConfig.GetBindable<bool>(AXPlayerSetting.CustomMixEnabled).Value = true;

                refreshCustomMixButtons();
            };

            customMixEditorOverlay.ClearAction = () =>
            {
                appGlobalConfig.DeleteCustomMixTransition(outgoingVideoId, incomingVideoId);
                refreshCustomMixButtons();
            };

            customMixEditorOverlay.CloseAction = () =>
            {
                hideOverlayContainer(customMixEditorOverlay);
                showOverlayContainer(playlistOverlay);
            };
            customMixEditorOverlay.PreviewStateChanged = onCustomMixPreviewStateChanged;
            customMixEditorOverlay.PreviewAudioProvider = () => (getCachedAudioFile(outgoingVideoId), getCachedAudioFile(incomingVideoId));
            customMixEditorOverlay.FFmpegPathProvider = () => app.GetFFmpegPath();

            // The preview needs the audio of both videos. The outgoing one is almost always cached already, the
            // incoming one is downloaded here when it is not, so the transition can be listened to right away.
            if (getCachedAudioFile(outgoingVideoId) == null)
                queuePlaylistVideoCache(boundaryIndex);

            if (getCachedAudioFile(incomingVideoId) == null)
                queuePlaylistVideoCache(boundaryIndex + 1);
            customMixEditorOverlay.LoadTransition(transition, playlists[boundaryIndex].Snippet.Title, playlists[boundaryIndex + 1].Snippet.Title);

            hideOverlays();
            showOverlayContainer(customMixEditorOverlay);
        }

        /// <summary>
        /// Pauses the video while a transition is previewed, so the preview is heard without the video on top of it.
        /// </summary>
        private void onCustomMixPreviewStateChanged(bool previewing)
        {
            if (previewing)
            {
                customMixPreviewResumePlayback = currentVideoSource != null && currentVideoSource.IsPlaying();

                if (customMixPreviewResumePlayback)
                    currentVideoSource.Pause();

                return;
            }

            if (!customMixPreviewResumePlayback)
                return;

            customMixPreviewResumePlayback = false;
            currentVideoSource?.Play();
        }

        private void refreshCustomMixButtons()
        {
            foreach (CustomMixTransitionButton button in customMixTransitionButtons)
                button.UpdateState(appGlobalConfig.HasCustomMixTransition(button.OutgoingVideoId, button.IncomingVideoId));
        }

        private double customMixDefaultDuration => Math.Clamp(
            appGlobalConfig.Get<float>(AXPlayerSetting.CustomMixDefaultDuration),
            (float)CustomMixTransition.MIN_DURATION,
            (float)CustomMixTransition.MAX_DURATION);

        private void configureVideoCompleted(YouTubeVideoPlayer source)
        {
            source.OnVideoCompleted = () =>
            {
                if (customMixOutgoing == source && customMixIncoming != null)
                {
                    if (repeat.Value)
                    {
                        cancelCustomMix();
                    }
                    else if (customMixIncoming.IsReady && customMixStarted)
                    {
                        finishCustomMix();
                        return;
                    }
                    else
                    {
                        cancelCustomMix();
                    }
                }

                if (source != currentVideoSource)
                    return;

                if (exitOnVideoFinished)
                {
                    Schedule(() => app.AttemptExit(false));
                    return;
                }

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

        /// <summary>
        /// Returns the transition the user mixed for the boundary that follows the given playlist item.
        /// </summary>
        private CustomMixTransition getCustomMixTransitionForBoundary(int playlistIndex)
        {
            if (playlists == null || playlistIndex < 0 || playlistIndex + 1 >= playlists.Count)
                return null;

            string outgoingId = playlists[playlistIndex].Snippet.ResourceId.VideoId;
            string incomingId = playlists[playlistIndex + 1].Snippet.ResourceId.VideoId;

            if (string.IsNullOrEmpty(outgoingId) || string.IsNullOrEmpty(incomingId))
                return null;

            CustomMixTransition transition = appGlobalConfig.GetCustomMixTransition(outgoingId, incomingId);

            // A transition the user turned off falls back to the crossfade that was analysed for the boundary.
            return transition != null && transition.Enabled ? transition : null;
        }

        private void updateCustomMix()
        {
            if (playlists == null || repeat.Value || currentVideoSource == null || playlistItemIndex >= playlists.Count - 1)
            {
                cancelCustomMix();
                return;
            }

            if (customMixStarted)
            {
                updateCustomMixProgress();
                return;
            }

            CustomMixTransition transition = getCustomMixTransitionForBoundary(playlistItemIndex);

            // A boundary the user mixed always plays its mix, so what the editor previewed is heard between the
            // videos even when the automatic transitions are turned off.
            if (!customMixEnabled && transition == null)
            {
                cancelCustomMix();
                return;
            }

            // A boundary without a custom mix still crossfades, using the analysed plan with the default duration.
            double requestedLead = transition != null
                ? Math.Max(transition.TransitionStart, transition.TransitionDuration)
                : customMixDefaultDuration;

            double prepareLead = Math.Clamp(requestedLead + custom_mix_prepare_padding_seconds, 10, custom_mix_max_prepare_lead_seconds);

            double remaining = currentVideoSource.VideoProgress.MaxValue - currentVideoSource.VideoProgress.Value;

            if (customMixIncoming == null && !customMixPreparing && remaining > 0 && remaining <= prepareLead && DateTime.UtcNow >= customMixNextPrepareAttemptUtc)
                beginCustomMixPreparation(transition);

            if (customMixIncoming == null || customMixPlan == null)
                return;

            double audibleRemaining = currentVideoSource.VideoProgress.MaxValue - currentVideoSource.VideoProgress.Value - customMixPlan.OutgoingTailSilence;

            if (!customMixStarted && currentVideoSource.IsPlaying() && audibleRemaining <= customMixPlan.StartLead)
            {
                if (!customMixIncoming.IsReady)
                    return;

                startCustomMix();
            }

            if (!customMixStarted && remaining > prepareLead + 1)
                cancelCustomMix();
        }

        private void beginCustomMixPreparation(CustomMixTransition transition)
        {
            if (playlists == null || currentVideoSource == null || playlistItemIndex + 1 >= playlists.Count)
                return;

            int capturedIndex = playlistItemIndex;
            YouTubeVideoPlayer outgoing = currentVideoSource;
            string nextVideoId = playlists[capturedIndex + 1].Snippet.ResourceId.VideoId;
            double configuredDuration = transition?.TransitionDuration ?? customMixDefaultDuration;
            bool trimSilence = appGlobalConfig.Get<bool>(AXPlayerSetting.CustomMixSilenceTrim);

            if (string.IsNullOrEmpty(nextVideoId))
            {
                customMixNextPrepareAttemptUtc = DateTime.UtcNow.AddSeconds(2);
                return;
            }

            // Never read files that are still being written by the background cache download.
            if (playlistVideoCachesInProgress.ContainsKey(nextVideoId))
            {
                customMixNextPrepareAttemptUtc = DateTime.UtcNow.AddSeconds(1);
                return;
            }

            string audioFile = getCachedAudioFile(nextVideoId);
            string cachedVideoFile = getCachedVideoFile(nextVideoId);

            if (cachedVideoFile == null || audioFile == null)
            {
                // The next track is not cached yet. Download it in the background and try again shortly.
                queuePlaylistVideoCache(capturedIndex + 1);
                customMixNextPrepareAttemptUtc = DateTime.UtcNow.AddSeconds(1.5);
                return;
            }

            string currentAudioFile = getCachedAudioFile(videoId);
            string ffmpegPath = app.GetFFmpegPath();
            double outgoingDuration = outgoing.VideoProgress.MaxValue;
            double previousNormalizeVolume = app.CurrentTrackNormalizeVolume.Value;
            int attemptId = ++customMixGeneration;

            customMixPreparing = true;
            customMixPreviousNormalizeVolume = previousNormalizeVolume;
            customMixNextPrepareAttemptUtc = DateTime.MaxValue;

            Task.Run(async () =>
            {
                CrossfadeAnalysis outgoingAnalysis = CrossfadeAnalysis.Empty;
                CrossfadeAnalysis incomingAnalysis = CrossfadeAnalysis.Empty;
                Google.Apis.YouTube.v3.Data.Video nextVideoData = null;

                // Loudness analysis can take longer than the silence analysis, so run it separately and
                // do not block creating the incoming player on it.
                Task<double?> normalizeVolumeTask = Task.Run(() => analyseCrossfadeNormalizeVolume(audioFile));

                try
                {
                    Task<CrossfadeAnalysis> outgoingAnalysisTask = CrossfadeAnalyzer.AnalyseAsync(currentAudioFile, ffmpegPath);
                    Task<CrossfadeAnalysis> incomingAnalysisTask = CrossfadeAnalyzer.AnalyseAsync(audioFile, ffmpegPath);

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
                    if (attemptId != customMixGeneration)
                        return;

                    customMixPreparing = false;

                    if (!ReferenceEquals(currentVideoSource, outgoing) || playlistItemIndex != capturedIndex)
                    {
                        customMixNextPrepareAttemptUtc = DateTime.MinValue;
                        return;
                    }

                    if (nextVideoData == null)
                    {
                        customMixNextPrepareAttemptUtc = DateTime.UtcNow.AddSeconds(2);
                        return;
                    }

                    try
                    {
                        CustomMixPlan plan = transition != null
                            ? CustomMixPlan.FromTransition(transition, outgoingDuration, outgoingAnalysis.TailSilenceSeconds, trimSilence)
                            : CustomMixPlan.FromCrossfadePlan(CrossfadePlan.Create(outgoingAnalysis, incomingAnalysis, configuredDuration, outgoingDuration, trimSilence));

                        customMixPlan = plan;
                        customMixVideoId = nextVideoId;
                        customMixVideoData = nextVideoData;
                        customMixNormalizeVolume = null;
                        customMixOutgoing = outgoing;
                        customMixIncoming = new YouTubeVideoPlayer(cachedVideoFile, audioFile, null, string.Empty, nextVideoData, plan.IncomingStartOffset, 0, true, false,
                                                                     preloadedLiveChatReplay: getOrStartLiveChatReplayPreload(nextVideoId),
                                                                     preloadedSponsorBlockSegments: getPreloadedSponsorBlockSegments(nextVideoId))
                        {
                            RelativeSizeAxes = Axes.Both,
                            Alpha = 0,
                            Anchor = Anchor.Centre,
                            Origin = Anchor.Centre,
                            Scale = new Vector2(1.045f),
                            OnSeekAction = () => updatePresence(discordRichPresence.Value),
                        };

                        // The transition can last long enough for the segments to arrive after the player was created,
                        // and the seek bar follows whichever player is playing at the time.
                        customMixIncoming.OnSponsorBlockSegmentsChanged = _ => Schedule(() =>
                        {
                            if (ReferenceEquals(currentVideoSource, customMixIncoming))
                                updateSponsorBlockMarkers(customMixIncoming);
                        });

                        customMixStarted = false;
                        customMixSourceSwitched = false;
                        videoContainer.Add(customMixIncoming);
                    }
                    catch (Exception e)
                    {
                        Logger.Error(e, e.GetDescription());
                        cancelCustomMix();
                    }
                });

                double? incomingNormalizeVolume = await normalizeVolumeTask.ConfigureAwait(false);

                Schedule(() =>
                {
                    if (attemptId != customMixGeneration || incomingNormalizeVolume == null)
                        return;

                    customMixNormalizeVolume = incomingNormalizeVolume;

                    // If the transition already completed before loudness analysis finished, still apply
                    // the correct normalisation for the track that is now playing.
                    if (videoId == nextVideoId && customMixIncoming == null)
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

        private void startCustomMix()
        {
            if (customMixIncoming == null || customMixPlan == null || currentVideoSource == null)
                return;

            customMixStarted = true;
            customMixIncoming.SetPlaybackSpeed(playbackSpeed.Value);
            customMixIncoming.Play();
            queuePlaylistVideoCache(playlistItemIndex + 2);
        }

        private void queueNextPlaylistVideoForCustomMix()
        {
            if (!customMixEnabled)
                return;

            queuePlaylistVideoCache(playlistItemIndex + 1);
        }

        private void updateCustomMixProgress()
        {
            if (customMixOutgoing == null || customMixIncoming == null || customMixPlan == null)
            {
                cancelCustomMix();
                return;
            }

            if (customMixOutgoing.IsPlaying())
            {
                if (!customMixIncoming.IsPlaying())
                    customMixIncoming.Play();

                double progress = getCustomMixProgress();
                applyCustomMixProgress(progress);

                if (!customMixSourceSwitched && progress >= 0.5)
                    switchCustomMixSource();

                if (progress >= 1)
                    finishCustomMix();
            }
            else
            {
                // The outgoing track stopped before the transition reached its end. When it simply ended (or the
                // incoming track is already the current source) the transition is over, so it is completed instead
                // of pausing the incoming track: pausing it stopped the video the user is watching the moment the
                // transition ended.
                bool outgoingReachedEnd = customMixOutgoing.HasReachedEnd;

                if (CrossfadePlayback.ShouldCompleteTransition(outgoingReachedEnd, customMixSourceSwitched))
                {
                    YouTubeVideoPlayer incoming = customMixIncoming;
                    finishCustomMix();

                    // The outgoing track ended on its own, so the pause that kept the preloaded preview in
                    // sync with it must not carry over to the track that is playing now.
                    if (outgoingReachedEnd && incoming.IsPlaybackAvailable && !incoming.IsPlaying())
                        incoming.Play();

                    return;
                }

                // Before the midpoint the incoming track is only a preloaded preview, so it follows the
                // paused or seeking outgoing track to stay in sync.
                if (customMixIncoming.IsPlaying())
                    customMixIncoming.Pause();
            }
        }

        /// <summary>
        /// Returns how far the transition has progressed, from 0 (its start) to 1 (fully mixed).
        /// </summary>
        private double getCustomMixProgress()
        {
            double outgoingRemaining = customMixOutgoing.VideoProgress.MaxValue - customMixOutgoing.VideoProgress.Value;
            double audibleRemaining = outgoingRemaining - customMixPlan.OutgoingTailSilence;
            double elapsed = customMixPlan.StartLead - audibleRemaining;

            return Math.Clamp(elapsed / Math.Max(0.1, customMixPlan.Duration), 0, 1);
        }

        private void applyCustomMixProgress(double progress)
        {
            double easedProgress = progress * progress * progress * ((progress * ((progress * 6) - 15)) + 10);

            double outgoingVolume;
            double incomingVolume;

            CustomMixTransition transition = customMixPlan.Transition;
            CustomMixMixState state;

            if (transition != null)
            {
                state = CustomMixEvaluator.Evaluate(transition, progress);
                outgoingVolume = state.OutgoingVolume;
                incomingVolume = state.IncomingVolume;
            }
            else
            {
                double fadeAngle = easedProgress * Math.PI / 2;
                outgoingVolume = Math.Cos(fadeAngle);
                incomingVolume = Math.Sin(fadeAngle);
                state = CustomMixMixState.Neutral;
            }

            customMixOutgoing.Alpha = (float)Math.Clamp(outgoingVolume, 0, 1);
            customMixOutgoing.Scale = new Vector2((float)(1 - (easedProgress * 0.035)));
            customMixOutgoing.SetTransitionVolume(outgoingVolume);
            customMixIncoming.Alpha = (float)Math.Clamp(incomingVolume, 0, 1);
            customMixIncoming.Scale = new Vector2((float)(1.045 - (easedProgress * 0.045)));
            customMixIncoming.SetTransitionVolume(incomingVolume);

            if (transition == null)
                resetCustomMixAudio();
            else
                applyCustomMixAudio(state);
        }

        private void applyCustomMixAudio(CustomMixMixState state)
        {
            customMixAudioProcessor ??= new CustomMixAudioProcessor(app.Audio.TrackMixer);

            if (state.IsNeutral)
                customMixAudioProcessor.Reset();
            else
                customMixAudioProcessor.Apply(state);
        }

        private void resetCustomMixAudio()
        {
            customMixAudioProcessor?.Reset();
        }

        private void finishCustomMix()
        {
            if (customMixIncoming == null || customMixOutgoing == null)
                return;

            if (!customMixSourceSwitched)
                switchCustomMixSource();

            customMixIncoming.Alpha = 1;
            customMixIncoming.Scale = new Vector2(1);
            customMixIncoming.SetTransitionVolume(1);

            // Only the video of the outgoing ends with the transition. Its audio is left untouched and keeps
            // playing to the end of its own track, so it is not drawn any more and is removed once it finished.
            customMixOutgoing.Alpha = 0;
            customMixDrainingAudio.Add(customMixOutgoing);

            // The incoming track is normalised from here on, since normalisation is applied globally to all
            // tracks, including the outgoing audio that is still draining.
            if (customMixNormalizeVolume.HasValue)
                app.CurrentTrackNormalizeVolume.Value = customMixNormalizeVolume.Value;

            updatePlaylistItemStates();
            clearCustomMixState();
        }

        private void switchCustomMixSource()
        {
            if (customMixIncoming == null || customMixOutgoing == null || customMixSourceSwitched)
                return;

            currentVideoSource = customMixIncoming;
            videoId = customMixVideoId;
            videoData = customMixVideoData;
            playlistItemIndex++;
            configureVideoCompleted(customMixIncoming);
            customMixIncoming.OnUpdateAction = updateCustomMix;
            customMixOutgoing.OnUpdateAction = null;
            customMixOutgoing.DeactivateMediaSession();
            customMixIncoming.ActivateMediaSession();
            customMixSourceSwitched = true;
            updateSponsorBlockMarkers(customMixIncoming);
            queueNextPlaylistVideoForCustomMix();

            updatePlaylistItemStates();

            updateVideoMetadata(videoId);

            recordWatchHistory(videoId);
            updatePresence(discordRichPresence.Value);
        }

        /// <summary>
        /// Removes the players whose video ended with a transition once their audio reached its end too.
        /// </summary>
        private void updateCustomMixDrainingAudio()
        {
            for (int i = customMixDrainingAudio.Count - 1; i >= 0; i--)
            {
                YouTubeVideoPlayer player = customMixDrainingAudio[i];

                // The player is disposed together with the video container when another video is loaded, so it
                // only has to be expired while it is still part of the scene.
                if (player.Parent != null && !player.HasReachedEnd)
                    continue;

                customMixDrainingAudio.RemoveAt(i);

                if (player.Parent != null)
                    player.Expire();
            }
        }

        private void updatePlaylistItemStates()
        {
            if (playlistItemIndex < 0 || playlistItemIndex >= playlistItemViews.Count)
                return;

            foreach (PlaylistItemView playlistItemView in playlistItemViews)
            {
                playlistItemView.UpdateState(false);
            }

            playlistItemViews[playlistItemIndex].UpdateState(true);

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
        }

        private void cancelCustomMix()
        {
            // If the incoming track is already the current one, complete the transition instead of
            // removing the track that is currently playing.
            if (customMixSourceSwitched && customMixIncoming != null)
            {
                finishCustomMix();
                return;
            }

            customMixGeneration++;
            customMixPreparing = false;

            if (customMixIncoming != null)
                customMixIncoming.Expire();

            if (customMixOutgoing != null)
            {
                customMixOutgoing.Alpha = 1;
                customMixOutgoing.Scale = new Vector2(1);
                customMixOutgoing.SetTransitionVolume(1);
                app.CurrentTrackNormalizeVolume.Value = customMixPreviousNormalizeVolume;
            }

            clearCustomMixState();
        }

        private void clearCustomMixState()
        {
            customMixOutgoing = null;
            customMixIncoming = null;
            customMixVideoId = string.Empty;
            customMixVideoData = null;
            customMixPlan = null;
            customMixNormalizeVolume = null;
            customMixStarted = false;
            customMixSourceSwitched = false;
            customMixPreparing = false;
            customMixNextPrepareAttemptUtc = DateTime.MinValue;

            resetCustomMixAudio();
        }
    }
}
