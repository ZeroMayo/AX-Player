// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using AXPlayer.App.Audio;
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
using osu.Framework.Graphics.Sprites;
using osu.Framework.Input.Events;
using osu.Framework.Localisation;
using osuTK;
using osuTK.Graphics;

namespace AXPlayer.App.Overlays
{
    /// <summary>
    /// A dedicated editor for the Smart Mix profile of a single video. The overlay only edits and
    /// visualises the profile; the owning screen is responsible for previewing and for persisting it.
    /// </summary>
    public partial class SmartMixEditorOverlay : SideOverlayContainer
    {
        /// <summary>
        /// The width of the editor panel.
        /// </summary>
        public const float WIDTH = 460;

        /// <summary>
        /// Raised when the user asks to hear the edited profile.
        /// </summary>
        public event Action<string, SmartMixProfile>? PreviewRequested;

        /// <summary>
        /// Raised when the user asks to stop hearing the edited profile.
        /// </summary>
        public event Action? PreviewStopRequested;

        /// <summary>
        /// Raised while the preview is active and one of the axes changes, so the live preview follows the editor.
        /// </summary>
        public event Action<string, SmartMixProfile>? PreviewProfileChanged;

        /// <summary>
        /// Raised when the user applies the profile.
        /// </summary>
        public event Action<string, SmartMixProfile>? ProfileApplied;

        /// <summary>
        /// Raised when the editor should be dismissed.
        /// </summary>
        public event Action? Closed;

        /// <summary>
        /// The video the currently displayed profile belongs to.
        /// </summary>
        public string VideoId { get; private set; } = string.Empty;

        /// <summary>
        /// The profile currently represented by the editor controls.
        /// </summary>
        public SmartMixProfile Profile => new SmartMixProfile(volume.Value, equalizer.Value, filter.Value).Normalised;

        /// <summary>
        /// The graph showing the response of the currently edited profile.
        /// </summary>
        public SmartMixGraph Graph => graph;

        /// <summary>
        /// The preset currently selected in the editor, or <see cref="SmartMixPreset.Custom"/> when the
        /// profile was edited by hand.
        /// </summary>
        public SmartMixPreset SelectedPreset { get; private set; } = SmartMixPreset.Custom;

        /// <summary>
        /// Whether the preview is currently playing.
        /// </summary>
        public bool PreviewActive { get; private set; }

        private readonly BindableNumber<float> volume = new BindableNumber<float>(0f) { MinValue = -1, MaxValue = 1, Precision = 0.01f };
        private readonly BindableNumber<float> equalizer = new BindableNumber<float>(0f) { MinValue = -1, MaxValue = 1, Precision = 0.01f };
        private readonly BindableNumber<float> filter = new BindableNumber<float>(0f) { MinValue = -1, MaxValue = 1, Precision = 0.01f };

        private const float header_height = 58;
        private const float row_header_height = 46;

        private static readonly Color4 volume_colour = Color4Extensions.FromHex("66ccff");
        private static readonly Color4 equalizer_colour = Color4Extensions.FromHex("ffcc22");
        private static readonly Color4 filter_colour = Color4Extensions.FromHex("05ffa2");

        private readonly Dictionary<SmartMixPreset, SmartMixPresetChip> presetChips = new Dictionary<SmartMixPreset, SmartMixPresetChip>();

        private TruncatingSpriteText videoTitleText = null!;
        private ProjectYomiSpriteText statusText = null!;
        private ProjectYomiSpriteText hintText = null!;
        private SmartMixGraph graph = null!;
        private IconButton previewButton = null!;
        private SmartMixSaveButton saveButton = null!;
        private RoundedAltButton resetButton = null!;
        private SmartMixAxisRow volumeRow = null!;
        private SmartMixAxisRow equalizerRow = null!;
        private SmartMixAxisRow filterRow = null!;
        private SmartMixAxisRow? expandedRow;

        private LocalisableString? statusMessage;
        private bool smartMixEnabled;
        private bool isPopulating;
        private bool isBulkEditing;

        public SmartMixEditorOverlay()
        {
            RelativeSizeAxes = Axes.Y;
            Width = WIDTH;
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider overlayColourProvider, ProjectYomiColour colours)
        {
            Children = new Drawable[]
            {
                new OverlayBackground { RelativeSizeAxes = Axes.Both },
                createHeader(overlayColourProvider, colours),
                new ProjectYomiScrollContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    ScrollbarVisible = false,
                    Padding = new MarginPadding
                    {
                        Top = header_height,
                        Bottom = 16,
                        Horizontal = 20,
                    },
                    Children = new Drawable[]
                    {
                        new FillFlowContainer
                        {
                            RelativeSizeAxes = Axes.X,
                            AutoSizeAxes = Axes.Y,
                            Direction = FillDirection.Vertical,
                            Spacing = new Vector2(0, 8),
                            Children = new Drawable[]
                            {
                                createVideoBanner(overlayColourProvider, colours),
                                createGraphHost(),
                                createLegend(overlayColourProvider),
                                new ProjectYomiSpriteText
                                {
                                    RelativeSizeAxes = Axes.X,
                                    Text = AXPlayerStrings.SmartMixGraphHint,
                                    Font = AXPlayerApp.DefaultFont.With(size: 12),
                                    Colour = overlayColourProvider.Content2.Opacity(0.55f),
                                },
                                createPresetSection(overlayColourProvider),
                                volumeRow = createAxisRow(AXPlayerStrings.SmartMixVolume, MaterialSymbols.Filled.VolumeUp, volume_colour, volume, formatVolume, AXPlayerStrings.SmartMixVolumeHint, overlayColourProvider),
                                equalizerRow = createAxisRow(AXPlayerStrings.SmartMixEqualizer, MaterialSymbols.Filled.SlidersH, equalizer_colour, equalizer, formatEqualizer, AXPlayerStrings.SmartMixEqualizerHint, overlayColourProvider),
                                filterRow = createAxisRow(AXPlayerStrings.SmartMixFilter, MaterialSymbols.Filled.Wind, filter_colour, filter, formatFilter, AXPlayerStrings.SmartMixFilterHint, overlayColourProvider),
                                statusText = new ProjectYomiSpriteText
                                {
                                    RelativeSizeAxes = Axes.X,
                                    Font = AXPlayerApp.DefaultFont.With(size: 13),
                                    Colour = overlayColourProvider.Content2,
                                    Margin = new MarginPadding { Top = 4 },
                                },
                                hintText = new ProjectYomiSpriteText
                                {
                                    RelativeSizeAxes = Axes.X,
                                    Font = AXPlayerApp.DefaultFont.With(size: 12),
                                    Colour = overlayColourProvider.Content2.Opacity(0.55f),
                                    Margin = new MarginPadding { Bottom = 6 },
                                },
                                new FillFlowContainer
                                {
                                    AutoSizeAxes = Axes.Both,
                                    Direction = FillDirection.Horizontal,
                                    Child = resetButton = new RoundedAltButton
                                    {
                                        Size = new Vector2(104, 36),
                                        Text = AXPlayerStrings.SmartMixReset,
                                        Action = resetProfile,
                                    },
                                },
                            },
                        },
                    },
                },
                new IconButton
                {
                    Enabled = { Value = true },
                    Origin = Anchor.TopRight,
                    Anchor = Anchor.TopRight,
                    Margin = new MarginPadding(14),
                    Size = new Vector2(35, 35),
                    IconScale = new Vector2(0.8f),
                    Icon = MaterialSymbols.Filled.Times,
                    BackgroundColour = overlayColourProvider.Background4,
                    Action = () => Closed?.Invoke(),
                },
            };

            graph.BindAxes(volume, equalizer, filter);
            setSelectedPreset(SmartMixPreset.Custom);
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            volume.ValueChanged += _ => onAxisChanged();
            equalizer.ValueChanged += _ => onAxisChanged();
            filter.ValueChanged += _ => onAxisChanged();
            updateHint();
        }

        /// <summary>
        /// Displays the profile of the given video.
        /// </summary>
        public void ShowFor(string videoId, string title, SmartMixProfile profile, bool smartMixEnabled)
        {
            VideoId = videoId;
            this.smartMixEnabled = smartMixEnabled;

            isPopulating = true;

            try
            {
                volume.Value = profile.Volume;
                equalizer.Value = profile.Equalizer;
                filter.Value = profile.Filter;
            }
            finally
            {
                isPopulating = false;
            }

            videoTitleText.Text = AXPlayerStrings.SmartMixVideoBanner(string.IsNullOrWhiteSpace(title) ? videoId : title);
            graph.ShowProfile(Profile);

            collapseRows();
            setSelectedPreset(SmartMixPresets.Find(Profile));

            SetStatus(null);
            updateHint();
        }

        /// <summary>
        /// Applies one of the quick presets to the editor.
        /// </summary>
        public void ApplyPreset(SmartMixPreset preset)
        {
            if (preset == SmartMixPreset.Custom)
            {
                setSelectedPreset(SmartMixPreset.Custom);
                return;
            }

            SmartMixProfile profile = SmartMixPresets.ProfileOf(preset);

            isBulkEditing = true;

            try
            {
                volume.Value = profile.Volume;
                equalizer.Value = profile.Equalizer;
                filter.Value = profile.Filter;
            }
            finally
            {
                isBulkEditing = false;
            }

            graph.ShowProfile(Profile);
            setSelectedPreset(preset);

            if (PreviewActive)
                PreviewProfileChanged?.Invoke(VideoId, Profile);
        }

        /// <summary>
        /// Reflects that the preview audio is being prepared. The button turns into a cancel action so the
        /// preparation can be abandoned without closing the editor.
        /// </summary>
        public void SetPreviewPreparing()
        {
            PreviewActive = true;
            previewButton.Icon = MaterialSymbols.Filled.Pause;
            previewButton.TooltipText = AXPlayerStrings.SmartMixStopPreview;
        }

        /// <summary>
        /// Reflects whether the preview is currently playing.
        /// </summary>
        public void SetPreviewActive(bool active)
        {
            PreviewActive = active;
            previewButton.Icon = active ? MaterialSymbols.Filled.Pause : MaterialSymbols.Filled.Play;
            previewButton.TooltipText = active ? AXPlayerStrings.SmartMixStopPreview : AXPlayerStrings.SmartMixPreview;

            if (active)
                SetStatus(AXPlayerStrings.SmartMixPreviewing);
            else if (statusMessage == AXPlayerStrings.SmartMixPreviewing)
                SetStatus(null);
        }

        /// <summary>
        /// Shows a short status message below the graph.
        /// </summary>
        public void SetStatus(LocalisableString? message, Color4? colour = null)
        {
            statusMessage = message;
            statusText.Text = message ?? string.Empty;
            statusText.Colour = message == null ? Color4.White.Opacity(0) : colour ?? Color4.White.Opacity(0.75f);
        }

        /// <summary>
        /// Confirms that the current profile was persisted.
        /// </summary>
        public void NotifyProfileSaved() => SetStatus(AXPlayerStrings.SmartMixSaved, Color4Extensions.FromHex("05ffa2"));

        private void updateHint()
        {
            hintText.Text = smartMixEnabled ? AXPlayerStrings.SmartMixEditorHint : AXPlayerStrings.SmartMixDisabledHint;
            hintText.Colour = smartMixEnabled ? Color4.White.Opacity(0.55f) : Color4Extensions.FromHex("ffcc22");
        }

        private void onAxisChanged()
        {
            graph.ShowProfile(Profile);

            if (isPopulating || isBulkEditing)
                return;

            setSelectedPreset(SmartMixPresets.Find(Profile));

            if (PreviewActive)
                PreviewProfileChanged?.Invoke(VideoId, Profile);
        }

        private void togglePreview()
        {
            if (PreviewActive)
            {
                PreviewStopRequested?.Invoke();
                return;
            }

            PreviewRequested?.Invoke(VideoId, Profile);
        }

        private void resetProfile()
        {
            isBulkEditing = true;

            try
            {
                volume.Value = 0;
                equalizer.Value = 0;
                filter.Value = 0;
            }
            finally
            {
                isBulkEditing = false;
            }

            graph.ShowProfile(Profile);
            setSelectedPreset(SmartMixPreset.Auto);

            if (PreviewActive)
                PreviewProfileChanged?.Invoke(VideoId, Profile);
        }

        private void applyProfile() => ProfileApplied?.Invoke(VideoId, Profile);

        private Drawable createHeader(OverlayColourProvider overlayColourProvider, ProjectYomiColour colours)
        {
            return new Container
            {
                RelativeSizeAxes = Axes.X,
                Height = header_height,
                Children = new Drawable[]
                {
                    new FillFlowContainer
                    {
                        Anchor = Anchor.CentreLeft,
                        Origin = Anchor.CentreLeft,
                        AutoSizeAxes = Axes.Both,
                        Direction = FillDirection.Horizontal,
                        Spacing = new Vector2(8, 0),
                        Margin = new MarginPadding { Left = 20 },
                        Children = new Drawable[]
                        {
                            new ProjectYomiSpriteText
                            {
                                Text = AXPlayerStrings.SmartMixEdit,
                                Font = AXPlayerApp.DefaultFont.With(size: 19, weight: "ExtraBold"),
                                Colour = overlayColourProvider.Content2,
                            },
                            createBetaBadge(overlayColourProvider, colours),
                        },
                    },
                    saveButton = new SmartMixSaveButton
                    {
                        Anchor = Anchor.CentreRight,
                        Origin = Anchor.CentreRight,
                        Margin = new MarginPadding { Right = 56 },
                        Size = new Vector2(84, 34),
                        Text = AXPlayerStrings.SmartMixSave,
                        BackgroundColour = colours.Green3,
                        Action = applyProfile,
                    },
                },
            };
        }

        private Drawable createVideoBanner(OverlayColourProvider overlayColourProvider, ProjectYomiColour colours)
        {
            return new Container
            {
                RelativeSizeAxes = Axes.X,
                Height = 48,
                Masking = true,
                CornerRadius = new CornersInfo(10),
                Children = new Drawable[]
                {
                    new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                        Colour = ColourInfo.GradientHorizontal(colours.Pink1.Opacity(0.9f), colours.Pink2.Opacity(0.9f)),
                    },
                    videoTitleText = new TruncatingSpriteText
                    {
                        RelativeSizeAxes = Axes.X,
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        Padding = new MarginPadding { Horizontal = 14 },
                        Text = string.Empty,
                        Font = AXPlayerApp.DefaultFont.With(size: 17, weight: "Bold"),
                        Colour = Color4.White,
                    },
                },
            };
        }

        private Drawable createGraphHost()
        {
            return new Container
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Children = new Drawable[]
                {
                    graph = new SmartMixGraph(),
                    previewButton = new IconButton
                    {
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        Size = new Vector2(46),
                        IconScale = new Vector2(1.1f),
                        Icon = MaterialSymbols.Filled.Play,
                        BackgroundColour = Color4.White,
                        TooltipText = AXPlayerStrings.SmartMixPreview,
                        Action = togglePreview,
                    },
                },
            };
        }

        private Drawable createPresetSection(OverlayColourProvider overlayColourProvider)
        {
            var chips = new FillFlowContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Horizontal,
                Spacing = new Vector2(6, 6),
            };

            foreach (SmartMixPreset preset in Enum.GetValues<SmartMixPreset>())
            {
                var chip = new SmartMixPresetChip(presetName(preset), overlayColourProvider, () => ApplyPreset(preset));
                presetChips[preset] = chip;
                chips.Add(chip);
            }

            return new FillFlowContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Spacing = new Vector2(0, 6),
                Margin = new MarginPadding { Top = 2 },
                Children = new Drawable[]
                {
                    new Container
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Child = new ProjectYomiSpriteText
                        {
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                            Text = AXPlayerStrings.SmartMixPresets,
                            Font = AXPlayerApp.DefaultFont.With(size: 12, weight: "Bold"),
                            Colour = overlayColourProvider.Content2.Opacity(0.6f),
                        },
                    },
                    chips,
                },
            };
        }

        private SmartMixAxisRow createAxisRow(LocalisableString caption, IconUsage icon, Color4 accentColour, BindableNumber<float> axis, Func<float, LocalisableString> format,
                                             LocalisableString hint, OverlayColourProvider overlayColourProvider)
        {
            var row = new SmartMixAxisRow(caption, icon, accentColour, axis, format, hint, overlayColourProvider);
            row.HeaderClicked += () => toggleRow(row);

            return row;
        }

        private void toggleRow(SmartMixAxisRow row)
        {
            bool expand = !row.Expanded;

            if (expandedRow != null && expandedRow != row)
                expandedRow.Expanded = false;

            row.Expanded = expand;
            expandedRow = expand ? row : null;
        }

        private void collapseRows()
        {
            volumeRow.Expanded = false;
            equalizerRow.Expanded = false;
            filterRow.Expanded = false;
            expandedRow = null;
        }

        private void setSelectedPreset(SmartMixPreset preset)
        {
            SelectedPreset = preset;

            foreach ((SmartMixPreset key, SmartMixPresetChip chip) in presetChips)
                chip.Selected = key == preset;
        }

        private static Drawable createBetaBadge(OverlayColourProvider overlayColourProvider, ProjectYomiColour colours)
        {
            return new Container
            {
                AutoSizeAxes = Axes.Both,
                Masking = true,
                CornerRadius = new CornersInfo(9),
                Margin = new MarginPadding { Top = 3 },
                Children = new Drawable[]
                {
                    new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                        Colour = colours.SeaFoam.Opacity(0.9f),
                    },
                    new ProjectYomiSpriteText
                    {
                        Text = AXPlayerStrings.SmartMixBeta,
                        Font = AXPlayerApp.DefaultFont.With(size: 10, weight: "Bold"),
                        Colour = ProjectYomiColour.Gray(0.1f),
                        Margin = new MarginPadding { Horizontal = 8, Vertical = 2 },
                    },
                },
            };
        }

        private static LocalisableString presetName(SmartMixPreset preset) => preset switch
        {
            SmartMixPreset.Auto => AXPlayerStrings.SmartMixPresetAuto,
            SmartMixPreset.Fade => AXPlayerStrings.SmartMixPresetFade,
            SmartMixPreset.Rise => AXPlayerStrings.SmartMixPresetRise,
            SmartMixPreset.Blend => AXPlayerStrings.SmartMixPresetBlend,
            SmartMixPreset.Weight => AXPlayerStrings.SmartMixPresetWeight,
            _ => AXPlayerStrings.SmartMixPresetCustom,
        };

        private static FillFlowContainer createLegend(OverlayColourProvider overlayColourProvider)
        {
            return new FillFlowContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Horizontal,
                Spacing = new Vector2(16, 4),
                Margin = new MarginPadding { Top = 2, Bottom = 4 },
                Children = new Drawable[]
                {
                    createLegendItem(AXPlayerStrings.SmartMixVolume, Color4Extensions.FromHex("66ccff")),
                    createLegendItem(AXPlayerStrings.SmartMixEqualizer, Color4Extensions.FromHex("ffcc22")),
                    createLegendItem(AXPlayerStrings.SmartMixFilter, Color4Extensions.FromHex("05ffa2")),
                    createLegendItem(AXPlayerStrings.SmartMixCombined, overlayColourProvider.Content1),
                },
            };
        }

        private static Drawable createLegendItem(LocalisableString text, Color4 colour)
        {
            return new FillFlowContainer
            {
                AutoSizeAxes = Axes.Both,
                Direction = FillDirection.Horizontal,
                Spacing = new Vector2(5, 0),
                Children = new Drawable[]
                {
                    new Container
                    {
                        Anchor = Anchor.CentreLeft,
                        Origin = Anchor.CentreLeft,
                        Size = new Vector2(9),
                        CornerRadius = new CornersInfo(4.5f),
                        Masking = true,
                        Child = new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = colour,
                        },
                    },
                    new ProjectYomiSpriteText
                    {
                        Text = text,
                        Font = AXPlayerApp.DefaultFont.With(size: 12),
                        Colour = colour,
                    },
                },
            };
        }

        private static LocalisableString formatGainDb(double gainDb) => $"{gainDb.ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture)} dB";

        private static LocalisableString formatVolume(float value) => formatGainDb(new SmartMixProfile(value, 0, 0).VolumeDb);

        private static LocalisableString formatEqualizer(float value)
        {
            var profile = new SmartMixProfile(0, value, 0);
            double gainDb = value < 0 ? profile.LowShelfGainDb : profile.HighShelfGainDb;

            return formatGainDb(gainDb);
        }

        private static LocalisableString formatFilter(float value)
        {
            var profile = new SmartMixProfile(0, 0, value);

            if (!profile.HasFilter)
                return AXPlayerStrings.SmartMixOff;

            double frequency = value > 0 ? profile.HighPassFrequency : profile.LowPassFrequency;
            string formattedFrequency = formatFrequency(frequency);

            return value > 0 ? AXPlayerStrings.SmartMixHighPassValue(formattedFrequency) : AXPlayerStrings.SmartMixLowPassValue(formattedFrequency);
        }

        /// <summary>
        /// An expandable row showing one Smart Mix axis, styled after the transition editor of the design
        /// reference. The header is always visible; the slider unfolds below it.
        /// </summary>
        private partial class SmartMixAxisRow : Container
        {
            public event Action? HeaderClicked;

            private readonly SmartMixAxisHeader header;
            private readonly Container body;
            private readonly ProjectYomiSpriteText valueText;
            private readonly SpriteIcon chevron;
            private readonly BindableNumber<float> axis;
            private readonly Func<float, LocalisableString> formatValue;

            private bool expanded;

            public bool Expanded
            {
                get => expanded;
                set
                {
                    if (expanded == value)
                        return;

                    expanded = value;
                    chevron.Icon = value ? MaterialSymbols.Filled.ChevronUp : MaterialSymbols.Filled.ChevronDown;

                    if (value)
                    {
                        body.AutoSizeAxes = Axes.Y;
                        body.FadeIn(140, Easing.OutQuint);
                    }
                    else
                    {
                        body.FadeOut(80, Easing.OutQuint);
                        body.AutoSizeAxes = Axes.None;
                        body.Height = 0;
                    }
                }
            }

            public SmartMixAxisRow(LocalisableString caption, IconUsage icon, Color4 accentColour, BindableNumber<float> axis, Func<float, LocalisableString> formatValue,
                                   LocalisableString hint, OverlayColourProvider overlayColourProvider)
            {
                RelativeSizeAxes = Axes.X;
                AutoSizeAxes = Axes.Y;

                this.axis = axis;
                this.formatValue = formatValue;

                header = new SmartMixAxisHeader(overlayColourProvider, accentColour)
                {
                    Action = () => HeaderClicked?.Invoke(),
                    Children = new Drawable[]
                    {
                        new ProjectYomiSpriteText
                        {
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            Margin = new MarginPadding { Left = 26 },
                            Text = caption,
                            Font = AXPlayerApp.DefaultFont.With(size: 15, weight: "SemiBold"),
                            Colour = Color4.White,
                        },
                        valueText = new ProjectYomiSpriteText
                        {
                            Anchor = Anchor.CentreRight,
                            Origin = Anchor.CentreRight,
                            Margin = new MarginPadding { Right = 36 },
                            Font = AXPlayerApp.DefaultFont.With(size: 13),
                            Colour = overlayColourProvider.Content2.Opacity(0.8f),
                        },
                        chevron = new SpriteIcon
                        {
                            Anchor = Anchor.CentreRight,
                            Origin = Anchor.CentreRight,
                            Margin = new MarginPadding { Right = 14 },
                            Size = new Vector2(16),
                            Icon = MaterialSymbols.Filled.ChevronDown,
                            Colour = overlayColourProvider.Content2.Opacity(0.6f),
                        },
                    },
                };

                body = new Container
                {
                    RelativeSizeAxes = Axes.X,
                    Masking = true,
                    Height = 0,
                    Child = new Container
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Padding = new MarginPadding { Top = 4, Bottom = 6, Horizontal = 2 },
                        Child = new FormSliderBar<float>
                        {
                            Caption = string.Empty,
                            HintText = hint,
                            Icon = icon,
                            Current = axis,
                            DisplayAsPercentage = false,
                            LabelFormat = formatValue,
                        },
                    },
                };

                Children = new Drawable[]
                {
                    header,
                    body,
                };

                axis.BindValueChanged(_ => updateValue(), true);
            }

            private void updateValue() => valueText.Text = formatValue(axis.Value);
        }

        /// <summary>
        /// The header of an axis row. It carries the accent bar and fades on hover.
        /// </summary>
        private partial class SmartMixAxisHeader : ClickableContainer
        {
            private readonly Box background;
            private readonly Color4 normalColour;
            private readonly Color4 hoverColour;

            public SmartMixAxisHeader(OverlayColourProvider overlayColourProvider, Color4 accentColour)
            {
                RelativeSizeAxes = Axes.X;
                Height = row_header_height;
                Masking = true;
                CornerRadius = new CornersInfo(10);

                normalColour = overlayColourProvider.Background3.Opacity(0.9f);
                hoverColour = overlayColourProvider.Background2;

                Add(background = new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    Colour = normalColour,
                });

                Add(new Container
                {
                    Anchor = Anchor.CentreLeft,
                    Origin = Anchor.CentreLeft,
                    Margin = new MarginPadding { Left = 12 },
                    Size = new Vector2(3, 18),
                    Masking = true,
                    CornerRadius = new CornersInfo(1.5f),
                    Child = new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                        Colour = accentColour,
                    },
                });
            }

            protected override bool OnHover(HoverEvent e)
            {
                background.FadeColour(hoverColour, 120, Easing.OutQuint);
                return base.OnHover(e);
            }

            protected override void OnHoverLost(HoverLostEvent e)
            {
                background.FadeColour(normalColour, 120, Easing.OutQuint);
                base.OnHoverLost(e);
            }
        }

        /// <summary>
        /// A pill-shaped preset chip. The selected chip is drawn with a light background so it reads as
        /// the active choice.
        /// </summary>
        private partial class SmartMixPresetChip : ClickableContainer
        {
            private readonly Box background;
            private readonly ProjectYomiSpriteText text;
            private readonly Color4 normalBackground;
            private readonly Color4 hoverBackground;
            private readonly Color4 normalForeground;

            private bool selected;
            private bool hovered;

            public bool Selected
            {
                get => selected;
                set
                {
                    if (selected == value)
                        return;

                    selected = value;
                    updateColours();
                }
            }

            public SmartMixPresetChip(LocalisableString label, OverlayColourProvider overlayColourProvider, Action action)
            {
                AutoSizeAxes = Axes.Both;
                Masking = true;
                CornerRadius = new CornersInfo(14);
                Action = action;

                normalBackground = overlayColourProvider.Background3.Opacity(0.9f);
                hoverBackground = overlayColourProvider.Background2;
                normalForeground = overlayColourProvider.Content2.Opacity(0.85f);

                Children = new Drawable[]
                {
                    background = new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                        Colour = normalBackground,
                    },
                    text = new ProjectYomiSpriteText
                    {
                        Text = label,
                        Font = AXPlayerApp.DefaultFont.With(size: 12, weight: "SemiBold"),
                        Colour = normalForeground,
                        Margin = new MarginPadding { Horizontal = 12, Vertical = 6 },
                    },
                };

                updateColours();
            }

            protected override bool OnHover(HoverEvent e)
            {
                hovered = true;
                updateColours();
                return base.OnHover(e);
            }

            protected override void OnHoverLost(HoverLostEvent e)
            {
                hovered = false;
                updateColours();
                base.OnHoverLost(e);
            }

            private void updateColours()
            {
                background.FadeColour(selected ? Color4.White : hovered ? hoverBackground : normalBackground, 120, Easing.OutQuint);
                text.FadeColour(selected ? ProjectYomiColour.Gray(0.1f) : normalForeground, 120, Easing.OutQuint);
            }
        }

        /// <summary>
        /// The save button of the header. It uses a smaller font than the generic material button so it fits
        /// the compact header.
        /// </summary>
        private partial class SmartMixSaveButton : RoundedButton
        {
            protected override ProjectYomiTextFlowContainer CreateText() => new ProjectYomiTextFlowContainer(text => text.Font = AXPlayerApp.DefaultFont.With(size: 14, weight: "Bold"))
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                RelativeSizeAxes = Axes.Both,
                Depth = -1,
            };
        }

        private static string formatFrequency(double frequency)
        {
            if (frequency >= 1000)
                return $"{(frequency / 1000).ToString("0.#", CultureInfo.InvariantCulture)} kHz";

            return $"{frequency.ToString("0", CultureInfo.InvariantCulture)} Hz";
        }
    }
}
