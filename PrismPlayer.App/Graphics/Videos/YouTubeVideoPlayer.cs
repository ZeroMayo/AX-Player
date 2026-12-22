// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using PrismPlayer.App.Config;
using PrismPlayer.App.Extensions;
using PrismPlayer.App.Graphics.Caption;
using PrismPlayer.App.Graphics.Containers;
using PrismPlayer.App.Graphics.Shaders.New;
using PrismPlayer.App.Graphics.Shaders.New.Bloom;
using PrismPlayer.App.Graphics.Shaders.New.Chromatic;
using PrismPlayer.App.Graphics.Shaders.New.CRT;
using PrismPlayer.App.Graphics.Shaders.New.FiftiesTV;
using PrismPlayer.App.Graphics.Shaders.New.Grayscale;
using PrismPlayer.App.Graphics.Shaders.New.HueShift;
using PrismPlayer.App.Graphics.Shaders.New.Interpolation;
using PrismPlayer.App.Graphics.Shaders.New.MotionBlur;
using PrismPlayer.App.Graphics.Shaders.New.RetroTV;
using PrismPlayer.App.Graphics.Transitions;
using PrismPlayer.App.Graphics.UserInterface;
using PrismPlayer.App.Graphics.UserInterface.NiconicoComments;
using PrismPlayer.App.Graphics.UserInterfaceV3;
using PrismPlayer.App.Localisation;
using PrismPlayer.App.Online;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Audio.Track;
using osu.Framework.Bindables;
using osu.Framework.Configuration;
using osu.Framework.Extensions;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Audio;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.Video;
using osu.Framework.Logging;
using osu.Framework.Timing;
using osuTK;
using osuTK.Graphics;
using YoutubeExplode.Videos.ClosedCaptions;

namespace PrismPlayer.App.Graphics.Videos
{
    public partial class YouTubeVideoPlayer : Container
    {
        private const double milliseconds_per_second = 1000;
        private const double video_sync_tolerance = 10;
        private const double seek_interval = 5000;

        private Video video = null!;
        private Track track = null!;
        private DrawableTrack drawableTrack = null!;
        private readonly Google.Apis.YouTube.v3.Data.Video videoData;

        private readonly string fileName_Video;
        private readonly string fileName_Audio;
        private string srv3Contents = null!;
        private ClosedCaptionTrack closedCaptionTrack;

        private StopwatchClock rateAdjustClock = null!;
        private DecouplingFramedClock framedClock = null!;

        private BufferedContainer blurContainer = null!;
        private ProgressiveBlurContainer progressiveBlurContainer = null!;

        /// <summary>
        /// Controls how strongly the progressive top and bottom edge blur is applied, from 0 to 1.
        /// </summary>
        public float ProgressiveBlurOpacity
        {
            get => progressiveBlurContainer.BlurOpacity;
            set => progressiveBlurContainer.BlurOpacity = value;
        }

        public Bindable<double> PlaybackSpeed = null!;

        private bool playbackAvailable = true;

        /// <summary>
        /// Whether this player can still receive playback commands. Becomes <c>false</c> once the player is disposed.
        /// </summary>
        public bool IsPlaybackAvailable => playbackAvailable;

        private AXPlayerConfigManager appConfig = null!;

        private readonly double resumeFromTime;
        private readonly double initialVolume;
        private readonly bool startPaused;
        private bool mediaSessionEnabled;
        private bool trackFinished;

        public Action? OnVideoCompleted = null!;

        public Action? OnSeekAction = null!;
        public Action? OnUpdateAction = null!;

        private Container liveChatOverlayContainer;

        private MediaSessionControls mediaSessionControls = null!;

        private LiveChatReplayOverlay liveChatOverlay = null!;
        private IconButton liveChatToggleButton = null!;
        private SharedElementTransitionLayer sharedElementTransitionLayer = null!;
        private readonly Task<IReadOnlyList<LiveChatReplayMessage>>? preloadedLiveChatReplay;
        private readonly IReadOnlyList<SponsorBlockSegment>? preloadedSponsorBlockSegments;
        private CancellationTokenSource? liveChatLoadCancellation;
        private string? liveChatVideoId;
        private IReadOnlyList<LiveChatReplayMessage>? liveChatMessages;
        private NiconicoCommentOverlay niconicoCommentOverlay = null!;
        private Bindable<bool> niconicoCommentsEnabled = null!;
        private CustomCaptionFonts customCaptionFonts = null!;
        private Bindable<CaptionFonts> captionFont = null!;
        private Bindable<bool> niconicoCommentsUseCaptionFont = null!;
        private Bindable<Colour4> niconicoCommentsTextColour = null!;
        private Bindable<Colour4> niconicoCommentsOutlineColour = null!;
        private Bindable<int> niconicoCommentsFontSize = null!;
        private Bindable<bool> niconicoCommentsFade = null!;
        private Bindable<bool> customCaptionFontEnabled = null!;
        private Bindable<string> customCaptionFontName = null!;

        /// <summary>
        /// Whether the live chat replay overlay is open. Toggling this value shows or hides the overlay.
        /// </summary>
        public Bindable<bool> LiveChatOverlayVisible { get; } = new BindableBool();

        /// <summary>
        /// Toggles the live chat replay overlay of this player.
        /// </summary>
        public void ToggleLiveChatOverlay() => LiveChatOverlayVisible.Value = !LiveChatOverlayVisible.Value;

        [Resolved]
        private YouTubeAPI api { get; set; }

#nullable enable
        [Resolved]
        private MediaSession? mediaSession { get; set; }
#nullable disable

        public YouTubeVideoPlayer(string fileName_Video, string fileName_Audio, ClosedCaptionTrack closedCaptionTrack, string srv3Contents, Google.Apis.YouTube.v3.Data.Video videoData, double resumeFromTime, double initialVolume = 1, bool startPaused = false, bool enableMediaSession = true, Task<IReadOnlyList<LiveChatReplayMessage>>? preloadedLiveChatReplay = null, IReadOnlyList<SponsorBlockSegment>? preloadedSponsorBlockSegments = null)
        {
            this.fileName_Video = fileName_Video;
            this.fileName_Audio = fileName_Audio;
            this.srv3Contents = srv3Contents;
            this.closedCaptionTrack = closedCaptionTrack;
            this.videoData = videoData;
            this.resumeFromTime = resumeFromTime;
            this.initialVolume = initialVolume;
            this.startPaused = startPaused;
            this.preloadedLiveChatReplay = preloadedLiveChatReplay;
            this.preloadedSponsorBlockSegments = preloadedSponsorBlockSegments;
            mediaSessionEnabled = enableMediaSession;
        }

        public void UpdateCaptionTrack(ClosedCaptionTrack closedCaptionTrack, string srv3Contents)
        {
            this.srv3Contents = srv3Contents;
            this.closedCaptionTrack = closedCaptionTrack;

            if (!string.IsNullOrEmpty(srv3Contents))
            {
                if (useNewSubtitlesFeature.Value)
                    closedCaption.UpdateSrv3CaptionTrack(srv3Contents);
                else
                    closedCaption.UpdateCaptionTrack(closedCaptionTrack);
            }
            else
                closedCaption.UpdateCaptionTrack(closedCaptionTrack);
        }

        public BindableNumber<double> VideoProgress { get; } = new BindableNumber<double>()
        {
            MinValue = 0,
            MaxValue = 1,
        };

        private KeyBindingAnimations keyBindingAnimations = null!;
        private ClosedCaptionContainer closedCaption = null!;
        private Bindable<AspectRatioMethod> aspectRatioMethod = null!;
        private Bindable<float> videoBloomLevel, chromaticAberrationStrength, videoGrayscaleLevel, videoHueShift, videoInterpolationStrength, videoMotionBlurStrength = null!;
        private Bindable<float> videoRetroTvIntensity, videoRetroTvCurvature, videoRetroTvNoise = null!;

        private Bindable<bool> videoCrtEffectEnabled = null!, videoRetroTvEffectEnabled = null!, videoFiftiesTvEffectEnabled = null!, smoothPlaybackSpeed = null!;

        private VideoNewShaderContainer bloom, chromatic, grayscale, hueShift, interpolation, motionBlur, crt = null!;
        private RetroTvContainer retroTv = null!;
        private FiftiesTvContainer fiftiesTv = null!;

        private Bindable<bool> useNewSubtitlesFeature = null!;

        private Bindable<bool> sponsorBlockEnabled = null!, sponsorBlockAutoSkip = null!, sponsorBlockNotifyOnSkip = null!, sponsorBlockUnMuteMutedSegments = null!;
        private Bindable<string> sponsorBlockCategories = null!;
        private SponsorBlockCategory[] sponsorBlockSelectedCategories = Array.Empty<SponsorBlockCategory>();
        private CancellationTokenSource? sponsorBlockLoadCancellation;
        private List<SponsorBlockSegment> sponsorBlockSegments = new List<SponsorBlockSegment>();
        private IReadOnlyList<SponsorBlockSegment> sponsorBlockSegmentsView = Array.Empty<SponsorBlockSegment>();
        private SponsorBlockSegment? sponsorBlockForcedSegment;
        private SponsorBlockSegment? undoSkippedSegment;
        private double? sponsorBlockMutedVolume;

        /// <summary>
        /// The segments this player is currently using, in playback order. A new list is created whenever the segments change.
        /// </summary>
        public IReadOnlyList<SponsorBlockSegment> SponsorBlockSegments => sponsorBlockSegmentsView;

        /// <summary>
        /// The time to seek to when the viewer undoes the last automatic skip, or <c>null</c> when there is nothing to undo.
        /// </summary>
        public double? UndoSkippedSegmentStart => undoSkippedSegment?.Start;

        /// <summary>
        /// The segment that was skipped last and can still be undone, or <c>null</c> when there is nothing to undo.
        /// </summary>
        public SponsorBlockSegment? GetUndoSkippedSegment() => undoSkippedSegment;

        /// <summary>
        /// Shown for a moment when a segment is skipped, so that the skip (and undoing it) is not unexpected.
        /// </summary>
        private SponsorBlockSkipToast sponsorBlockToast = null!;

        private Bindable<Localisation.Language> uiLanguage = null!;

        private bool lastPlayingState = false;
        private bool isSeeking = false;

        public void UpdateSeekingState(bool seeking)
        {
            if (isSeeking == seeking)
                return;

            isSeeking = seeking;

            if (seeking)
            {
                lastPlayingState = IsPlaying();
                if (lastPlayingState)
                {
                    Pause();
                }
                blurContainer.BlurTo(new osuTK.Vector2(10), 250, Easing.OutQuint);
                blurContainer.FadeColour(Color4.Gray, 250, Easing.OutQuint);
            }
            else
            {
                if (lastPlayingState)
                {
                    Play();
                }
                blurContainer.BlurTo(new osuTK.Vector2(0), 250, Easing.OutQuint);
                blurContainer.FadeColour(Color4.White, 250, Easing.OutQuint);
            }
        }

        private Bindable<bool> isLiveChatInvisible = null!;

        private bool isControlVisible;

        public void UpdateControlsVisibleState(bool state)
        {
            if (state)
            {
                if (isControlVisible == false)
                {
                    if (appConfig.Get<PlayerControllerFadeStyle>(AXPlayerSetting.PlayerControllerFadeStyle) == PlayerControllerFadeStyle.Modern)
                    {
                        isControlVisible = true;
                        progressiveBlurContainer.TransformTo("BlurOpacity", 1f, 250, Easing.OutQuint);
                    }
                    else
                    {
                        isControlVisible = true;
                        progressiveBlurContainer.TransformTo("BlurOpacity", 1f, 125);
                    }
                }
            }
            else
            {
                if (isControlVisible == true)
                {
                    if (appConfig.Get<PlayerControllerFadeStyle>(AXPlayerSetting.PlayerControllerFadeStyle) == PlayerControllerFadeStyle.Modern)
                    {
                        isControlVisible = false;
                        progressiveBlurContainer.TransformTo("BlurOpacity", 0f, 150, Easing.InCubic);
                    }
                    else
                    {
                        isControlVisible = false;
                        progressiveBlurContainer.TransformTo("BlurOpacity", 0f, 150);
                    }
                }
            }
        }

        private Bindable<bool> controlsVisibleState;

        [BackgroundDependencyLoader]
        private void load(ITrackStore tracks, AXPlayerConfigManager config, ScreenshotManager screenshotManager, OverlayColourProvider overlayColourProvider, SessionStatics sessionStatics,
                          CustomCaptionFonts customCaptionFonts)
        {
            appConfig = config;
            controlsVisibleState = sessionStatics.GetBindable<bool>(Static.IsControlVisible);
            uiVisible = screenshotManager.CursorVisibility.GetBoundCopy();
            aspectRatioMethod = config.GetBindable<AspectRatioMethod>(AXPlayerSetting.AspectRatioMethod);
            smoothPlaybackSpeed = config.GetBindable<bool>(AXPlayerSetting.SmoothPlaybackSpeed);
            videoBloomLevel = config.GetBindable<float>(AXPlayerSetting.VideoBloomLevel);
            videoGrayscaleLevel = config.GetBindable<float>(AXPlayerSetting.VideoGrayscaleLevel);
            videoHueShift = config.GetBindable<float>(AXPlayerSetting.VideoHueShift);
            videoCrtEffectEnabled = config.GetBindable<bool>(AXPlayerSetting.VideoCRTEffectEnabled);
            chromaticAberrationStrength = config.GetBindable<float>(AXPlayerSetting.ChromaticAberrationStrength);
            videoInterpolationStrength = config.GetBindable<float>(AXPlayerSetting.VideoInterpolationStrength);
            videoMotionBlurStrength = config.GetBindable<float>(AXPlayerSetting.VideoMotionBlurStrength);
            videoRetroTvEffectEnabled = config.GetBindable<bool>(AXPlayerSetting.VideoRetroTvEffectEnabled);
            videoFiftiesTvEffectEnabled = config.GetBindable<bool>(AXPlayerSetting.VideoFiftiesTvEffectEnabled);
            videoRetroTvIntensity = config.GetBindable<float>(AXPlayerSetting.VideoRetroTvIntensity);
            videoRetroTvCurvature = config.GetBindable<float>(AXPlayerSetting.VideoRetroTvCurvature);
            videoRetroTvNoise = config.GetBindable<float>(AXPlayerSetting.VideoRetroTvNoise);
            useNewSubtitlesFeature = config.GetBindable<bool>(AXPlayerSetting.UseNewSubtitlesFeature);
            sponsorBlockEnabled = config.GetBindable<bool>(AXPlayerSetting.SponsorBlockEnabled);
            sponsorBlockCategories = config.GetBindable<string>(AXPlayerSetting.SponsorBlockCategories);
            sponsorBlockAutoSkip = config.GetBindable<bool>(AXPlayerSetting.SponsorBlockAutoSkip);
            sponsorBlockNotifyOnSkip = config.GetBindable<bool>(AXPlayerSetting.SponsorBlockNotifyOnSkip);
            sponsorBlockUnMuteMutedSegments = config.GetBindable<bool>(AXPlayerSetting.SponsorBlockUnMuteMutedSegments);
            sponsorBlockSelectedCategories = SponsorBlockCategoryExtensions.ParseCategories(sponsorBlockCategories.Value);
            track = tracks.GetFromStream(File.OpenRead(fileName_Audio), fileName_Audio);
            PlaybackSpeed = new Bindable<double>(1);
            uiLanguage = app.CurrentLanguage.GetBoundCopy();

            isLiveChatInvisible = sessionStatics.GetBindable<bool>(Static.IsLiveChatInvisible);
            this.customCaptionFonts = customCaptionFonts;
            // ConfigManager.GetBindable already returns a bound copy. Another GetBoundCopy() would
            // leave the intermediate copy weakly referenced, so the GC can break the binding.
            niconicoCommentsEnabled = config.GetBindable<bool>(AXPlayerSetting.NiconicoComments);
            niconicoCommentsUseCaptionFont = config.GetBindable<bool>(AXPlayerSetting.NiconicoCommentsUseCaptionFont);
            niconicoCommentsTextColour = config.GetBindable<Colour4>(AXPlayerSetting.NiconicoCommentsTextColour);
            niconicoCommentsOutlineColour = config.GetBindable<Colour4>(AXPlayerSetting.NiconicoCommentsOutlineColour);
            niconicoCommentsFontSize = config.GetBindable<int>(AXPlayerSetting.NiconicoCommentsFontSize);
            niconicoCommentsFade = config.GetBindable<bool>(AXPlayerSetting.NiconicoCommentsFade);
            captionFont = config.GetBindable<CaptionFonts>(AXPlayerSetting.CaptionFont);
            customCaptionFontEnabled = customCaptionFonts.Enabled.GetBoundCopy();
            customCaptionFontName = customCaptionFonts.SelectedFont.GetBoundCopy();

            rateAdjustClock = new StopwatchClock(false);
            framedClock = new DecouplingFramedClock(rateAdjustClock);
            drawableTrack = new DrawableTrack(track)
            {
                Clock = framedClock,
            };
            drawableTrack.Volume.Value = initialVolume;

            mediaSessionControls = new MediaSessionControls()
            {
                NextButtonPressed = () => Schedule(() => FastForward10Sec()),
                PrevButtonPressed = () => Schedule(() => FastRewind10Sec()),
                PlayButtonPressed = () => Schedule(() => Play()),
                PauseButtonPressed = () => Schedule(() => Pause()),
                OnSeek = pos =>
                {
                    Schedule(() => SeekTo(pos));
                },
            };

            if (mediaSessionEnabled)
            {
                mediaSession?.CreateMediaSession(api, fileName_Audio);
                mediaSession?.RegisterControlEvents(mediaSessionControls);
            }

            AddRange(new Drawable[] {
                drawableTrack,
                new ScalingContainerNew(ScalingMode.Video)
                {
                    Children = new Drawable[] {
                        new DimmableContainer
                        {
                            RelativeSizeAxes = Axes.Both,
                            Child = fiftiesTv = new FiftiesTvContainer
                            {
                                RelativeSizeAxes = Axes.Both,
                                Child = retroTv = new RetroTvContainer
                                {
                                    RelativeSizeAxes = Axes.Both,
                                    Child = crt = new CrtContainer
                                    {
                                        RelativeSizeAxes = Axes.Both,
                                        Child = grayscale = new GrayscaleContainer
                                        {
                                            RelativeSizeAxes = Axes.Both,
                                            Child = chromatic = new ChromaticContainer
                                            {
                                                RelativeSizeAxes = Axes.Both,
                                                Child = bloom = new BloomContainer
                                                {
                                                    RelativeSizeAxes = Axes.Both,
                                                    Child = hueShift = new HueShiftContainer
                                                    {
                                                        RelativeSizeAxes = Axes.Both,
                                                        Children = new Drawable[]
                                                        {
                                                            interpolation = new InterpolationContainer
                                                            {
                                                                RelativeSizeAxes = Axes.Both,
                                                                Child = motionBlur = new MotionBlurContainer
                                                                {
                                                                    RelativeSizeAxes = Axes.Both,
                                                                    Child = blurContainer = new BufferedContainer
                                                                    {
                                                                        RelativeSizeAxes = Axes.Both,
                                                                        Child = progressiveBlurContainer = new ProgressiveBlurContainer
                                                                        {
                                                                            RelativeSizeAxes = Axes.Both,
                                                                            TopBlurHeight = 76,
                                                                            BottomBlurHeight = 76,
                                                                            BlurOpacity = 0f,
                                                                            Children = new Drawable[]
                                                                            {
                                                                                new Box
                                                                                {
                                                                                    RelativeSizeAxes = Axes.Both,
                                                                                    Colour = Color4.Black,
                                                                                },
                                                                                video = new Video(fileName_Video, false)
                                                                                {
                                                                                    RelativeSizeAxes = Axes.Both,
                                                                                    FillMode = FillMode.Fit,
                                                                                    Anchor = Anchor.Centre,
                                                                                    Origin = Anchor.Centre,
                                                                                    Clock = framedClock,
                                                                                }
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                        }
                                                    }
                                                }
                                            },
                                        }
                                    }
                                }
                            },
                        }
                    }
                },
                new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Padding = new MarginPadding { Bottom = 80 },
                    Child = niconicoCommentOverlay = new NiconicoCommentOverlay
                    {
                        Alpha = 0,
                    },
                },
                closedCaption = new ClosedCaptionContainer(this, closedCaptionTrack, srv3Contents, useNewSubtitlesFeature),
                keyBindingAnimations = new KeyBindingAnimations(this)
                {
                    RelativeSizeAxes = Axes.Both,
                },
                liveChatOverlayContainer = new Container
                {
                    Anchor = Anchor.BottomRight,
                    Origin = Anchor.BottomRight,
                    Size = new Vector2(320, 300),
                    Alpha = 0,
                    Margin = new MarginPadding
                    {
                        Right = 16,
                        Bottom = 96,
                    },
                    Child = liveChatOverlay = new LiveChatReplayOverlay(true)
                    {
                        CloseAction = () => LiveChatOverlayVisible.Value = false,
                    },
                },
                liveChatToggleButton = new IconButton
                {
                    Anchor = Anchor.BottomRight,
                    Origin = Anchor.BottomRight,
                    Size = new Vector2(40),
                    Margin = new MarginPadding
                    {
                        Right = 16,
                        Bottom = 96,
                    },
                    Icon = MaterialSymbols.Filled.CommentAlt,
                    IconScale = new Vector2(0.85f),
                    BackgroundColour = overlayColourProvider.Background5.Opacity(0.85f),
                    TooltipText = AXPlayerStrings.LiveChatReplay("0"),
                    Action = ToggleLiveChatOverlay,
                },
                sponsorBlockToast = new SponsorBlockSkipToast(undoSponsorBlockSkip, () => SkipCurrentSponsorBlockSegment())
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    Margin = new MarginPadding
                    {
                        Left = 16,
                        Top = 16,
                    },
                    AlwaysPresent = true,
                },
                sharedElementTransitionLayer = new SharedElementTransitionLayer(),
            });

            updateNiconicoCommentFont();
            captionFont.BindValueChanged(_ => updateNiconicoCommentFont());
            niconicoCommentsUseCaptionFont.BindValueChanged(_ => updateNiconicoCommentFont());
            customCaptionFontEnabled.BindValueChanged(_ => updateNiconicoCommentFont());
            customCaptionFontName.BindValueChanged(_ => updateNiconicoCommentFont());
            customCaptionFonts.AvailableFontsChanged += updateNiconicoCommentFont;

            niconicoCommentsTextColour.BindValueChanged(colour => niconicoCommentOverlay.TextColour = colour.NewValue, true);
            niconicoCommentsOutlineColour.BindValueChanged(colour => niconicoCommentOverlay.OutlineColour = colour.NewValue, true);
            niconicoCommentsFontSize.BindValueChanged(size => niconicoCommentOverlay.FontSize = size.NewValue, true);
            niconicoCommentsFade.BindValueChanged(fade => niconicoCommentOverlay.FadeComments = fade.NewValue, true);

            niconicoCommentsEnabled.BindValueChanged(enabled =>
            {
                if (enabled.NewValue)
                {
                    niconicoCommentOverlay.FadeIn(250, Easing.OutQuint);

                    if (videoData.LiveStreamingDetails != null)
                        loadLiveChatReplay();
                }
                else
                {
                    niconicoCommentOverlay.FadeOut(150, Easing.OutQuint);
                    niconicoCommentOverlay.Clear();
                }
            }, true);

            UpdatePreservePitch(config.Get<bool>(AXPlayerSetting.AdjustPitchOnSpeedChange));

            sponsorBlockEnabled.BindValueChanged(updateSponsorBlockSettings, true);
            sponsorBlockCategories.BindValueChanged(_ =>
            {
                SponsorBlockCategory[] categories = SponsorBlockCategoryExtensions.ParseCategories(sponsorBlockCategories.Value);

                if (categories.SequenceEqual(sponsorBlockSelectedCategories))
                    return;

                sponsorBlockSelectedCategories = categories;
                startSponsorBlockLoad();
            });
            sponsorBlockUnMuteMutedSegments.BindValueChanged(_ => updateSponsorBlockMute());

            SeekTo(resumeFromTime * milliseconds_per_second);
            if (!startPaused)
                Play();

            controlsVisibleState.BindValueChanged(v =>
            {
                UpdateControlsVisibleState(v.NewValue);
            }, true);

            uiVisible.BindValueChanged(visible =>
            {
                Schedule(() =>
                {
                    if (visible.NewValue)
                    {
                        if (isControlVisible)
                            progressiveBlurContainer.BlurOpacity = 1f;

                        keyBindingAnimations.Show();
                        closedCaption.Show();

                        if (!LiveChatOverlayVisible.Value && videoData.LiveStreamingDetails != null)
                            liveChatToggleButton.Show();
                    }
                    else
                    {
                        if (isControlVisible)
                            progressiveBlurContainer.BlurOpacity = 0f;

                        keyBindingAnimations.Hide();
                        closedCaption.Hide();

                        if (!LiveChatOverlayVisible.Value && videoData.LiveStreamingDetails != null)
                            liveChatToggleButton.Hide();
                    }

                    updateLiveChatToggleVisibility();
                });
            }, true);

            if (videoData.LiveStreamingDetails != null)
                liveChatToggleButton.Show();
            else
                liveChatToggleButton.Hide();

            LiveChatOverlayVisible.BindValueChanged(visible =>
            {
                const float live_chat_corner_radius = 10;

                liveChatToggleButton.IconColour = visible.NewValue ? overlayColourProvider.Highlight1 : overlayColourProvider.Content2;

                if (visible.NewValue)
                {
                    // Start from the toggle button's bounds and let the panel fade in while the proxy dissolves into it.
                    liveChatOverlayContainer.FinishTransforms();
                    liveChatOverlayContainer.Scale = Vector2.One;
                    liveChatOverlayContainer.Alpha = 0;

                    bool started = playLiveChatTransition(
                        liveChatToggleButton,
                        liveChatOverlayContainer,
                        sourceCornerRadius: liveChatToggleButton.DrawHeight / 2,
                        destinationCornerRadius: live_chat_corner_radius);

                    if (started)
                    {
                        liveChatOverlayContainer.Delay(SharedElementTransitionLayer.DEFAULT_DURATION)
                                                 .FadeIn(SharedElementTransitionLayer.DEFAULT_FADE_OUT_DURATION, Easing.OutQuad);
                    }
                    else
                    {
                        liveChatOverlayContainer.ScaleTo(1, 500, Easing.OutElasticHalf);
                        liveChatOverlayContainer.FadeIn(250, Easing.OutQuint);
                    }

                    loadLiveChatReplay();
                }
                else
                {
                    // Collapse back into the button. The panel stays hidden once the proxy has finished.
                    liveChatOverlayContainer.FinishTransforms();
                    liveChatOverlayContainer.Scale = Vector2.One;

                    bool started = playLiveChatTransition(
                        liveChatOverlayContainer,
                        liveChatToggleButton,
                        sourceCornerRadius: live_chat_corner_radius,
                        destinationCornerRadius: liveChatToggleButton.DrawHeight / 2);

                    if (!started)
                    {
                        liveChatOverlayContainer.ScaleTo(0.7f, 500, Easing.OutQuint);
                        liveChatOverlayContainer.FadeOut(250, Easing.OutQuint);
                    }
                }

                updateLiveChatToggleVisibility();
            }, true);

            isLiveChatInvisible.BindValueChanged(invisible =>
            {
                if (invisible.NewValue)
                {
                    if (LiveChatOverlayVisible.Value)
                        liveChatOverlayContainer.Hide();

                    if (!LiveChatOverlayVisible.Value && videoData.LiveStreamingDetails != null)
                        liveChatToggleButton.Hide();
                }
                else
                {
                    if (LiveChatOverlayVisible.Value)
                        liveChatOverlayContainer.Show();

                    if (!LiveChatOverlayVisible.Value && videoData.LiveStreamingDetails != null)
                        liveChatToggleButton.Show();
                }
            });

            aspectRatioMethod.BindValueChanged(value =>
            {
                video.FillMode = value.NewValue == AspectRatioMethod.Letterbox ? FillMode.Fit : FillMode.Stretch;
            }, true);

            videoBloomLevel.BindValueChanged(value =>
            {
                bloom.Strength = value.NewValue;
            }, true);

            videoGrayscaleLevel.BindValueChanged(value =>
            {
                grayscale.Strength = value.NewValue;
            }, true);

            chromaticAberrationStrength.BindValueChanged(value =>
            {
                chromatic.Strength = value.NewValue;
            }, true);

            videoHueShift.BindValueChanged(value =>
            {
                hueShift.Strength = value.NewValue / 360;
            }, true);

            videoInterpolationStrength.BindValueChanged(value =>
            {
                interpolation.Strength = value.NewValue;
            }, true);

            videoMotionBlurStrength.BindValueChanged(value =>
            {
                motionBlur.Strength = value.NewValue;
            }, true);

            videoCrtEffectEnabled.BindValueChanged(value =>
            {
                crt.Strength = value.NewValue ? 1 : 0;
            }, true);

            videoRetroTvEffectEnabled.BindValueChanged(_ => updateRetroTvStrength(), true);
            videoFiftiesTvEffectEnabled.BindValueChanged(value =>
            {
                fiftiesTv.Strength = value.NewValue ? 1f : 0f;
            }, true);

            videoRetroTvIntensity.BindValueChanged(_ => updateRetroTvStrength());

            videoRetroTvCurvature.BindValueChanged(value =>
            {
                retroTv.Curvature = value.NewValue;
            }, true);

            videoRetroTvNoise.BindValueChanged(value =>
            {
                retroTv.Noise = value.NewValue;
            }, true);

            //drawableTrack.Completed += trackCompleted;
        }

        private void updateRetroTvStrength()
        {
            retroTv.Strength = videoRetroTvEffectEnabled.Value ? videoRetroTvIntensity.Value : 0f;
        }

        private IBindable<bool> uiVisible = null!;

        /*
        private void trackCompleted()
        {
            trackFinished = true;
            //SeekTo(0);
            //Pause();
            OnVideoCompleted?.Invoke();
        }
        */

        public void UpdatePreservePitch(bool value)
        {
            drawableTrack?.RemoveAllAdjustments(AdjustableProperty.Tempo);
            drawableTrack?.RemoveAllAdjustments(AdjustableProperty.Frequency);

            if (value)
                drawableTrack?.AddAdjustment(AdjustableProperty.Frequency, PlaybackSpeed);
            else
                drawableTrack?.AddAdjustment(AdjustableProperty.Tempo, PlaybackSpeed);
        }

        /// <summary>
        /// Plays a shared element transition between the live chat toggle button and the overlay, mirroring
        /// the live chat replay content in the moving proxy so the panel keeps its content during the transition.
        /// </summary>
        private bool playLiveChatTransition(Drawable source, Drawable destination, float sourceCornerRadius, float destinationCornerRadius)
        {
            IReadOnlyList<LiveChatReplayMessage>? mirroredMessages = null;
            bool mirroredLoading = false;
            bool mirroredUnavailable = false;
            bool mirrorShown = false;

            return sharedElementTransitionLayer.PlayWithLiveContent(
                source,
                destination,
                _ => new LiveChatReplayOverlay(true),
                (_, content) =>
                {
                    var liveMirror = (LiveChatReplayOverlay)content;
                    liveMirror.PlaybackPosition.Value = liveChatOverlay.PlaybackPosition.Value;

                    if (!liveMirror.IsLoaded)
                        return;

                    if (!mirrorShown)
                    {
                        liveMirror.Show();
                        mirrorShown = true;
                    }

                    IReadOnlyList<LiveChatReplayMessage>? messages = liveChatMessages;

                    if (messages == null)
                    {
                        if (mirroredLoading)
                            return;

                        mirroredLoading = true;
                        mirroredUnavailable = false;
                        mirroredMessages = null;
                        liveMirror.SetLoading().FireAndForget();
                    }
                    else if (messages.Count == 0)
                    {
                        if (mirroredUnavailable)
                            return;

                        mirroredLoading = false;
                        mirroredUnavailable = true;
                        mirroredMessages = messages;
                        liveMirror.ShowUnavailable().FireAndForget();
                    }
                    else if (!ReferenceEquals(mirroredMessages, messages))
                    {
                        mirroredLoading = false;
                        mirroredUnavailable = false;
                        mirroredMessages = messages;
                        liveMirror.SetMessages(messages).FireAndForget();
                    }
                },
                sourceCornerRadius: sourceCornerRadius,
                destinationCornerRadius: destinationCornerRadius,
                // The source's visibility is managed by the caller while the transition plays.
                restoreSource: false);
        }

        /// <summary>
        /// The toggle button is only shown while the player controls are visible and the overlay is closed.
        /// </summary>
        private void updateLiveChatToggleVisibility()
        {
            bool visible = uiVisible.Value && !LiveChatOverlayVisible.Value;

            if (videoData.LiveStreamingDetails != null)
            {
                liveChatToggleButton.FadeTo(visible ? 1 : 0, 250, Easing.OutQuint);
                liveChatToggleButton.Enabled.Value = visible;
            }
        }

        /// <summary>
        /// Applies the font the user selected for closed captions to the Niconico comments when
        /// that option is enabled. Without it the comments keep their bold default font.
        /// </summary>
        private void updateNiconicoCommentFont()
        {
            if (niconicoCommentOverlay == null)
                return;

            niconicoCommentOverlay.Font = niconicoCommentsUseCaptionFont.Value
                ? CaptionFontResolver.Resolve(captionFont.Value, customCaptionFonts.GetSelectedFamily())
                : PrismPlayerApp.DefaultFont.With(weight: "Bold");
        }

        /// <summary>
        /// Loads the live chat replay of the current video once, the first time the overlay is opened.
        /// </summary>
        private void loadLiveChatReplay()
        {
            string? videoId = videoData?.Id;

            if (string.IsNullOrEmpty(videoId))
            {
                liveChatOverlay.ShowUnavailable().FireAndForget();
                niconicoCommentOverlay.Clear();
                return;
            }

            if (liveChatVideoId == videoId)
            {
                if (niconicoCommentsEnabled.Value && liveChatMessages != null)
                    niconicoCommentOverlay.SetMessages(liveChatMessages);

                return;
            }

            liveChatVideoId = videoId;
            liveChatMessages = null;
            niconicoCommentOverlay.Clear();

            liveChatLoadCancellation?.Cancel();
            liveChatLoadCancellation?.Dispose();
            liveChatLoadCancellation = new CancellationTokenSource();

            CancellationToken cancellationToken = liveChatLoadCancellation.Token;

            liveChatOverlay.SetLoading().FireAndForget();

            // The player usually receives a fetch that was already started by SetVideoSource.
            // Fall back to fetching here if the player was created without a preload.
            Task<IReadOnlyList<LiveChatReplayMessage>> loadTask = preloadedLiveChatReplay ?? api.GetLiveChatReplayAsync(videoId, cancellationToken);

            completeLiveChatReplayLoadAsync(loadTask, videoId, cancellationToken).FireAndForget();
        }

        private async Task completeLiveChatReplayLoadAsync(Task<IReadOnlyList<LiveChatReplayMessage>> loadTask, string videoId, CancellationToken cancellationToken)
        {
            try
            {
                IReadOnlyList<LiveChatReplayMessage> messages = await loadTask.WaitAsync(cancellationToken).ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();

                Schedule(() =>
                {
                    if (cancellationToken.IsCancellationRequested || liveChatVideoId != videoId)
                        return;

                    liveChatMessages = messages;

                    if (messages.Count == 0)
                    {
                        liveChatOverlay.ShowUnavailable().FireAndForget();
                        niconicoCommentOverlay.Clear();
                        return;
                    }

                    liveChatOverlay.SetMessages(messages).FireAndForget();

                    if (niconicoCommentsEnabled.Value)
                        niconicoCommentOverlay.SetMessages(messages);

                    liveChatToggleButton.TooltipText = AXPlayerStrings.LiveChatReplay(messages.Count.ToString(CultureInfo.InvariantCulture));
                });
            }
            catch (OperationCanceledException)
            {
                // The player was disposed, or its live chat load was superseded.
            }
            catch (Exception exception)
            {
                Logger.Error(exception, exception.GetDescription());

                Schedule(() =>
                {
                    if (!cancellationToken.IsCancellationRequested)
                    {
                        liveChatMessages = null;
                        liveChatOverlay.ShowUnavailable().FireAndForget();
                        niconicoCommentOverlay.Clear();
                    }
                });
            }
        }

        protected override void Dispose(bool isDisposing)
        {
            playbackAvailable = false;

            uiLanguage.UnbindAll();
            uiVisible.UnbindAll();
            PlaybackSpeed?.UnbindAll();
            LiveChatOverlayVisible.UnbindAll();
            niconicoCommentsEnabled.UnbindAll();
            niconicoCommentsUseCaptionFont.UnbindAll();
            niconicoCommentsTextColour.UnbindAll();
            niconicoCommentsOutlineColour.UnbindAll();
            niconicoCommentsFontSize.UnbindAll();
            niconicoCommentsFade.UnbindAll();
            captionFont.UnbindAll();
            customCaptionFontEnabled.UnbindAll();
            customCaptionFontName.UnbindAll();
            customCaptionFonts.AvailableFontsChanged -= updateNiconicoCommentFont;
            sponsorBlockEnabled.UnbindAll();
            sponsorBlockCategories.UnbindAll();
            sponsorBlockAutoSkip.UnbindAll();
            sponsorBlockNotifyOnSkip.UnbindAll();
            sponsorBlockUnMuteMutedSegments.UnbindAll();
            sponsorBlockLoadCancellation?.Cancel();
            sponsorBlockLoadCancellation?.Dispose();
            sponsorBlockLoadCancellation = null;
            chapterLoadCancellation?.Cancel();
            chapterLoadCancellation?.Dispose();
            chapterLoadCancellation = null;
            liveChatLoadCancellation?.Cancel();
            liveChatLoadCancellation?.Dispose();
            liveChatLoadCancellation = null;
            DeactivateMediaSession();

            video.Dispose();
            drawableTrack.Dispose();

            /*
            if (drawableTrack != null)
                drawableTrack.Completed -= trackCompleted;
            */

            base.Dispose(isDisposing);
        }

        public bool IsPlaying()
        {
            if (drawableTrack == null)
                return false;

            if (drawableTrack.HasCompleted)
                return false;

            return drawableTrack.IsRunning;
        }

        /// <summary>
        /// Whether the track reached its end, as opposed to being paused, seeking or otherwise stopped.
        /// </summary>
        public bool HasReachedEnd => trackFinished || (drawableTrack != null && drawableTrack.HasCompleted);

        [Resolved]
        private PrismPlayerApp app { get; set; }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            uiLanguage.BindValueChanged(lang =>
            {
                Schedule(() =>
                {
                    if (mediaSessionEnabled)
                        mediaSession?.UpdateMediaSession(videoData);
                });
            }, true);

            PlaybackSpeed.BindValueChanged(v =>
            {
                rateAdjustClock.Rate = v.NewValue;
                if (mediaSessionEnabled)
                    mediaSession?.UpdatePlaybackSpeed(v.NewValue);
            }, true);

            if (mediaSessionEnabled)
                mediaSession?.UpdateTimestamp(videoData, 0);
        }

        protected override void Update()
        {
            base.Update();

            if (drawableTrack != null)
            {
                double length = drawableTrack.Length / milliseconds_per_second;

                if (VideoProgress.MaxValue != length)
                    VideoProgress.MaxValue = length;

                if (!trackFinished && drawableTrack.CurrentTime >= drawableTrack.Length - 100) //this will fix app hang bugs
                {
                    trackFinished = true;
                    Pause();
                    SeekTo(1);
                    OnVideoCompleted.Invoke();
                }

                VideoProgress.Value = drawableTrack.CurrentTime / milliseconds_per_second;
                liveChatOverlay.PlaybackPosition.Value = VideoProgress.Value;
                niconicoCommentOverlay.PlaybackPosition.Value = VideoProgress.Value;

                updateSponsorBlock();

                if (Math.Abs(drawableTrack.CurrentTime - video.Time.Current) > video_sync_tolerance)
                    video.Seek(drawableTrack.CurrentTime);

                OnUpdateAction?.Invoke();
            }
        }

        /// <summary>
        /// Seeks to the given position, in milliseconds. A manual seek is the viewer's decision, so any SponsorBlock segment
        /// they land in is neither skipped nor muted.
        /// </summary>
        public void SeekTo(double pos)
        {
            if (drawableTrack == null)
                return;

            double targetPosition = Math.Clamp(pos, 0, drawableTrack.Length);

            drawableTrack.Seek(targetPosition);
            video.Seek(targetPosition);
            if (mediaSessionEnabled)
                mediaSession?.UpdateTimestamp(videoData, targetPosition);

            onManualSeek(targetPosition);
            Schedule(() => OnSeekAction?.Invoke());
        }

        public void FastForward10Sec()
        {
            if (drawableTrack == null)
                return;

            double targetPosition = Math.Min(drawableTrack.CurrentTime + seek_interval, drawableTrack.Length);
            SeekTo(targetPosition);

            if (targetPosition >= drawableTrack.Length)
            {
                trackFinished = true;
                Pause();
            }

            keyBindingAnimations.PlaySeekAnimation(KeyBindingAnimations.SeekAction.FastForward10sec, MaterialSymbols.Filled.Box);
        }

        public void FastRewind10Sec()
        {
            if (drawableTrack == null)
                return;

            SeekTo(drawableTrack.CurrentTime - seek_interval);
            keyBindingAnimations.PlaySeekAnimation(KeyBindingAnimations.SeekAction.FastRewind10sec, MaterialSymbols.Filled.Box);
        }

        public void Pause(bool isKeyboardOrMouseAction = false)
        {
            if (drawableTrack == null)
                return;

            drawableTrack.Stop();
            framedClock.Stop();

            if (mediaSessionEnabled)
            {
                mediaSession?.UpdatePlayingState(false);
                mediaSession?.UpdateTimestamp(videoData, drawableTrack.CurrentTime);
            }

            if (isKeyboardOrMouseAction)
                keyBindingAnimations.PlaySeekAnimation(KeyBindingAnimations.SeekAction.PlayPause, MaterialSymbols.Filled.Pause);
        }

        public void Play(bool isKeyboardOrMouseAction = false)
        {
            if (drawableTrack == null)
                return;

            if (trackFinished)
            {
                if (drawableTrack.CurrentTime >= drawableTrack.Length)
                    SeekTo(0);

                trackFinished = false;
            }

            if (mediaSessionEnabled)
            {
                mediaSession?.UpdatePlayingState(true);
                mediaSession?.UpdateTimestamp(videoData, drawableTrack.CurrentTime);
            }

            drawableTrack.Start();
            framedClock.Start();

            if (isKeyboardOrMouseAction)
                keyBindingAnimations.PlaySeekAnimation(KeyBindingAnimations.SeekAction.PlayPause, MaterialSymbols.Filled.Play);
        }

        [Resolved]
        private SessionStatics sessionStatics { get; set; } = null!;

        public void SetPlaybackSpeed(double speed)
        {
            if (smoothPlaybackSpeed.Value)
                this.TransformBindableTo(PlaybackSpeed, speed, 1000, Easing.OutSine);
            else
                PlaybackSpeed.Value = speed;
        }

        public bool IsReady => drawableTrack != null && video != null;

        public void SetTransitionVolume(double volume)
        {
            if (drawableTrack != null)
            {
                drawableTrack.Volume.Value = Math.Clamp(volume, 0, 1);
                updateSponsorBlockMute();
            }
        }

        public void ActivateMediaSession()
        {
            if (mediaSessionEnabled)
                return;

            mediaSessionEnabled = true;
            mediaSession?.CreateMediaSession(api, fileName_Audio);
            mediaSession?.RegisterControlEvents(mediaSessionControls);
            Schedule(() =>
            {
                mediaSession?.UpdateMediaSession(videoData);
            });
            mediaSession?.UpdatePlayingState(IsPlaying());
            if (drawableTrack != null)
                mediaSession?.UpdateTimestamp(videoData, drawableTrack.CurrentTime);
        }

        public void DeactivateMediaSession()
        {
            if (!mediaSessionEnabled)
                return;

            mediaSessionEnabled = false;
            mediaSession?.UnregisterControlEvents();
            mediaSession?.DeleteMediaSession();
        }
    }
}
