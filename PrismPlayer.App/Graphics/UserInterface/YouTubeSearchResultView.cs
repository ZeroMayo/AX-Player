// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Google.Apis.YouTube.v3.Data;
using Humanizer;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Configuration;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.Textures;
using osu.Framework.Input.Events;
using osu.Framework.Localisation;
using osu.Framework.Logging;
using osuTK;
using osuTK.Graphics;
using PrismPlayer.App.Config;
using PrismPlayer.App.Extensions;
using PrismPlayer.App.Graphics.Sprites;
using PrismPlayer.App.Localisation;
using PrismPlayer.App.Online;

namespace PrismPlayer.App.Graphics.UserInterface
{
    public partial class YouTubeSearchResultView : ProjectYomiClickableContainer
    {
        private Container thumbnailContainer = null!;
        private Sprite thumbnail = null!;
        private ProjectYomiTextFlowContainer videoNameText = null!;
        private string? titleOverride;
        private TruncatingSpriteText channelNameText = null!;
        public Action<YouTubeSearchResultView> ClickEvent = null!;
        private ProjectYomiSpriteText viewsText = null!;

        private Box bgLayer = null!;

        [Resolved]
        private YouTubeAPI api { get; set; } = null!;

        [Resolved]
        private PrismPlayerAppBase app { get; set; } = null!;

        [Resolved]
        private FrameworkConfigManager frameworkConfig { get; set; } = null!;

        [Resolved]
        private AXPlayerConfigManager appConfig { get; set; } = null!;

        private Bindable<Localisation.Language> uiLanguage;

        public YouTubeSearchResultView()
            : base(HoverSampleSet.Default)
        {
            Height = 110;
        }

        [Resolved]
        private TextureStore textureStore { get; set; } = null!;

        /// <summary>
        /// The thumbnail of this result, used as the shared element when the result expands into the player.
        /// </summary>
        public Drawable Thumbnail => thumbnailContainer;

        /// <summary>
        /// The texture currently displayed by <see cref="Thumbnail"/>, or <c>null</c> while it is still loading.
        /// </summary>
        public Texture? ThumbnailTexture => thumbnail.Texture;

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider overlayColourProvider)
        {
            uiLanguage = app.CurrentLanguage.GetBoundCopy();

            CornerRadius = PrismPlayerApp.UI_CORNER_RADIUS;
            Masking = true;
            base.Content.AddRange(new Drawable[]
            {
                bgLayer = new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    Colour = overlayColourProvider.Background4,
                    Alpha = 0.7f,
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
                        thumbnailContainer = new Container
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
                                    FillMode = FillMode.Fill,
                                },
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
                                Right = 5,
                            },
                            Children = new Drawable[]
                            {
                                videoNameText = new ProjectYomiTextFlowContainer(f => f.Font = PrismPlayerApp.DefaultFont.With(size: 17, weight: "ExtraBold"))
                                {
                                    RelativeSizeAxes = Axes.X,
                                    Colour = overlayColourProvider.Content2,
                                },
                                channelNameText = new TruncatingSpriteText
                                {
                                    RelativeSizeAxes = Axes.X,
                                    Position = new Vector2(0, 17),
                                    Font = PrismPlayerApp.DefaultFont.With(size: 13, weight: "Regular"),
                                    Colour = overlayColourProvider.Background1,
                                },
                                viewsText = new TruncatingSpriteText
                                {
                                    RelativeSizeAxes = Axes.X,
                                    Position = new Vector2(0, (17 + 13)),
                                    Font = PrismPlayerApp.DefaultFont.With(size: 13, weight: "Regular"),
                                    Colour = overlayColourProvider.Background1,
                                },
                            }
                        },
                    }
                },
                loading = new AXPlayerLoadingLayer(true, false, false)
            });
        }

        public SearchResult Data = null!;

        protected override void LoadComplete()
        {
            base.LoadComplete();
            Schedule(() => loading.Show());
        }

        public async Task GetThumbnail(string url, CancellationToken cancellationToken = default)
        {
            Texture north = await textureStore.GetAsync(url, cancellationToken);
            Schedule(() => { thumbnail.Texture = north; });
            Schedule(() => loading.Hide());
        }

        private AXPlayerLoadingSpinner loading = null!;

        protected override bool OnHover(HoverEvent e)
        {
            Hover.FadeTo(0.1f, 500, Easing.OutQuint);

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

        protected override void OnHoverLost(HoverLostEvent e)
        {
            base.OnHoverLost(e);

            Hover.FadeOut(500, Easing.OutQuint);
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


        public Action<YouTubeSearchResultView>? ClickAction { get; set; }

        /// <summary>
        /// The title of a result: the one DeArrow resolved for it (a community submission or the formatted
        /// original title), or YouTube's own title when DeArrow had nothing to show.
        /// </summary>
        public static string GetDisplayTitle(string originalTitle, string? deArrowTitle)
            => string.IsNullOrWhiteSpace(deArrowTitle) ? originalTitle : deArrowTitle;

        protected override bool OnClick(ClickEvent e)
        {
            if (!IsHovered)
                Hover.FadeOutFromOne(1600);

            Hover.FlashColour(FlashColour, 800, Easing.OutQuint);
            trigger();

            return base.OnClick(e);
        }

        public void UpdateData()
        {
            uiLanguage.UnbindEvents();
            titleOverride = null;
            Task.Run(async () =>
            {
                try
                {
                    string? communityThumbnailUrl = null;

                    if (Data.Id.Kind == "youtube#video")
                    {
                        DateTimeOffset? dateTime = Data.Snippet.PublishedAtDateTimeOffset;
                        DateTime now = DateTime.Now;
                        Channel channelData = api.GetChannel(Data.Snippet.ChannelId);
                        Video videoData = api.GetVideo(Data.Id.VideoId);

                        // The lookup is shared with the player and with the other rows, so a video that is about
                        // to be played is not requested twice.
                        DeArrowBranding deArrowBranding = await api.DeArrowBranding.GetBrandingAsync(Data.Id.VideoId, videoData.Snippet.Title).ConfigureAwait(false);
                        titleOverride = deArrowBranding.DisplaysTitle ? deArrowBranding.Title : null;
                        communityThumbnailUrl = deArrowBranding.ThumbnailUrl;

                        // The text is built here, where a throw is still caught: a search result may arrive
                        // without a publish date or a view counter, and an exception on the update thread
                        // ends the game instead.
                        LocalisableString metadataText = AXPlayerStrings.VideoMetadataDescWithoutChannelName(
                            videoData.Statistics.ViewCount.toFormattedCount(),
                            dateTime.toRelativeDate(now));

                        Schedule(() =>
                        {
                            Schedule(() =>
                            {
                                channelNameText.Text = api.GetLocalizedChannelTitle(channelData, true);
                                videoNameText.Text = GetDisplayTitle(api.GetLocalizedVideoTitle(videoData), titleOverride);
                                viewsText.Text = metadataText;
                            });

                            uiLanguage.BindValueChanged(locale =>
                            {
                                Schedule(() =>
                                {
                                    channelNameText.Text = api.GetLocalizedChannelTitle(channelData, true);
                                    videoNameText.Text = GetDisplayTitle(api.GetLocalizedVideoTitle(videoData), titleOverride);
                                    viewsText.Text = metadataText;
                                });
                            });
                        });
                    }
                    else if (Data.Id.Kind == "youtube#playlist")
                    {
                        DateTimeOffset? dateTime = Data.Snippet.PublishedAtDateTimeOffset;
                        DateTime now = DateTime.Now;
                        Playlist playlistData = api.GetPlaylistInfo(Data.Id.PlaylistId);
                        Channel channelData = api.GetChannel(playlistData.Snippet.ChannelId);

                        Schedule(() =>
                        {
                            Schedule(() =>
                            {
                                channelNameText.Text = api.GetLocalizedChannelTitle(channelData, true);
                                videoNameText.Text = playlistData.Snippet.Title;
                                viewsText.Text = string.Empty;
                            });

                            uiLanguage.BindValueChanged(locale =>
                            {
                                Schedule(() =>
                                {
                                    channelNameText.Text = api.GetLocalizedChannelTitle(channelData, true);
                                    videoNameText.Text = playlistData.Snippet.Title;
                                    viewsText.Text = string.Empty;
                                });
                            });
                        });
                    }

                    string originalThumbnailUrl = Data.Snippet.Thumbnails.High.Url;
                    string thumbnailUrl = communityThumbnailUrl ?? originalThumbnailUrl;

                    try
                    {
                        await GetThumbnail(thumbnailUrl);
                    }
                    catch when (!string.Equals(thumbnailUrl, originalThumbnailUrl, StringComparison.Ordinal))
                    {
                        await GetThumbnail(originalThumbnailUrl);
                    }
                }
                catch (Exception exception)
                {
                    // A result that could not be completed is hidden, but a failure of the DeArrow lookup must
                    // not take the result away (the lookup itself falls back to YouTube's data).
                    Logger.Error(exception, $@"Failed to display the search result: {exception}");
                    Schedule(Hide);
                }
            });
        }
    }
}
