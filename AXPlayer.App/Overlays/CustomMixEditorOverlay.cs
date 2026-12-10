// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AXPlayer.App.Audio;
using AXPlayer.App.Audio.CustomMix;
using AXPlayer.App.Config;
using AXPlayer.App.Graphics;
using AXPlayer.App.Graphics.Containers;
using AXPlayer.App.Graphics.Sprites;
using AXPlayer.App.Graphics.UserInterface;
using AXPlayer.App.Graphics.UserInterfaceV2;
using AXPlayer.App.Localisation;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Localisation;
using osu.Framework.Threading;
using osu.Framework.Platform;
using osuTK;
using osuTK.Graphics;
using Google.Apis.YouTube.v3.Data;
using AXPlayer.App.Online;

namespace AXPlayer.App.Overlays
{
    /// <summary>
    /// The editor for a custom mix transition between two playlist videos.
    /// </summary>
    /// <remarks>
    /// The editor follows the layout of the audio editor: a side overlay with sections that describe the outgoing
    /// and the incoming track. Every track holds its own set of effect curves, and the timing of the transition can
    /// be changed here as well.
    /// </remarks>
    public partial class CustomMixEditorOverlay : SideOverlayContainer
    {
        /// <summary>
        /// Invoked with the edited transition when the user saves it.
        /// </summary>
        public Action<CustomMixTransition> SaveAction;

        /// <summary>
        /// Invoked when the user removes the transition of this boundary.
        /// </summary>
        public Action ClearAction;

        /// <summary>
        /// Invoked when the user closes the editor.
        /// </summary>
        public Action CloseAction;

        /// <summary>
        /// Invoked with <c>true</c> while a transition is previewed and with <c>false</c> once the preview stopped.
        /// The playback pauses the video meanwhile, so the preview is heard on its own.
        /// </summary>
        public Action<bool> PreviewStateChanged;

        /// <summary>
        /// The speed the videos are played at. The preview is heard at the same speed, so it sounds like the
        /// transition will once the playlist reaches it.
        /// </summary>
        public Bindable<double> PlaybackSpeed = new Bindable<double>(1);

        [Resolved]
        private OverlayColourProvider colourProvider { get; set; }

        [Resolved]
        private AXPlayerConfigManager appConfig { get; set; }

        [Resolved]
        private NewToastOverlay newToastOverlay { get; set; }

        [Resolved]
        private Clipboard clipboard { get; set; }

        private readonly BindableNumber<float> transitionStart = new BindableNumber<float>(4)
        {
            MinValue = (float)CustomMixTransition.MIN_DURATION,
            MaxValue = (float)CustomMixTransition.MAX_START,
            Precision = 0.1f,
        };

        private readonly Bindable<CustomMixBarLength> bars = new Bindable<CustomMixBarLength>(CustomMixTransition.DEFAULT_BARS);

        private readonly BindableNumber<float> incomingStart = new BindableNumber<float>(0)
        {
            MinValue = 0,
            MaxValue = (float)CustomMixTransition.MAX_INCOMING_START_OFFSET,
            Precision = 0.1f,
        };

        private CustomMixTransition transition;

        private IconButton closeButton;
        private ProjectYomiSpriteText titleText;
        private ProjectYomiSpriteText outgoingTitle;
        private ProjectYomiSpriteText incomingTitle;
        private ProjectYomiSpriteText statusText;
        private Box topMask;
        private Box bottomMask;

        private FillFlowContainer outgoingEffects;
        private FillFlowContainer incomingEffects;
        private FillFlowContainer outgoingAddRow;
        private FillFlowContainer incomingAddRow;

        private CustomMixVideoMetadataDisplay outgoingMetadataDisplay;
        private CustomMixVideoMetadataDisplay incomingMetadataDisplay;

        /// <summary>
        /// Resolves the audio files of the outgoing and the incoming video of the boundary. The files are looked up
        /// when the preview starts, because a video that is still being downloaded becomes available later.
        /// </summary>
        public Func<(string Outgoing, string Incoming)> PreviewAudioProvider;

        /// <summary>
        /// Resolves the ffmpeg executable that is used to draw the waveforms of the preview.
        /// </summary>
        public Func<string> FFmpegPathProvider;

        private CustomMixPreview preview;
        private CustomMixPreviewDisplay previewDisplay;
        private GridContainer barsRow;
        private readonly List<(RoundedButton Button, CustomMixBarLength Bars)> barsButtons = new List<(RoundedButton, CustomMixBarLength)>();

        private int peaksGeneration;
        private ScheduledDelegate peaksDebounce;

        /// <summary>
        /// The silence detected at the end of the outgoing video, in seconds. The playback skips it when the
        /// corresponding setting is on, so the preview has to skip it as well to describe the same audio.
        /// </summary>
        private double outgoingTailSilence;


        public CustomMixEditorOverlay()
        {
            Size = new Vector2(1f, 1f);
            Width = 420;
            RelativeSizeAxes = Axes.Y;
            CornerRadius = new CornersInfo(AXPlayerApp.UI_CORNER_RADIUS, AXPlayerApp.UI_CORNER_RADIUS, 0, 0);
            Masking = true;
            Origin = Anchor.CentreRight;
            Anchor = Anchor.CentreRight;

            Child = new Container
            {
                RelativeSizeAxes = Axes.Both,
                Children = new Drawable[]
                {
                    new OverlayBackground
                    {
                        RelativeSizeAxes = Axes.Both,
                    },
                    new ProjectYomiScrollContainer
                    {
                        RelativeSizeAxes = Axes.Both,
                        ScrollbarVisible = false,
                        Padding = new MarginPadding
                        {
                            Bottom = 56,
                            Top = 56,
                            Horizontal = 4,
                        },
                        Child = new FillFlowContainer
                        {
                            RelativeSizeAxes = Axes.X,
                            AutoSizeAxes = Axes.Y,
                            Direction = FillDirection.Vertical,
                            Spacing = new Vector2(0, 4),
                            Padding = new MarginPadding { Horizontal = 8 },
                            Children = new Drawable[]
                            {
                                /*
                                new FillFlowContainer
                                {
                                    RelativeSizeAxes = Axes.X,
                                    AutoSizeAxes = Axes.Y,
                                    Direction = FillDirection.Vertical,
                                    Spacing = new Vector2(0, 2),
                                    Margin = new MarginPadding { Horizontal = 22, Bottom = 8 },
                                    Children = new Drawable[]
                                    {
                                        outgoingTitle = new ProjectYomiSpriteText
                                        {
                                            Text = AXPlayerStrings.CustomMixOutgoingTrack,
                                            Font = AXPlayerApp.DefaultFont.With(size: 16, weight: "Bold"),
                                        },
                                        incomingTitle = new ProjectYomiSpriteText
                                        {
                                            Text = AXPlayerStrings.CustomMixIncomingTrack,
                                            Font = AXPlayerApp.DefaultFont.With(size: 16, weight: "Bold"),
                                        },
                                        statusText = new ProjectYomiSpriteText
                                        {
                                            Font = AXPlayerApp.DefaultFont.With(size: 13),
                                        },
                                    },
                                },
                                */
                                outgoingMetadataDisplay = new CustomMixVideoMetadataDisplay
                                {
                                    RelativeSizeAxes = Axes.X,
                                    Height = 33,
                                },
                                new Container
                                {
                                    RelativeSizeAxes = Axes.X,
                                    AutoSizeAxes = Axes.Y,
                                    Padding = new MarginPadding { Horizontal = 22, Vertical = 6 },
                                    Child = previewDisplay = new CustomMixPreviewDisplay
                                    {
                                        PlayAction = togglePreview,
                                    },
                                },
                                incomingMetadataDisplay = new CustomMixVideoMetadataDisplay
                                {
                                    RelativeSizeAxes = Axes.X,
                                    Height = 33,
                                },
                                new SettingsSectionHeader
                                {
                                    Name = "Custom Mix - Timing",
                                    Icon = MaterialSymbols.Filled.Stopwatch,
                                    Title = AXPlayerStrings.CustomMix,
                                },
                                createLengthSelector(),
                                new SettingsItemV2(new FormSliderBar<float>
                                {
                                    Caption = AXPlayerStrings.CustomMixTransitionStart,
                                    Icon = MaterialSymbols.Filled.Stopwatch,
                                    Current = transitionStart,
                                    KeyboardStep = 0.5f,
                                    LabelFormat = value => $"{value:N1}s",
                                    CornerType = FormControlCornerType.Top,
                                }),
                                new SettingsItemV2(new FormSliderBar<float>
                                {
                                    Caption = AXPlayerStrings.CustomMixIncomingStart,
                                    Icon = MaterialSymbols.Filled.Play,
                                    Current = incomingStart,
                                    KeyboardStep = 0.5f,
                                    LabelFormat = value => $"{value:N1}s",
                                    CornerType = FormControlCornerType.Bottom,
                                }),
                                new SettingsSectionHeader
                                {
                                    Name = "Custom Mix - Outgoing",
                                    Icon = MaterialSymbols.Filled.VolumeUp,
                                    Title = AXPlayerStrings.CustomMixOutgoingTrack,
                                },
                                outgoingEffects = new FillFlowContainer
                                {
                                    RelativeSizeAxes = Axes.X,
                                    AutoSizeAxes = Axes.Y,
                                    Direction = FillDirection.Vertical,
                                    Spacing = new Vector2(0, 4),
                                },
                                outgoingAddRow = new FillFlowContainer
                                {
                                    RelativeSizeAxes = Axes.X,
                                    AutoSizeAxes = Axes.Y,
                                    Direction = FillDirection.Vertical,
                                    Spacing = new Vector2(0, 4),
                                },
                                new SettingsSectionHeader
                                {
                                    Name = "Custom Mix - Incoming",
                                    Icon = MaterialSymbols.Filled.VolumeUp,
                                    Title = AXPlayerStrings.CustomMixIncomingTrack,
                                },
                                incomingEffects = new FillFlowContainer
                                {
                                    RelativeSizeAxes = Axes.X,
                                    AutoSizeAxes = Axes.Y,
                                    Direction = FillDirection.Vertical,
                                    Spacing = new Vector2(0, 4),
                                },
                                incomingAddRow = new FillFlowContainer
                                {
                                    RelativeSizeAxes = Axes.X,
                                    AutoSizeAxes = Axes.Y,
                                    Direction = FillDirection.Vertical,
                                    Spacing = new Vector2(0, 4),
                                },
                                new SettingsSectionHeader
                                {
                                    Name = "Custom Mix - JSON",
                                    Icon = MaterialSymbols.Filled.Save,
                                    Title = AXPlayerStrings.CustomMixSaveJsonFile,
                                },
                                new Container
                                {
                                    RelativeSizeAxes = Axes.X,
                                    AutoSizeAxes = Axes.Y,
                                    Padding = new MarginPadding { Horizontal = 22, Bottom = 4 },
                                    Children = new Drawable[]
                                    {
                                        new FillFlowContainer
                                        {
                                            RelativeSizeAxes = Axes.X,
                                            AutoSizeAxes = Axes.Y,
                                            Direction = FillDirection.Vertical,
                                            Spacing = new Vector2(0, 6),
                                            Children = new Drawable[]
                                            {
                                                createButton(AXPlayerStrings.CustomMixSave, saveTransition),
                                                createButton(AXPlayerStrings.CustomMixCopyJson, copyJson),
                                                createButton(AXPlayerStrings.CustomMixSaveJsonFile, saveJsonFile),
                                                createButton(AXPlayerStrings.CustomMixImportJson, importJson),
                                                createButton(AXPlayerStrings.CustomMixClear, clearTransition),
                                            },
                                        },
                                    },
                                },
                            },
                        },
                    },
                    topMask = new Box
                    {
                        Name = "masking of overlay",
                        RelativeSizeAxes = Axes.X,
                        Height = 56 + 20,
                    },
                    bottomMask = new Box
                    {
                        Name = "masking of overlay",
                        RelativeSizeAxes = Axes.X,
                        Anchor = Anchor.BottomCentre,
                        Origin = Anchor.BottomCentre,
                        Height = 56 + 20,
                    },
                    closeButton = new IconButton
                    {
                        Enabled = { Value = true },
                        Origin = Anchor.TopRight,
                        Anchor = Anchor.TopRight,
                        Margin = new MarginPadding(14),
                        Size = new Vector2(35, 35),
                        IconScale = new Vector2(0.8f),
                        Icon = MaterialSymbols.Filled.Times,
                        Action = () => CloseAction?.Invoke(),
                    },
                    titleText = new ProjectYomiSpriteText
                    {
                        Origin = Anchor.TopCentre,
                        Anchor = Anchor.TopCentre,
                        Text = AXPlayerStrings.CustomMixEditor,
                        Margin = new MarginPadding(16),
                        Font = AXPlayerApp.DefaultFont.With(size: 30, weight: "ExtraBold"),
                    },
                    preview = new CustomMixPreview(),
                },
            };

            preview.StateChanged = onPreviewStateChanged;
            preview.Failed = () => newToastOverlay.ShowToast(AXPlayerStrings.CustomMixPreviewUnavailable);

            transitionStart.BindValueChanged(value => onTransitionStartChanged(value.NewValue));
            incomingStart.BindValueChanged(value => onIncomingStartChanged(value.NewValue));
            bars.BindValueChanged(value => onBarsChanged(value.NewValue));

            previewDisplay.SetBars(bars.Value);
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            titleText.Colour = colourProvider.Content2;
            closeButton.BackgroundColour = colourProvider.Background4;

            //outgoingTitle.Colour = colourProvider.Content2;
            //incomingTitle.Colour = colourProvider.Content2;
            //statusText.Colour = colourProvider.Highlight1;

            topMask.Colour = ColourInfo.GradientVertical(colourProvider.Background5, colourProvider.Background5.Opacity(0));
            bottomMask.Colour = ColourInfo.GradientVertical(colourProvider.Background5.Opacity(0), colourProvider.Background5);

            // The speed can be changed while the editor is open, so the running preview follows it. The configuration
            // is only available once the dependencies are resolved, which is why this is not done in the constructor.
            PlaybackSpeed.BindValueChanged(speed => preview.SetPlaybackSpeed(speed.NewValue, appConfig.Get<bool>(AXPlayerSetting.AdjustPitchOnSpeedChange)));
            appConfig.GetBindable<bool>(AXPlayerSetting.AdjustPitchOnSpeedChange).BindValueChanged(preservePitch => preview.SetPlaybackSpeed(PlaybackSpeed.Value, preservePitch.NewValue));

            updateBarsButtons();
            refreshPreviewPeaks(true);
        }

        protected override void Update()
        {
            base.Update();

            if (previewDisplay == null || preview == null)
                return;

            previewDisplay.IsPlaying = preview.IsPlaying;
            previewDisplay.Progress = preview.Progress;
        }

        [Resolved]
        private YouTubeAPI api { get; set; }

        /// <summary>
        /// Loads a transition into the editor.
        /// </summary>
        public void LoadTransition(CustomMixTransition value, string outgoingVideoTitle, string incomingVideoTitle)
        {
            StopPreview();

            transition = value?.Clone() ?? throw new ArgumentNullException(nameof(value));

            //outgoingTitle.Text = string.IsNullOrEmpty(outgoingVideoTitle) ? AXPlayerStrings.CustomMixOutgoingTrack : outgoingVideoTitle;
            //incomingTitle.Text = string.IsNullOrEmpty(incomingVideoTitle) ? AXPlayerStrings.CustomMixIncomingTrack : incomingVideoTitle;

            Task.Run(async () =>
            {
                Video outgoingVideoData = api.GetVideo(transition.OutgoingVideoId);
                Video incomingVideoData = api.GetVideo(transition.IncomingVideoId);

                Schedule(() =>
                {
                    outgoingMetadataDisplay.UpdateVideo(outgoingVideoData);
                    incomingMetadataDisplay.UpdateVideo(incomingVideoData);
                });
            });

            //statusText.Text = appConfig.HasCustomMixTransition(transition.OutgoingVideoId, transition.IncomingVideoId) ? AXPlayerStrings.CustomMixMixed : AXPlayerStrings.CustomMixNotMixed;

            bars.Value = transition.Bars;

            // The transition can never start later than the time it takes, so the slider cannot go below it.
            transitionStart.MinValue = (float)transition.TransitionDuration;
            transitionStart.Value = (float)transition.TransitionStart;
            incomingStart.Value = (float)transition.IncomingStartOffset;

            previewDisplay.Transition = transition;
            previewDisplay.SetBars(transition.Bars);

            rebuildEffects();
            refreshPreviewPeaks();
        }

        /// <summary>
        /// Builds the selector of the transition length, which picks the length in bars of a measure.
        /// </summary>
        private Drawable createLengthSelector()
        {
            barsRow = new GridContainer
            {
                RelativeSizeAxes = Axes.X,
                Height = 44,
                RowDimensions = new[] { new Dimension(GridSizeMode.Absolute, 44) },
                ColumnDimensions = new[]
                {
                    new Dimension(GridSizeMode.Relative, 0.25f),
                    new Dimension(GridSizeMode.Relative, 0.25f),
                    new Dimension(GridSizeMode.Relative, 0.25f),
                    new Dimension(GridSizeMode.Relative, 0.25f),
                },
            };

            var cells = new Drawable[CustomMixBars.All.Length];

            for (int i = 0; i < CustomMixBars.All.Length; i++)
            {
                CustomMixBarLength value = CustomMixBars.All[i];

                var button = new RoundedButton
                {
                    RelativeSizeAxes = Axes.X,
                    Height = 46,
                    Text = AXPlayerStrings.CustomMixBars((int)value),
                    Action = () => bars.Value = value,
                };

                barsButtons.Add((button, value));

                cells[i] = new Container
                {
                    RelativeSizeAxes = Axes.X,
                    Height = 46,
                    Padding = new MarginPadding { Horizontal = 3, Vertical = 3 },
                    Child = button,
                };
            }

            barsRow.Content = new[] { cells };

            return new Container
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Padding = new MarginPadding { Horizontal = 22, Vertical = 4 },
                Child = new FillFlowContainer
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Direction = FillDirection.Vertical,
                    Spacing = new Vector2(0, 6),
                    Children = new Drawable[]
                    {
                        new ProjectYomiSpriteText
                        {
                            Text = AXPlayerStrings.CustomMixTransitionLength,
                            Font = AXPlayerApp.DefaultFont.With(size: 13),
                            Alpha = 0.7f,
                        },
                        barsRow,
                    },
                },
            };
        }

        private void updateBarsButtons()
        {
            foreach ((RoundedButton button, CustomMixBarLength value) in barsButtons)
                button.BackgroundColour = value == bars.Value ? colourProvider.Highlight1 : colourProvider.Background4;
        }

        /// <summary>
        /// Stops a running preview.
        /// </summary>
        public void StopPreview() => preview?.Stop();

        public override void Hide()
        {
            StopPreview();
            peaksDebounce?.Cancel();
            base.Hide();
        }

        private async void togglePreview()
        {
            if (preview.IsPlaying)
            {
                StopPreview();
                return;
            }

            (string outgoing, string incoming) = PreviewAudioProvider?.Invoke() ?? (null, null);

            if (transition == null || string.IsNullOrEmpty(outgoing) || string.IsNullOrEmpty(incoming))
            {
                newToastOverlay.ShowToast(AXPlayerStrings.CustomMixPreviewUnavailable);
                return;
            }

            bool trimSilence = appConfig.Get<bool>(AXPlayerSetting.CustomMixSilenceTrim);
            string ffmpeg = FFmpegPathProvider?.Invoke();
            double tailSilence = outgoingTailSilence;

            // The playback skips the silence at the end of the outgoing video, so the preview has to start at the same
            // position. The analysis is cached, so this only waits for the one the waveform already started.
            if (!string.IsNullOrEmpty(ffmpeg))
            {
                CrossfadeAnalysis analysis = await CrossfadeAnalyzer.AnalyseAsync(outgoing, ffmpeg);

                if (IsDisposed || transition == null)
                    return;

                tailSilence = analysis.HasTailAnalysis ? Math.Max(0, analysis.TailSilenceSeconds) : 0;
                outgoingTailSilence = tailSilence;
            }

            if (IsDisposed || transition == null)
                return;

            // The audio of a video may have finished downloading while the editor was open, so the waveform of the
            // preview is refreshed here as well.
            refreshPreviewPeaks(true);

            // The preview is played with exactly the plan the playback creates and at the speed the video plays at,
            // so it sounds like the real transition.
            preview.Start(transition, outgoing, incoming, tailSilence, trimSilence, PlaybackSpeed.Value, appConfig.Get<bool>(AXPlayerSetting.AdjustPitchOnSpeedChange));
        }

        private void onPreviewStateChanged(bool previewing)
        {
            PreviewStateChanged?.Invoke(previewing);
        }

        private void onBarsChanged(CustomMixBarLength value)
        {
            previewDisplay.SetBars(value);
            updateBarsButtons();

            if (transition == null)
                return;

            // The preview plays the timing that was set before the change, so it is restarted instead of drifting.
            StopPreview();

            transition.Bars = value;

            /*
            // The transition can never be longer than the time that is left before the outgoing video ends.
            transitionStart.MinValue = (float)transition.TransitionDuration;

            if (transition.TransitionStart < transition.TransitionDuration)
                transitionStart.Value = (float)transition.TransitionDuration;
            */

            previewDisplay.Refresh();
            refreshPreviewPeaks();
        }

        private void onTransitionStartChanged(float value)
        {
            if (transition == null)
                return;

            StopPreview();

            transition.TransitionStart = Math.Max(value, transition.TransitionDuration);

            // The slider is moved back when the transition would not fit before the end of the outgoing video.
            if (Math.Abs(transitionStart.Value - (float)transition.TransitionStart) > 0.001f)
                transitionStart.Value = (float)transition.TransitionStart;

            refreshPreviewPeaks();
        }

        private void onIncomingStartChanged(float value)
        {
            if (transition == null)
                return;

            StopPreview();

            transition.IncomingStartOffset = value;
            refreshPreviewPeaks();
        }

        /// <summary>
        /// Queues the analysis of the waveforms of both tracks. The analysis runs in the background, because it
        /// decodes the audio with ffmpeg.
        /// </summary>
        private void refreshPreviewPeaks(bool immediately = false)
        {
            if (!IsLoaded || previewDisplay == null)
                return;

            peaksDebounce?.Cancel();
            peaksDebounce = Scheduler.AddDelayed(analysePeaks, immediately ? 0 : 200);
        }

        private void analysePeaks()
        {
            if (transition == null || previewDisplay == null)
                return;

            int generation = ++peaksGeneration;

            (string outgoing, string incoming) = PreviewAudioProvider?.Invoke() ?? (null, null);
            string ffmpeg = FFmpegPathProvider?.Invoke();

            // The preview window starts where the transition starts and keeps playing a little after it ended, so
            // the outgoing waveform is the last lead seconds of the track while the lane itself is longer.
            double length = Math.Max(CustomMixPreview.MIN_PREVIEW_LENGTH, transition.TransitionDuration + CustomMixPreview.TAIL_SECONDS);
            double outgoingStart = transition.TransitionStart;
            double incomingStart = transition.IncomingStartOffset;

            if (string.IsNullOrEmpty(outgoing) || string.IsNullOrEmpty(incoming) || string.IsNullOrEmpty(ffmpeg))
            {
                previewDisplay.SetPeaks(null, null);
                return;
            }

            bool trimSilence = appConfig.Get<bool>(AXPlayerSetting.CustomMixSilenceTrim);

            Task.Run(async () =>
            {
                // The playback anchors the transition to the audible end of the outgoing video, so the preview has to
                // describe the same audio by adding the silence that is skipped to the start of its window.
                CrossfadeAnalysis analysis = await CrossfadeAnalyzer.AnalyseAsync(outgoing, ffmpeg).ConfigureAwait(false);
                double tailSilence = trimSilence && analysis.HasTailAnalysis ? Math.Max(0, analysis.TailSilenceSeconds) : 0;

                double[] outgoingPeaks = await AudioWaveform.GetPeaksAsync(outgoing, ffmpeg, outgoingStart + tailSilence, true, length, 160).ConfigureAwait(false);
                double[] incomingPeaks = await AudioWaveform.GetPeaksAsync(incoming, ffmpeg, incomingStart, false, length, 160).ConfigureAwait(false);

                Schedule(() =>
                {
                    if (generation != peaksGeneration || previewDisplay == null)
                        return;

                    // The preview builds exactly the plan the playback builds, which needs the analysed silence.
                    outgoingTailSilence = analysis.HasTailAnalysis ? Math.Max(0, analysis.TailSilenceSeconds) : 0;
                    previewDisplay.SetPeaks(outgoingPeaks, incomingPeaks);
                });
            });
        }

        private void rebuildEffects()
        {
            if (transition == null)
                return;

            buildChannel(transition.Outgoing, outgoingEffects, outgoingAddRow);
            buildChannel(transition.Incoming, incomingEffects, incomingAddRow);

            previewDisplay?.Refresh();
        }

        private void buildChannel(CustomMixChannelEffects channel, FillFlowContainer effectTarget, FillFlowContainer addTarget)
        {
            effectTarget.Clear();
            addTarget.Clear();

            if (channel == null)
                return;

            foreach (CustomMixCurve curve in channel.Curves)
            {
                CustomMixEffectType effect = curve.Effect;

                effectTarget.Add(new CustomMixEffectPanel(effect, curve, effect != CustomMixEffectType.Volume, () =>
                {
                    channel.RemoveEffect(effect);
                    rebuildEffects();
                    previewDisplay?.Refresh();
                })
                {
                    CurveChanged = () => previewDisplay?.Refresh(),
                });
            }

            if (channel.Curves.Count >= Enum.GetValues<CustomMixEffectType>().Length)
                return;

            foreach (CustomMixEffectType effect in Enum.GetValues<CustomMixEffectType>())
            {
                if (channel.HasEffect(effect))
                    continue;

                CustomMixEffectType added = effect;

                addTarget.Add(new Container
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Padding = new MarginPadding { Horizontal = 22 },
                    Child = new RoundedButton
                    {
                        RelativeSizeAxes = Axes.X,
                        Height = 38,
                        Text = CustomMixEffectPanel.GetEffectName(added),
                        BackgroundColour = colourProvider.Background4,
                        Action = () =>
                        {
                            channel.AddEffect(added);
                            rebuildEffects();
                        },
                    },
                });
            }
        }

        private static RoundedButton createButton(LocalisableString text, Action action) => new RoundedButton
        {
            RelativeSizeAxes = Axes.X,
            Height = 42,
            Text = text,
            Action = action,
        };

        private bool ensureTransition()
        {
            if (transition != null)
                return true;

            newToastOverlay.ShowToast(AXPlayerStrings.CustomMixNotMixed);
            return false;
        }

        private void saveTransition()
        {
            if (!ensureTransition())
                return;

            SaveAction?.Invoke(transition.Clone());
            //statusText.Text = AXPlayerStrings.CustomMixMixed;
            newToastOverlay.ShowToast(AXPlayerStrings.CustomMixSaved);
        }

        private void copyJson()
        {
            if (!ensureTransition())
                return;

            clipboard.SetText(transition.ToJson());
            newToastOverlay.ShowToast(AXPlayerStrings.CustomMixJsonCopied);
        }

        private void saveJsonFile()
        {
            if (!ensureTransition())
                return;

            string path = appConfig.ExportCustomMixTransitionToFile(transition);

            if (string.IsNullOrEmpty(path))
                return;

            newToastOverlay.ShowToast(AXPlayerStrings.CustomMixJsonSaved(path));
        }

        private void importJson()
        {
            if (!ensureTransition())
                return;

            string json = clipboard.GetText();

            CustomMixTransition imported = appConfig.ImportCustomMixTransitionFromJson(json, transition.OutgoingVideoId, transition.IncomingVideoId);

            if (imported == null)
            {
                newToastOverlay.ShowToast(AXPlayerStrings.CustomMixImportFailed);
                return;
            }

            LoadTransition(imported, outgoingTitle.Text.ToString(), incomingTitle.Text.ToString());
        }

        private void clearTransition()
        {
            if (!ensureTransition())
                return;

            ClearAction?.Invoke();
            //statusText.Text = AXPlayerStrings.CustomMixNotMixed;
            newToastOverlay.ShowToast(AXPlayerStrings.CustomMixCleared);
        }
    }
}
