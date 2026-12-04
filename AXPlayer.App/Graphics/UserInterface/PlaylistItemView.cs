// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Google.Apis.YouTube.v3.Data;
using Humanizer;
using AXPlayer.App.Audio;
using AXPlayer.App.Config;
using AXPlayer.App.Extensions;
using AXPlayer.App.Graphics.Sprites;
using AXPlayer.App.Localisation;
using AXPlayer.App.Online;
using AXPlayer.App.Utils;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Configuration;
using osu.Framework.Extensions;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.Textures;
using osu.Framework.Input.Events;
using osu.Framework.Localisation;
using osu.Framework.Logging;
using osuTK;
using osuTK.Graphics;
using PaletteNet;
using SixLabors.ImageSharp.PixelFormats;
using YoutubeExplode.Videos.ClosedCaptions;

namespace AXPlayer.App.Graphics.UserInterface
{
    public partial class PlaylistItemView : ProjectYomiClickableContainer
    {
        private Sprite thumbnail = null!;
        private TruncatingSpriteText videoNameText = null!;
        private TruncatingSpriteText channelNameText = null!;
        public Action<PlaylistItemView> ClickEvent = null!;

        /// <summary>
        /// The action invoked by the Smart Mix edit button of this row.
        /// </summary>
        public Action<PlaylistItemView>? EditAction;
        private ProjectYomiSpriteText viewsText = null!;
        private ProjectYomiSpriteText indexText = null!;

        private Box bgLayer = null!;
        private IconButton smartMixEditButton = null!;

        private Box smartMixTint = null!;
        private Container smartMixStrip = null!;
        private TruncatingSpriteText smartMixPresetText = null!;

        private bool smartMixActive;
        private Color4 defaultNameColour;
        private Color4 defaultSecondaryColour;
        private Color4? paletteNameColour;
        private Color4? paletteSecondaryColour;

        private const float smart_mix_strip_height = 26;

        private static readonly Color4 smart_mix_a_colour = Color4Extensions.FromHex("b9f29c");
        private static readonly Color4 smart_mix_b_colour = Color4Extensions.FromHex("f67f99");

        /// <summary>
        /// Whether another playlist item follows this one. The Smart Mix link strip, which carries the
        /// preset of the transition leaving this video, is only shown when it does.
        /// </summary>
        public bool HasNextItem { get; set; } = true;

        /// <summary>
        /// Whether the Smart Mix styling of this row is currently applied.
        /// </summary>
        public bool SmartMixActive => smartMixActive;

        /// <summary>
        /// Whether the Smart Mix link strip and its preset are currently laid out.
        /// </summary>
        public bool SmartMixVisualReady => smartMixTint != null;

        /// <summary>
        /// Whether the Smart Mix link strip is currently shown.
        /// </summary>
        public bool SmartMixStripVisible => smartMixStrip is { Alpha: > 0 };

        /// <summary>
        /// The localised name of the preset that matches the profile of this video.
        /// </summary>
        public LocalisableString SmartMixPresetLabel => smartMixPresetText.Text;

        [Resolved]
        private YouTubeAPI api { get; set; } = null!;

        [Resolved]
        private AXPlayerAppBase app { get; set; } = null!;

        [Resolved]
        private FrameworkConfigManager frameworkConfig { get; set; } = null!;

        [Resolved]
        private AXPlayerConfigManager appConfig { get; set; } = null!;

        [Resolved]
        private SmartMixConfigManager smartMixConfig { get; set; } = null!;

        private Bindable<Localisation.Language> uiLanguage;

        public int Index;

        public PlaylistItemView(int index)
            : base(HoverSampleSet.Default)
        {
            this.Index = index;
            Height = 110;
        }

        [Resolved]
        private TextureStore textureStore { get; set; } = null!;

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider? overlayColourProvider, ProjectYomiColour colour)
        {
            uiLanguage = app.CurrentLanguage.GetBoundCopy();

            BorderColour = overlayColourProvider?.Highlight1 ?? colour.Yellow;
            CornerRadius = AXPlayerApp.UI_CORNER_RADIUS;
            Masking = true;

#pragma warning disable CS8602 // null-argument dereference.
            base.Content.AddRange(new Drawable[]
            {
                bgLayer = new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    Colour = overlayColourProvider.Background4,
                    Alpha = 0.7f,
                },
                smartMixTint = new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    Alpha = 0,
                },
                Hover = new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    Colour = Color4.White,
                    Blending = BlendingParameters.Additive,
                    Alpha = 0,
                },
                new Container {
                    RelativeSizeAxes = Axes.Both,
                    Padding = new MarginPadding(7),
                    Children = new Drawable[]
                    {
                        new Container
                        {
                            Width = 190,
                            Height = 96,
                            Masking = true,
                            CornerRadius = 12,
                            Children = new Drawable[] {
                                new Box
                                {
                                    RelativeSizeAxes = Axes.Both,
                                    Colour = Color4.Black,
                                },
                                thumbnail = new Sprite
                                {
                                    Size = new Vector2(1, 1.5f),
                                    Origin = Anchor.Centre,
                                    Anchor = Anchor.Centre,
                                    RelativeSizeAxes = Axes.Both,
                                    FillMode = FillMode.Stretch,
                                },
                                new Box
                                {
                                    RelativeSizeAxes = Axes.X,
                                    Colour = ColourInfo.GradientVertical(Color4.Black.Opacity(0.75f), Color4.Black.Opacity(0)),
                                    Height = 50,
                                },
                                indexText = new TruncatingSpriteText
                                {
                                    RelativeSizeAxes = Axes.X,
                                    Padding = new MarginPadding(8),
                                    Text = $"#{Index + 1}",
                                    Font = AXPlayerApp.DefaultFont.With(size: 17, weight: "Regular"),
                                    Colour = overlayColourProvider.Content2,
                                },
                                loading = new AXPlayerLoadingLayer(true, false, false)
                            },
                        },
                        new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            Padding = new MarginPadding
                            {
                                Top = 25,
                                Bottom = 5,
                                Left = 200,
                                Right = 44,
                            },
                            Children = new Drawable[]
                            {
                                videoNameText = new TruncatingSpriteText
                                {
                                    RelativeSizeAxes = Axes.X,
                                    Font = AXPlayerApp.DefaultFont.With(size: 17, weight: "Bold"),
                                    Colour = overlayColourProvider.Content2,
                                },
                                channelNameText = new TruncatingSpriteText
                                {
                                    RelativeSizeAxes = Axes.X,
                                    Position = new Vector2(0, 17),
                                    Font = AXPlayerApp.DefaultFont.With(size: 13, weight: "Regular"),
                                    Colour = overlayColourProvider.Background1,
                                },
                                viewsText = new TruncatingSpriteText
                                {
                                    RelativeSizeAxes = Axes.X,
                                    Position = new Vector2(0, (17 + 13)),
                                    Font = AXPlayerApp.DefaultFont.With(size: 13, weight: "Regular"),
                                    Colour = overlayColourProvider.Background1,
                                },
                            }
                        },
                    },
                },
                smartMixEditButton = new IconButton
                {
                    Enabled = { Value = true },
                    Origin = Anchor.TopRight,
                    Anchor = Anchor.TopRight,
                    Margin = new MarginPadding { Top = 10, Right = 12 },
                    Size = new Vector2(30, 30),
                    Icon = MaterialSymbols.Filled.SlidersH,
                    IconScale = new Vector2(0.75f),
                    Alpha = 0,
                    BackgroundColour = overlayColourProvider.Background2,
                    TooltipText = AXPlayerStrings.SmartMixEdit,
                    Action = () => EditAction?.Invoke(this),
                },
                smartMixStrip = new Container
                {
                    Anchor = Anchor.BottomLeft,
                    Origin = Anchor.BottomLeft,
                    RelativeSizeAxes = Axes.X,
                    Height = smart_mix_strip_height,
                    Alpha = 0,
                    Children = new Drawable[]
                    {
                        new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = overlayColourProvider.Background4,
                        },
                        new ClickableContainer
                        {
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            AutoSizeAxes = Axes.Both,
                            Margin = new MarginPadding { Left = 200 },
                            Masking = true,
                            CornerRadius = new CornersInfo(11),
                            Action = () => EditAction?.Invoke(this),
                            Children = new Drawable[]
                            {
                                new Box
                                {
                                    RelativeSizeAxes = Axes.Both,
                                    Colour = overlayColourProvider.Background2,
                                },
                                new FillFlowContainer
                                {
                                    AutoSizeAxes = Axes.Both,
                                    Direction = FillDirection.Horizontal,
                                    Spacing = new Vector2(5, 0),
                                    Margin = new MarginPadding { Horizontal = 10, Vertical = 4 },
                                    Children = new Drawable[]
                                    {
                                        new Container
                                        {
                                            Size = new Vector2(12, 16),
                                            Children = new Drawable[]
                                            {
                                                new Box
                                                {
                                                    Anchor = Anchor.BottomLeft,
                                                    Origin = Anchor.BottomLeft,
                                                    Width = 2,
                                                    Height = 9,
                                                    Colour = overlayColourProvider.Content2,
                                                },
                                                new Box
                                                {
                                                    Anchor = Anchor.BottomLeft,
                                                    Origin = Anchor.BottomLeft,
                                                    Position = new Vector2(3.33f, 0),
                                                    Width = 2,
                                                    Height = 13,
                                                    Colour = overlayColourProvider.Content2,
                                                },
                                                new Box
                                                {
                                                    Anchor = Anchor.BottomLeft,
                                                    Origin = Anchor.BottomLeft,
                                                    Position = new Vector2(6.66f, 0),
                                                    Width = 2,
                                                    Height = 6,
                                                    Colour = overlayColourProvider.Content2,
                                                },
                                                new Box
                                                {
                                                    Anchor = Anchor.BottomLeft,
                                                    Origin = Anchor.BottomLeft,
                                                    Position = new Vector2(10, 0),
                                                    Width = 2,
                                                    Height = 11,
                                                    Colour = overlayColourProvider.Content2,
                                                },
                                            },
                                        },
                                        smartMixPresetText = new TruncatingSpriteText
                                        {
                                            Anchor = Anchor.CentreLeft,
                                            Origin = Anchor.CentreLeft,
                                            Font = AXPlayerApp.DefaultFont.With(size: 11, weight: "SemiBold"),
                                            Colour = overlayColourProvider.Content2,
                                            Text = string.Empty,
                                        },
                                    },
                                },
                            },
                        },
                    },
                },
            });

            defaultNameColour = overlayColourProvider.Content2;
            defaultSecondaryColour = overlayColourProvider.Background1;

            applySmartMixState();
#pragma warning restore CS8602 // null-argument dereference.
        }

        /// <summary>
        /// Reapplies the Smart Mix styling. Called when the global setting changes and after the profile
        /// of this video was saved from the editor.
        /// </summary>
        public void RefreshSmartMix()
        {
            if (smartMixTint == null)
                return;

            applySmartMixState();
        }

        private void applySmartMixState()
        {
            bool enabled = appConfig.Get<bool>(AXPlayerSetting.SmartMixEnabled);

            smartMixActive = enabled;

            bool showStrip = enabled && HasNextItem;

            smartMixTint.Alpha = enabled ? 0.94f : 0;
            smartMixStrip.Alpha = showStrip ? 1 : 0;
            Height = showStrip ? 110 + smart_mix_strip_height : 110;

            Color4 tint = (Index & 1) == 0 ? smart_mix_a_colour : smart_mix_b_colour;
            smartMixTint.Colour = ColourInfo.GradientHorizontal(tint, tint.Darken(0.12f));

            applyTextColours();
            updateSmartMixPreset();
        }

        private void applyTextColours()
        {
            if (smartMixActive)
            {
                Color4 dark = ProjectYomiColour.Gray(0.1f);

                videoNameText.Colour = dark;
                channelNameText.Colour = dark;
                viewsText.Colour = dark;
                return;
            }

            videoNameText.Colour = paletteNameColour ?? defaultNameColour;
            channelNameText.Colour = paletteSecondaryColour ?? defaultSecondaryColour;
            viewsText.Colour = paletteSecondaryColour ?? defaultSecondaryColour;
        }

        private void updateSmartMixPreset()
        {
            SmartMixPreset preset = SmartMixPresets.Find(smartMixConfig.GetProfile(Data?.Id ?? string.Empty));
            smartMixPresetText.Text = presetName(preset);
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

        public Video Data = null!;

        protected override void LoadComplete()
        {
            base.LoadComplete();
        }

        public async Task GetThumbnail(string url, CancellationToken cancellationToken = default)
        {
            Schedule(() => loading.Show());
            Texture north = await textureStore.GetAsync(Data.Snippet.Thumbnails.High.Url, cancellationToken);
            Schedule(() => { thumbnail.Texture = north; });
            Schedule(() => loading.Hide());
        }

        private AXPlayerLoadingLayer loading = null!;

        protected override bool OnHover(HoverEvent e)
        {
            Hover.FadeTo(0.1f, 500, Easing.OutQuint);
            smartMixEditButton.FadeTo(1, 200, Easing.OutQuint);

            return base.OnHover(e);
        }

        protected override bool OnMouseDown(MouseDownEvent e)
        {
            Content.FadeColour(Color4.Gray, 2000, Easing.OutQuint);
            return base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseUpEvent e)
        {
            Content.FadeColour(Color4.White, 1000, Easing.OutQuint);
            base.OnMouseUp(e);
        }

        public void UpdateState(bool isCurrentItem)
        {
            if (isCurrentItem)
            {
                Schedule(() => { BorderThickness = 3; });
            } else
            {
                Schedule(() => { BorderThickness = 0; });
            }
        }

        protected override void OnHoverLost(HoverLostEvent e)
        {
            base.OnHoverLost(e);

            Hover.FadeOut(500, Easing.OutQuint);
            smartMixEditButton.FadeTo(0, 200, Easing.OutQuint);
        }

        protected Box Hover = null!;

        public Color4 BackgroundColour { get; set; }

        private Color4? flashColour;

        /// <summary>
        /// The colour the background will flash with when this button is clicked.
        /// </summary>
        public Color4 FlashColour
        {
            get => flashColour ?? BackgroundColour;
            set => flashColour = value;
        }

        private void trigger()
        {
            if (Enabled.Value)
                ClickAction?.Invoke(this);
        }

        public Action<PlaylistItemView>? ClickAction { get; set; }

        protected override bool OnClick(ClickEvent e)
        {
            if (!IsHovered)
                Hover.FadeOutFromOne(1600);

            Hover.FlashColour(FlashColour, 800, Easing.OutQuint);
            trigger();

            return base.OnClick(e);
        }

        public void GetPalette()
        {
            Task.Run(async () =>
            {
                try
                {
                    const string key_suffix = "-PlaylistItemView";

                    // The thumbnail is read from the cache whenever possible; only a missing file is downloaded.
                    byte[] imageBytes = await MediaThumbnailCache.GetThumbnailAsync(MediaCacheKind.VideoThumbnail, $"{Data.Id}{key_suffix}", Data.Snippet.Thumbnails.High.Url);

                    SixLabors.ImageSharp.Image<Rgba32> bitmap = SixLabors.ImageSharp.Image.Load<Rgba32>(imageBytes);

                    IBitmapHelper bitmapHelper = new BitmapHelper(bitmap);
                    PaletteBuilder paletteBuilder = new PaletteBuilder();
                    Palette palette = paletteBuilder.Generate(bitmapHelper);
#pragma warning disable CS8602 // null-argument dereference.
                    int? rgbColor = palette.MutedSwatch.Rgb;
#pragma warning restore CS8602 // null-argument dereference.
                    int? rgbTextColor = palette.MutedSwatch.TitleTextColor;

                    if (rgbColor != null && rgbTextColor != null)
                    {
                        Color4 bgColor = Color.FromArgb((int)rgbColor);
                        Color4 textColor = Color.FromArgb((int)rgbTextColor);

                        bgLayer.Alpha = 1;
                        bgLayer.Colour = ColourInfo.GradientHorizontal(bgColor, bgColor.Darken(1f));

                        paletteNameColour = textColor;
                        paletteSecondaryColour = textColor;

                        applyTextColours();
                    }
                }
                catch (Exception e)
                {
                    Logger.Error(e, e.GetDescription());
                }
            });
        }

        public void UpdateData()
        {
            if (smartMixTint != null)
                updateSmartMixPreset();

            uiLanguage.UnbindEvents();
            Task.Run(async () =>
            {
                try
                {
                    DateTimeOffset? dateTime = Data.Snippet.PublishedAtDateTimeOffset;
                    DateTime now = DateTime.Now;
                    Channel channelData = api.GetChannel(Data.Snippet.ChannelId);
                    Video videoData = api.GetVideo(Data.Id);

                    Schedule(() =>
                    {
                        GetPalette();

                        Schedule(() =>
                        {
                            channelNameText.Text = api.GetLocalizedChannelTitle(channelData);
                            videoNameText.Text = api.GetLocalizedVideoTitle(videoData);
                            viewsText.Text = AXPlayerStrings.VideoMetadataDescWithoutChannelName(videoData.Statistics.ViewCount.toFormattedCount(), dateTime.toRelativeDate(now));
                        });

                        uiLanguage.BindValueChanged(locale =>
                        {
                            Schedule(() =>
                            {
                                channelNameText.Text = api.GetLocalizedChannelTitle(channelData);
                                videoNameText.Text = api.GetLocalizedVideoTitle(videoData);
                                viewsText.Text = AXPlayerStrings.VideoMetadataDescWithoutChannelName(videoData.Statistics.ViewCount.toFormattedCount(), dateTime.toRelativeDate(now));
                            });
                        });
                    });

                    await GetThumbnail(Data.Snippet.Thumbnails.High.Url);
                }
                catch
                {
                    Hide();
                }
            });
        }
    }
}
