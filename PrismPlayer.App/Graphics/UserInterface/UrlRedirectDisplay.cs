// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using PrismPlayer.App.Config;
using PrismPlayer.App.Extensions;
using PrismPlayer.App.Localisation;
using PrismPlayer.App.Online;
using PrismPlayer.App.Overlays;
using PrismPlayer.App.Utils;
using Google.Apis.YouTube.v3.Data;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Input.Events;
using osu.Framework.Logging;
using osu.Framework.Platform;
using osuTK.Graphics;
using PaletteNet;
using SixLabors.ImageSharp.PixelFormats;
using Veldrid.MetalBindings;
using YoutubeExplode.Playlists;
using YoutubeExplode.Videos;
using static PrismPlayer.App.Graphics.UserInterfaceV2.SettingsNote;

namespace PrismPlayer.App.Graphics.UserInterface
{
    public partial class UrlRedirectDisplay : ProjectYomiClickableContainer, IHasLineBaseHeight, IHasContextMenu
    {
        private string url;

        private ProjectYomiTextFlowContainer textFlow;

        private string displayName;
        private IconUsage icon;

        public UrlRedirectDisplay(string url)
            : base(HoverSampleSet.Button)
        {
            Anchor = Anchor.CentreLeft;
            Origin = Anchor.CentreLeft;
            this.url = url;
            displayName = url;
            icon = MaterialSymbols.Filled.Globe;
            Enabled.Value = true;
            Masking = true;
            TooltipText = url;
        }

        private Bindable<Localisation.Language> uiLanguage = null!;
        private Bindable<UsernameDisplayMode> usernameDisplayMode = null!;

        [Resolved]
        private AXPlayerConfigManager appConfig { get; set; } = null!;
        protected Box Hover, bg;

        [BackgroundDependencyLoader]
        private async Task load(OverlayColourProvider overlayColourProvider)
        {
            uiLanguage = app.CurrentLanguage.GetBoundCopy();
            usernameDisplayMode = appConfig.GetBindable<UsernameDisplayMode>(AXPlayerSetting.UsernameDisplayMode);
            AutoSizeAxes = Axes.Both;

            AddRangeInternal(new Drawable[]
            {
                new CircularContainer
                {
                    AutoSizeAxes = Axes.Both,
                    Masking = true,
                    Children = new Drawable[]
                    {
                        bg = new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = overlayColourProvider.Background2,
                        },
                        textFlow = new ProjectYomiTextFlowContainer(f =>
                        {
                            f.Font = PrismPlayerApp.DefaultFont.With(size: 13.5f, weight: "Bold");
                        })
                        {
                            AutoSizeAxes = Axes.Both,
                            Margin = new MarginPadding(4),
                            Colour = overlayColourProvider.Light1,
                        },
                        Hover = new Box
                        {
                            Alpha = 0,
                            Anchor = Anchor.Centre,
                            Origin = Anchor.Centre,
                            RelativeSizeAxes = Axes.Both,
                            Colour = Color4.White,
                            Blending = BlendingParameters.Additive,
                            Depth = float.MinValue
                        },
                    }
                }
            });

            icon = MaterialSymbols.Filled.Sync;
            displayName = "Loading...";
            refreshTextFlow();

#pragma warning disable CS4014 // 이 호출을 대기하지 않으므로 호출이 완료되기 전에 현재 메서드가 계속 실행됩니다.
            Task.Run(async () =>
            {
                if (AXPlayerDescriptionParser.IsYouTubeVideo(url))
                {
                    icon = FontAwesomeBrands.Youtube;

                    string videoId = VideoId.Parse(url);
                    Google.Apis.YouTube.v3.Data.Video video = api.GetVideo(videoId);

                    displayName = api.GetLocalizedVideoTitle(video);
                    Schedule(() => refreshTextFlow());
                    GetPalette(video);

                    uiLanguage.BindValueChanged(locale =>
                    {
                        Schedule(() =>
                        {
                            displayName = api.GetLocalizedVideoTitle(video);
                            refreshTextFlow();
                        });
                    });
                }
                else if (AXPlayerDescriptionParser.IsYouTubePlaylist(url))
                {
                    icon = FontAwesomeBrands.Youtube;

                    string playlistId = PlaylistId.Parse(url);
                    Google.Apis.YouTube.v3.Data.Playlist playlist = api.GetPlaylistInfo(playlistId);

                    displayName = playlist.Snippet.Title;
                    Schedule(() => refreshTextFlow());
                    GetPalette(playlist);
                }
                else if (!string.IsNullOrEmpty(AXPlayerDescriptionParser.GetYouTubeChannelHandle(url)))
                {
                    icon = FontAwesomeBrands.Youtube;

                    string channelID = api.GetChannelIDViaHandle(AXPlayerDescriptionParser.GetYouTubeChannelHandle(url));
                    Google.Apis.YouTube.v3.Data.Channel channel = api.GetChannel(channelID);

                    displayName = api.GetLocalizedChannelTitle(channel);
                    Schedule(() => refreshTextFlow());
                    GetPalette(channel);

                    uiLanguage.BindValueChanged(locale =>
                    {
                        Schedule(() =>
                        {
                            displayName = api.GetLocalizedChannelTitle(channel);
                            refreshTextFlow();
                        });
                    });

                    usernameDisplayMode.BindValueChanged(locale =>
                    {
                        Schedule(() =>
                        {
                            displayName = api.GetLocalizedChannelTitle(channel);
                            refreshTextFlow();
                        });
                    });
                }
                else if (AXPlayerDescriptionParser.IsYouTubeChannel(url))
                {
                    icon = FontAwesomeBrands.Youtube;

                    string channelId = url.Replace("https://www.youtube.com/channel/", string.Empty);
                    Google.Apis.YouTube.v3.Data.Channel channel = api.GetChannel(channelId);

                    displayName = api.GetLocalizedChannelTitle(channel);
                    Schedule(() => refreshTextFlow());
                    GetPalette(channel);

                    uiLanguage.BindValueChanged(locale =>
                    {
                        Schedule(() =>
                        {
                            displayName = api.GetLocalizedChannelTitle(channel);
                            refreshTextFlow();
                        });
                    });

                    usernameDisplayMode.BindValueChanged(locale =>
                    {
                        Schedule(() =>
                        {
                            displayName = api.GetLocalizedChannelTitle(channel);
                            refreshTextFlow();
                        });
                    });
                }
                else if (AXPlayerDescriptionParser.IsDiscord(url))
                {
                    displayName = url;
                    icon = FontAwesomeBrands.Discord;
                    Schedule(() => refreshTextFlow());
                }
                else if (AXPlayerDescriptionParser.IsTwitch(url))
                {
                    displayName = url;
                    icon = FontAwesomeBrands.Twitch;
                    Schedule(() => refreshTextFlow());
                }
                else if (AXPlayerDescriptionParser.IsInstagram(url))
                {
                    displayName = url;
                    icon = FontAwesomeBrands.Instagram;
                    Schedule(() => refreshTextFlow());
                }
                else if (AXPlayerDescriptionParser.IsTwitter(url))
                {
                    displayName = url;
                    icon = FontAwesomeBrands.Twitter;
                    Schedule(() => refreshTextFlow());
                }
                else
                {
                    displayName = url;
                    icon = MaterialSymbols.Filled.Globe;
                    Schedule(() => refreshTextFlow());
                }
            });
#pragma warning restore CS4014 // 이 호출을 대기하지 않으므로 호출이 완료되기 전에 현재 메서드가 계속 실행됩니다.
        }

        public void GetPalette(Channel channel)
        {
            Task.Run(async () =>
            {
                try
                {
                    const string key_suffix = "-UrlRedirectDisplay";

                    byte[] imageBytes = await MediaThumbnailCache.GetThumbnailAsync(MediaCacheKind.ChannelThumbnail, $"{channel.Id}{key_suffix}", channel.Snippet.Thumbnails.High.Url);

                    SixLabors.ImageSharp.Image<Rgba32> bitmap = SixLabors.ImageSharp.Image.Load<Rgba32>(imageBytes);

                    IBitmapHelper bitmapHelper = new BitmapHelper(bitmap);
                    PaletteBuilder paletteBuilder = new PaletteBuilder();
                    Palette palette = paletteBuilder.Generate(bitmapHelper);
#pragma warning disable CS8602 // null 가능 참조에 대한 역참조입니다.
                    int? rgbColor = palette.MutedSwatch.Rgb;
#pragma warning restore CS8602 // null 가능 참조에 대한 역참조입니다.
                    int? rgbTextColor = palette.MutedSwatch.TitleTextColor;

                    if (rgbColor != null && rgbTextColor != null)
                    {
                        Color4 bgColor = Color.FromArgb((int)rgbColor);
                        Color4 textColor = Color.FromArgb((int)rgbTextColor);

                        bg.Colour = ColourInfo.GradientHorizontal(bgColor, bgColor.Darken(1f));
                        textFlow.Colour = Color4.White;
                    }
                }
                catch (Exception e)
                {
                    Logger.Error(e, e.GetDescription());
                }
            });
        }

        public void GetPalette(Google.Apis.YouTube.v3.Data.Video video)
        {
            Task.Run(async () =>
            {
                try
                {
                    const string key_suffix = "-UrlRedirectDisplay";

                    byte[] imageBytes = await MediaThumbnailCache.GetThumbnailAsync(MediaCacheKind.ChannelThumbnail, $"{video.Id}{key_suffix}", video.Snippet.Thumbnails.High.Url);

                    SixLabors.ImageSharp.Image<Rgba32> bitmap = SixLabors.ImageSharp.Image.Load<Rgba32>(imageBytes);

                    IBitmapHelper bitmapHelper = new BitmapHelper(bitmap);
                    PaletteBuilder paletteBuilder = new PaletteBuilder();
                    Palette palette = paletteBuilder.Generate(bitmapHelper);
#pragma warning disable CS8602 // null 가능 참조에 대한 역참조입니다.
                    int? rgbColor = palette.MutedSwatch.Rgb;
#pragma warning restore CS8602 // null 가능 참조에 대한 역참조입니다.
                    int? rgbTextColor = palette.MutedSwatch.TitleTextColor;

                    if (rgbColor != null && rgbTextColor != null)
                    {
                        Color4 bgColor = Color.FromArgb((int)rgbColor);
                        Color4 textColor = Color.FromArgb((int)rgbTextColor);

                        bg.Colour = ColourInfo.GradientHorizontal(bgColor, bgColor.Darken(1f));
                        textFlow.Colour = Color4.White;
                    }
                }
                catch (Exception e)
                {
                    Logger.Error(e, e.GetDescription());
                }
            });
        }

        public void GetPalette(Google.Apis.YouTube.v3.Data.Playlist playlist)
        {
            Task.Run(async () =>
            {
                try
                {
                    const string key_suffix = "-UrlRedirectDisplay";

                    byte[] imageBytes = await MediaThumbnailCache.GetThumbnailAsync(MediaCacheKind.ChannelThumbnail, $"{playlist.Id}{key_suffix}", playlist.bestThumbnailUrl());

                    SixLabors.ImageSharp.Image<Rgba32> bitmap = SixLabors.ImageSharp.Image.Load<Rgba32>(imageBytes);

                    IBitmapHelper bitmapHelper = new BitmapHelper(bitmap);
                    PaletteBuilder paletteBuilder = new PaletteBuilder();
                    Palette palette = paletteBuilder.Generate(bitmapHelper);
#pragma warning disable CS8602 // null 가능 참조에 대한 역참조입니다.
                    int? rgbColor = palette.MutedSwatch.Rgb;
#pragma warning restore CS8602 // null 가능 참조에 대한 역참조입니다.
                    int? rgbTextColor = palette.MutedSwatch.TitleTextColor;

                    if (rgbColor != null && rgbTextColor != null)
                    {
                        Color4 bgColor = Color.FromArgb((int)rgbColor);
                        Color4 textColor = Color.FromArgb((int)rgbTextColor);

                        bg.Colour = ColourInfo.GradientHorizontal(bgColor, bgColor.Darken(1f));
                        textFlow.Colour = Color4.White;
                    }
                }
                catch (Exception e)
                {
                    Logger.Error(e, e.GetDescription());
                }
            });
        }

        [Resolved]
        private GameHost host { get; set; }

        [Resolved]
        private YouTubeAPI api { get; set; }

        [Resolved]
        private PrismPlayerAppBase app { get; set; }

        protected virtual float HoverLayerFinalAlpha => 0.1f;

        protected override bool OnHover(HoverEvent e)
        {
            if (Enabled.Value)
            {
                Hover.FadeTo(0.2f, 40, Easing.OutQuint)
                     .Then()
                     .FadeTo(HoverLayerFinalAlpha, 800, Easing.OutQuint);
            }

            return base.OnHover(e);
        }

        protected override void OnHoverLost(HoverLostEvent e)
        {
            base.OnHoverLost(e);

            Hover.FadeOut(800, Easing.OutQuint);
        }

        private void refreshTextFlow()
        {
            textFlow.Text = string.Empty;

            textFlow.AddArbitraryDrawable(new Icon()
            {
                Icon = icon,
                Margin = new MarginPadding()
                {
                    Right = 4
                },
                Size = new osuTK.Vector2(11f, 11f),
            });
            textFlow.AddText("/  " + displayName);
        }

        protected override bool OnClick(ClickEvent e)
        {
            if (AXPlayerDescriptionParser.IsYouTubeVideo(url))
                app.AppMessageHandler.SelectVideo(url);
            else if (AXPlayerDescriptionParser.IsYouTubePlaylist(url))
                app.AppMessageHandler.SelectPlaylist(url);
            else
                host.OpenUrlExternally(url);

            return base.OnClick(e);
        }

        public float LineBaseHeight => 15.5f;

        [Resolved]
        private Clipboard clipboard { get; set; }

        [Resolved]
        private NewToastOverlay toastOverlay { get; set; }

        private partial class Icon : SpriteIcon, IHasLineBaseHeight
        {
            public float LineBaseHeight => 10f;
        }

        MenuItem[] IHasContextMenu.ContextMenuItems
        {
            get
            {
                List<MenuItem> items = new List<MenuItem>();

                items.Add(new ProjectYomiMenuItem(AXPlayerStrings.OpenInExternalBrowser, () =>
                {
                    host.OpenUrlExternally(url);
                }));

                items.Add(new ProjectYomiMenuItem(AXPlayerStrings.Copy, () =>
                {
                    clipboard.SetText(url);

                    Schedule(() =>
                    {
                        toastOverlay.ShowToast(AXPlayerStrings.CopiedToClipboard);
                    });
                }));

                return items.ToArray();
            }
        }
    }
}
