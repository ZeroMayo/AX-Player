// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml;
using PrismPlayer.App.Config;
using PrismPlayer.App.Extensions;
using PrismPlayer.App.Graphics;
using PrismPlayer.App.Graphics.Containers;
using PrismPlayer.App.Graphics.UserInterface;
using PrismPlayer.App.Graphics.UserInterfaceV2;
using PrismPlayer.App.Localisation;
using PrismPlayer.App.Online;
using PrismPlayer.App.Utils;
using Google.Apis.YouTube.v3;
using Google.Apis.YouTube.v3.Data;
using Humanizer;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Logging;
using osu.Framework.Threading;
using osuTK.Graphics;
using PaletteNet;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using static Google.Apis.YouTube.v3.CommentThreadsResource.ListRequest;
using Container = osu.Framework.Graphics.Containers.Container;

namespace PrismPlayer.App.Screens
{
    public partial class MainAppView
    {
        private RoundedIconButton viewMoreComments;
        private Container viewMoreCommentsContainer;

        private async Task updateComments(string videoId, string pageToken = "")
        {
            if (commentsDisabled)
            {
                Schedule(() =>
                {
                    quickCommentOpenButton.TooltipText = AXPlayerStrings.Comments(AXPlayerStrings.DisabledByUploader);
                    commentCount.Text = AXPlayerStrings.DisabledByUploader;
                    commentsContainerTitle.Text = AXPlayerStrings.Comments(AXPlayerStrings.DisabledByUploader);
                    commentsEmpty.Show();
                });
                return;
            }

            OrderEnum orderEnum = commentsSort.Value == CommentsSortCriteria.Top ? OrderEnum.Relevance : OrderEnum.Time;
            CommentThreadListResponse commentThreadListResponse;

            try
            {
                commentThreadListResponse = await api.GetCommentThreadAsync(videoId, pageToken, orderEnum);
            }
            catch (Exception e)
            {
                Logger.Error(e, e.GetDescription());
                Schedule(() => commentsEmpty.Show());
                return;
            }

            Schedule(() =>
            {
                if (string.IsNullOrEmpty(pageToken))
                {
                    foreach (var item in commentContainer.Children)
                        item.Expire();
                }

                quickCommentOpenButton.TooltipText = AXPlayerStrings.Comments(videoData.Statistics.CommentCount != null ? Convert.ToInt32(videoData.Statistics.CommentCount).ToStandardFormattedString(0) : AXPlayerStrings.DisabledByUploader);
                commentCount.Text = videoData.Statistics.CommentCount != null ? Convert.ToDouble(videoData.Statistics.CommentCount).ToMetric(decimals: 2) : AXPlayerStrings.DisabledByUploader;
                commentsContainerTitle.Text = AXPlayerStrings.Comments(videoData.Statistics.CommentCount != null ? Convert.ToInt32(videoData.Statistics.CommentCount).ToStandardFormattedString(0) : AXPlayerStrings.DisabledByUploader);
                currentCommentsNextPageToken = commentThreadListResponse.NextPageToken;

                if (!string.IsNullOrEmpty(commentThreadListResponse.NextPageToken))
                {
                    viewMoreComments = new RoundedIconButton(MaterialSymbols.Filled.ArrowDown)
                    {
                        Width = 250,
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        Text = AXPlayerStrings.ViewMoreComments,
                        Action = () =>
                        {
                            viewMoreCommentsContainer.Expire();
                            updateComments(videoId, currentCommentsNextPageToken).FireAndForget();
                        }
                    };

                    viewMoreCommentsContainer = new Container
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Children = new Drawable[]
                        {
                            viewMoreComments,
                        }
                    };
                }

                if (string.IsNullOrEmpty(pageToken))
                {
                    commentContainer.Add(new CircularContainer
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Masking = true,
                        Children = new Drawable[]
                        {
                            new Box
                            {
                                RelativeSizeAxes = Axes.Both,
                                Colour = overlayColourProvider1.Background4,
                                Alpha = 0.7f,
                            },
                            new Container
                            {
                                RelativeSizeAxes = Axes.X,
                                AutoSizeAxes = Axes.Y,
                                Padding = new MarginPadding(8),
                                Child = new ProjectYomiTextFlowContainer(font => font.Font = PrismPlayerApp.DefaultFont.With(size: 16))
                                {
                                    RelativeSizeAxes = Axes.X,
                                    AutoSizeAxes = Axes.Y,
                                    TextAnchor = Anchor.Centre,
                                    Text = AXPlayerStrings.RepliesLimited,
                                    Colour = overlayColourProvider1.Content2,
                                }
                            }
                        }
                    });
                }

                foreach (CommentThread item in commentThreadListResponse.Items)
                {
                    commentContainer.Add(new CommentDisplay(item)
                    {
                        RelativeSizeAxes = Axes.X,
                        TimestampClicked = second =>
                        {
                            Logger.Log(second.ToString());
                            hideOverlays();
                            seekTo((second / 60) * 1000);
                        }
                    });

                    if (item.Replies?.Comments == null)
                        continue;

                    foreach (Comment item2 in item.Replies.Comments)
                    {
                        commentContainer.Add(new CommentDisplay(item, item2)
                        {
                            RelativeSizeAxes = Axes.X,
                            TimestampClicked = second =>
                            {
                                Logger.Log(second.ToString());
                                hideOverlays();
                                seekTo((second / 60) * 1000);
                            }
                        });
                    }
                }

                if (!string.IsNullOrEmpty(commentThreadListResponse.NextPageToken))
                    commentContainer.Add(viewMoreCommentsContainer);

                if (commentThreadListResponse.Items.Count > 0)
                    commentsEmpty.Hide();
                else
                    commentsEmpty.Show();
            });
        }

        private bool isVideoLoading;
        private VideosResource.RateRequest.RatingEnum currentVideoLikeOrDislike;

        private void updateRatingButtons(string videoId, bool ratingButtonsEnabled)
        {
            Task.Run(async () =>
            {
                VideosResource.RateRequest.RatingEnum things;
                if (googleOAuth2.SignedIn.Value)
                {
                    things = await api.GetVideoRating(videoId);
                }
                else
                {
                    things = VideosResource.RateRequest.RatingEnum.None;
                }
                currentVideoLikeOrDislike = things;

                switch (things)
                {
                    case VideosResource.RateRequest.RatingEnum.None:
                    {
                        Schedule(() =>
                        {
                            dislikeButtonBackgroundSelected.FadeOut(250, Easing.OutQuint);
                            likeButtonBackgroundSelected.FadeOut(250, Easing.OutQuint);
                            dislikeButton.TransformTo(nameof(CornerRadius), new CornersInfo(PrismPlayerApp.UI_CORNER_RADIUS / 3f, PrismPlayerApp.UI_CORNER_RADIUS / 3f, 16, 16), 250, Easing.OutQuint);
                            likeButton.TransformTo(nameof(CornerRadius), new CornersInfo(16, 16, PrismPlayerApp.UI_CORNER_RADIUS / 3f, PrismPlayerApp.UI_CORNER_RADIUS / 3f), 250, Easing.OutQuint);
                            likeButtonForeground.FadeColour(overlayColourProvider1.Content2, 250, Easing.OutQuint);
                            dislikeButtonForeground.FadeColour(overlayColourProvider1.Content2, 250, Easing.OutQuint);
                            quickLikeButton.SetEnabledValueLeftSide(false);
                            quickLikeButton.IconObject.FadeColour(accentColor, 250, Easing.OutQuint);
                            quickDislikeButton.SetEnabledValueRightSide(false);
                            quickDislikeButton.IconObject.FadeColour(accentColor, 250, Easing.OutQuint);

                            if (ratingButtonsEnabled)
                            {
                                likeButton.ClickAction = async _ =>
                                {
                                    if (!googleOAuth2.SignedIn.Value)
                                        return;

                                    await api.RateVideo(videoId, VideosResource.RateRequest.RatingEnum.Like);
                                    Schedule(() =>
                                    {
                                        refreshLikeDislikeCount(videoId);
                                        updateRatingButtons(videoId, videoData.Statistics.LikeCount != null);
                                    });
                                };

                                dislikeButton.ClickAction = async _ =>
                                {
                                    if (!googleOAuth2.SignedIn.Value)
                                        return;

                                    await api.RateVideo(videoId, VideosResource.RateRequest.RatingEnum.Dislike);
                                    Schedule(() =>
                                    {
                                        refreshLikeDislikeCount(videoId);
                                        updateRatingButtons(videoId, videoData.Statistics.LikeCount != null);
                                    });
                                };

                                quickLikeButton.ClickAction = async _ =>
                                {
                                    if (!googleOAuth2.SignedIn.Value)
                                        return;

                                    await api.RateVideo(videoId, VideosResource.RateRequest.RatingEnum.Like);
                                    Schedule(() =>
                                    {
                                        refreshLikeDislikeCount(videoId);
                                        updateRatingButtons(videoId, videoData.Statistics.LikeCount != null);
                                    });
                                };

                                quickDislikeButton.ClickAction = async _ =>
                                {
                                    if (!googleOAuth2.SignedIn.Value)
                                        return;

                                    await api.RateVideo(videoId, VideosResource.RateRequest.RatingEnum.Dislike);
                                    Schedule(() =>
                                    {
                                        refreshLikeDislikeCount(videoId);
                                        updateRatingButtons(videoId, videoData.Statistics.LikeCount != null);
                                    });
                                };
                            }
                            else
                            {
                                likeButton.ClickAction = async _ =>
                                {
                                };

                                dislikeButton.ClickAction = async _ =>
                                {
                                };

                                quickLikeButton.ClickAction = async _ =>
                                {
                                };

                                quickDislikeButton.ClickAction = async _ =>
                                {
                                };
                            }
                        });
                        break;
                    }
                    case VideosResource.RateRequest.RatingEnum.Like:
                    {
                        Schedule(() =>
                        {
                            dislikeButtonBackgroundSelected.FadeOut(250, Easing.OutQuint);
                            likeButtonBackgroundSelected.FadeIn(250, Easing.OutQuint);
                            dislikeButton.TransformTo(nameof(CornerRadius), new CornersInfo(PrismPlayerApp.UI_CORNER_RADIUS / 3f, PrismPlayerApp.UI_CORNER_RADIUS / 3f, 16, 16), 250, Easing.OutQuint);
                            likeButton.TransformTo(nameof(CornerRadius), new CornersInfo(16f), 250, Easing.OutQuint);
                            likeButtonForeground.FadeColour(overlayColourProvider1.Background4, 250, Easing.OutQuint);
                            dislikeButtonForeground.FadeColour(overlayColourProvider1.Content2, 250, Easing.OutQuint);
                            quickLikeButton.SetEnabledValueLeftSide(true);
                            quickLikeButton.IconObject.FadeColour(bgColor, 250, Easing.OutQuint);
                            quickDislikeButton.SetEnabledValueRightSide(false);
                            quickDislikeButton.IconObject.FadeColour(accentColor, 250, Easing.OutQuint);

                            if (ratingButtonsEnabled)
                            {
                                likeButton.ClickAction = async _ =>
                                {
                                    if (!googleOAuth2.SignedIn.Value)
                                        return;

                                    await api.RateVideo(videoId, VideosResource.RateRequest.RatingEnum.None);
                                    Schedule(() =>
                                    {
                                        refreshLikeDislikeCount(videoId);
                                        updateRatingButtons(videoId, videoData.Statistics.LikeCount != null);
                                    });
                                };

                                dislikeButton.ClickAction = async _ =>
                                {
                                    if (!googleOAuth2.SignedIn.Value)
                                        return;

                                    await api.RateVideo(videoId, VideosResource.RateRequest.RatingEnum.Dislike);
                                    Schedule(() =>
                                    {
                                        refreshLikeDislikeCount(videoId);
                                        updateRatingButtons(videoId, videoData.Statistics.LikeCount != null);
                                    });
                                };

                                quickLikeButton.ClickAction = async _ =>
                                {
                                    if (!googleOAuth2.SignedIn.Value)
                                        return;

                                    await api.RateVideo(videoId, VideosResource.RateRequest.RatingEnum.None);
                                    Schedule(() =>
                                    {
                                        refreshLikeDislikeCount(videoId);
                                        updateRatingButtons(videoId, videoData.Statistics.LikeCount != null);
                                    });
                                };

                                quickDislikeButton.ClickAction = async _ =>
                                {
                                    if (!googleOAuth2.SignedIn.Value)
                                        return;

                                    await api.RateVideo(videoId, VideosResource.RateRequest.RatingEnum.Dislike);
                                    Schedule(() =>
                                    {
                                        refreshLikeDislikeCount(videoId);
                                        updateRatingButtons(videoId, videoData.Statistics.LikeCount != null);
                                    });
                                };
                            }
                            else
                            {
                                likeButton.ClickAction = async _ =>
                                {
                                };

                                dislikeButton.ClickAction = async _ =>
                                {
                                };

                                quickLikeButton.ClickAction = async _ =>
                                {
                                };

                                quickDislikeButton.ClickAction = async _ =>
                                {
                                };
                            }
                        });
                        break;
                    }
                    case VideosResource.RateRequest.RatingEnum.Dislike:
                    {
                        Schedule(() =>
                        {
                            dislikeButtonBackgroundSelected.FadeIn(250, Easing.OutQuint);
                            likeButtonBackgroundSelected.FadeOut(250, Easing.OutQuint);
                            dislikeButton.TransformTo(nameof(CornerRadius), new CornersInfo(16f), 250, Easing.OutQuint);
                            likeButton.TransformTo(nameof(CornerRadius), new CornersInfo(16, 16, PrismPlayerApp.UI_CORNER_RADIUS / 3f, PrismPlayerApp.UI_CORNER_RADIUS / 3f), 250, Easing.OutQuint);
                            likeButtonForeground.FadeColour(overlayColourProvider1.Content2, 250, Easing.OutQuint);
                            dislikeButtonForeground.FadeColour(overlayColourProvider1.Background4, 250, Easing.OutQuint);
                            quickLikeButton.SetEnabledValueLeftSide(false);
                            quickLikeButton.IconObject.FadeColour(accentColor, 250, Easing.OutQuint);
                            quickDislikeButton.SetEnabledValueRightSide(true);
                            quickDislikeButton.IconObject.FadeColour(bgColor, 250, Easing.OutQuint);

                            if (ratingButtonsEnabled)
                            {
                                likeButton.ClickAction = async _ =>
                                {
                                    if (!googleOAuth2.SignedIn.Value)
                                        return;

                                    await api.RateVideo(videoId, VideosResource.RateRequest.RatingEnum.Like);
                                    Schedule(() =>
                                    {
                                        refreshLikeDislikeCount(videoId);
                                        updateRatingButtons(videoId, videoData.Statistics.LikeCount != null);
                                    });
                                };

                                dislikeButton.ClickAction = async _ =>
                                {
                                    if (!googleOAuth2.SignedIn.Value)
                                        return;

                                    await api.RateVideo(videoId, VideosResource.RateRequest.RatingEnum.None);
                                    Schedule(() =>
                                    {
                                        refreshLikeDislikeCount(videoId);
                                        updateRatingButtons(videoId, videoData.Statistics.LikeCount != null);
                                    });
                                };

                                quickLikeButton.ClickAction = async _ =>
                                {
                                    if (!googleOAuth2.SignedIn.Value)
                                        return;

                                    await api.RateVideo(videoId, VideosResource.RateRequest.RatingEnum.Like);
                                    Schedule(() =>
                                    {
                                        refreshLikeDislikeCount(videoId);
                                        updateRatingButtons(videoId, videoData.Statistics.LikeCount != null);
                                    });
                                };

                                quickDislikeButton.ClickAction = async _ =>
                                {
                                    if (!googleOAuth2.SignedIn.Value)
                                        return;

                                    await api.RateVideo(videoId, VideosResource.RateRequest.RatingEnum.None);
                                    Schedule(() =>
                                    {
                                        refreshLikeDislikeCount(videoId);
                                        updateRatingButtons(videoId, videoData.Statistics.LikeCount != null);
                                    });
                                };
                            }
                            else
                            {
                                likeButton.ClickAction = async _ =>
                                {
                                };

                                dislikeButton.ClickAction = async _ =>
                                {
                                };

                                quickLikeButton.ClickAction = async _ =>
                                {
                                };

                                quickDislikeButton.ClickAction = async _ =>
                                {
                                };
                            }
                        });
                        break;
                    }
                }
            });
        }

        [Resolved]
        private OverlayColourProvider overlayColourProvider1 { get; set; }

        private void refreshLikeDislikeCount(string videoId)
        {
            Task.Run(() =>
            {
                try
                {
                    dislikeCount.Text = ReturnYouTubeDislike.GetDislikes(videoId).Dislikes > 0 ? Convert.ToDouble(ReturnYouTubeDislike.GetDislikes(videoId).Dislikes).ToMetric(decimals: 2) : Convert.ToDouble(ReturnYouTubeDislike.GetDislikes(videoId).RawDislikes).ToMetric(decimals: 2);
                    dislikeButton.TooltipText = AXPlayerStrings.DislikeCountTooltip(ReturnYouTubeDislike.GetDislikes(videoId).Dislikes.ToStandardFormattedString(0), ReturnYouTubeDislike.GetDislikes(videoId).RawDislikes.ToStandardFormattedString(0));
                }
                catch
                {
                    dislikeCount.Text = "0";
                }

                likeCount.Text = videoData.Statistics.LikeCount != null ? Convert.ToDouble(videoData.Statistics.LikeCount).ToMetric(decimals: 2) : Convert.ToDouble(ReturnYouTubeDislike.GetDislikes(videoId).RawLikes).ToMetric(decimals: 2);
            });
        }

        public void SetVideoMetadataDisplayAlignment(VideoMetadataDisplayAlignment alignment)
        {
            videoMetadataDisplay.SetVideoMetadataDisplayAlignment(alignment);
            switch (alignment)
            {
                case VideoMetadataDisplayAlignment.Left:
                {
                    videoMetadataDisplay.Anchor = Anchor.TopLeft;
                    videoMetadataDisplay.Origin = Anchor.TopLeft;
                    videoMetadataDisplayBase.Padding = new MarginPadding(0);
                    break;
                }
                case VideoMetadataDisplayAlignment.Center:
                {
                    videoMetadataDisplay.Anchor = Anchor.TopCentre;
                    videoMetadataDisplay.Origin = Anchor.TopCentre;
                    videoMetadataDisplayBase.Padding = new MarginPadding(0);
                    break;
                }
                case VideoMetadataDisplayAlignment.Right:
                {
                    videoMetadataDisplay.Anchor = Anchor.TopRight;
                    videoMetadataDisplay.Origin = Anchor.TopRight;
                    videoMetadataDisplayBase.Padding = new MarginPadding
                    {
                        Right = 44,
                    };
                    break;
                }
            }
        }

        private Color4 bgColor2;

        public void GetProfileImagePalette(Google.Apis.YouTube.v3.Data.Channel channel)
        {
            Task.Run(async () =>
            {
                try
                {
                    byte[] imageBytes = await ChannelThumbnailCache.GetThumbnailAsync(channel.Id, channel.Snippet.Thumbnails.High.Url).ConfigureAwait(false);

                    using Image<Rgba32> bitmap = SixLabors.ImageSharp.Image.Load<Rgba32>(imageBytes);

                    IBitmapHelper bitmapHelper = new BitmapHelper(bitmap);
                    PaletteBuilder paletteBuilder = new PaletteBuilder();
                    Palette palette = paletteBuilder.Generate(bitmapHelper);
                    int? rgbColor = palette.MutedSwatch?.Rgb;
                    int? rgbTextColor = palette.MutedSwatch?.TitleTextColor;

                    if (rgbColor != null && rgbTextColor != null)
                    {
                        Color4 bgColor = System.Drawing.Color.FromArgb((int)rgbColor);
                        Color4 textColor = System.Drawing.Color.FromArgb((int)rgbTextColor);
                        Schedule(() =>
                        {
                            viewChannelButton.BackgroundColour = bgColor;
                            viewChannelButton.ForegroundColour = textColor;
                        });
                    }
                }
                catch (Exception exception)
                {
                    Logger.Error(exception, $"Failed to generate a palette for channel '{channel.Id}'.");
                }
            }).FireAndForget();
        }

        public void UpdateChannelSubscribeState(string channelId)
        {
            Task.Run(async () =>
            {
                if (signedIn.Value == true)
                {
                    bool response = await api.IsChannelSubscribed(channelId);

                    if (response == true)
                        Schedule(() => subscribeButton.Text = AXPlayerStrings.Unsubscribe);
                    else
                        Schedule(() => subscribeButton.Text = AXPlayerStrings.Subscribe);
                }
                else
                {
                    Schedule(() => subscribeButton.Text = AXPlayerStrings.Subscribe);
                }
            });
        }

        public void GetPalette(Google.Apis.YouTube.v3.Data.Video video)
        {
            Task.Run(async () =>
            {
                try
                {
                    const string key_suffix = "-social";

                    byte[] imageBytes = await MediaThumbnailCache.GetThumbnailAsync(MediaCacheKind.VideoThumbnail, $"{video.Id}{key_suffix}", video.Snippet.Thumbnails.High.Url);

                    using SixLabors.ImageSharp.Image<SixLabors.ImageSharp.PixelFormats.Rgba32> bitmap = SixLabors.ImageSharp.Image.Load<SixLabors.ImageSharp.PixelFormats.Rgba32>(imageBytes);

                    IBitmapHelper bitmapHelper = new BitmapHelper(bitmap);
                    PaletteBuilder paletteBuilder = new PaletteBuilder();
                    Palette palette = paletteBuilder.Generate(bitmapHelper);
                    try
                    {
                        int? rgbColor = palette.LightMutedSwatch?.Rgb;
                        int? rgbColor2 = palette.DarkMutedSwatch?.Rgb;

                        if (rgbColor != null && rgbColor2 != null)
                        {
                            accentColor = System.Drawing.Color.FromArgb((int)rgbColor);
                            bgColor = System.Drawing.Color.FromArgb((int)rgbColor2);
                            bgColor2 = System.Drawing.Color.FromArgb((int)rgbColor2);
                        }
                        else
                        {
                            accentColor = overlayColourProvider1.Content2;
                            bgColor = overlayColourProvider1.Background3;
                            bgColor2 = overlayColourProvider1.Content2.Darken(1);
                        }
                    }
                    catch (Exception e)
                    {
                        Logger.Error(e, e.GetDescription());
                    }
                }
                catch (Exception exception)
                {
                    Logger.Error(exception, $"Failed to generate a palette for video '{video.Id}'.");

                    accentColor = overlayColourProvider1.Content2;
                    bgColor = overlayColourProvider1.Background3;
                    bgColor2 = overlayColourProvider1.Content2.Darken(1);
                }

                #region video controls color area

                Schedule(() =>
                {
                    videoMetadataDisplay.ApplyColours(new VideoMetadataDisplayWithoutProfile.VideoMetadataDisplayWithoutProfileColours
                    {
                        BGColor = bgColor,
                        FGColor = accentColor,
                        FGColor2 = accentColor,
                    });

                    seekbar.AccentColour = accentColor;
                    seekbar.BackgroundColour = bgColor2;

                    //spinner.AccentColor = accentColor;
                    //spinner.BackgroundColour = bgColor;

                    videoLoadingProgressSpinner.AccentColor = accentColor;
                    videoLoadingProgressSpinner.BackgroundColour = bgColor;
                    videoLoadingProgressBaseBG.FadeColour(bgColor, 500, Easing.OutQuint);

                    prevVideoButton.AccentColor = accentColor;
                    prevVideoButton.BackgroundColour = bgColor;
                    prevVideoButton.IconObject.FadeColour(accentColor, 500, Easing.OutQuint);

                    nextVideoButton.AccentColor = accentColor;
                    nextVideoButton.BackgroundColour = bgColor;
                    nextVideoButton.IconObject.FadeColour(accentColor, 500, Easing.OutQuint);

                    playPause.AccentColor = accentColor;
                    playPause.BackgroundColour = bgColor;

                    if (currentVideoSource != null)
                        playPause.IconObject.FadeColour(currentVideoSource.IsPlaying() ? bgColor : accentColor, 500, Easing.OutQuint);
                    else
                        playPause.IconObject.FadeColour(accentColor, 500, Easing.OutQuint);

                    speedBarBG.FadeColour(bgColor, 500, Easing.OutQuint);
                    speedBarIcon.FadeColour(accentColor, 500, Easing.OutQuint);
                    speedBarExpandIcon.FadeColour(accentColor, 500, Easing.OutQuint);
                    speedBarBGGradient.Colour = ColourInfo.GradientVertical(bgColor.Darken(1f).Opacity(0f), bgColor.Darken(1f));

                    speedText.FadeColour(accentColor, 500, Easing.OutQuint);

                    repeatButton.IconObject.FadeColour(repeat.Value ? bgColor : accentColor, 500, Easing.OutQuint);
                    repeatButton.AccentColor = accentColor;
                    repeatButton.BackgroundColour = bgColor;

                    quickLikeButton.IconObject.FadeColour(currentVideoLikeOrDislike == VideosResource.RateRequest.RatingEnum.Like ? bgColor : accentColor, 500, Easing.OutQuint);
                    quickLikeButton.AccentColor = accentColor;
                    quickLikeButton.BackgroundColour = bgColor;
                    quickDislikeButton.IconObject.FadeColour(currentVideoLikeOrDislike == VideosResource.RateRequest.RatingEnum.Dislike ? bgColor : accentColor, 500, Easing.OutQuint);
                    quickDislikeButton.AccentColor = accentColor;
                    quickDislikeButton.BackgroundColour = bgColor;

                    quickCommentOpenButton.IconObject.FadeColour(accentColor, 500, Easing.OutQuint);
                    quickCommentOpenButton.AccentColor = accentColor;
                    quickCommentOpenButton.BackgroundColour = bgColor;

                    /*
                    quickLiveChatOpenButton.IconObject.FadeColour(accentColor, 500, Easing.OutQuint);
                    quickLiveChatOpenButton.AccentColor = accentColor;
                    quickLiveChatOpenButton.BackgroundColour = bgColor;
                    */

                    videoSettingsButton.IconObject.FadeColour(accentColor, 500, Easing.OutQuint);
                    videoSettingsButton.AccentColor = accentColor;
                    videoSettingsButton.BackgroundColour = bgColor;

                    takeScreenshotButton.IconObject.FadeColour(accentColor, 500, Easing.OutQuint);
                    takeScreenshotButton.AccentColor = accentColor;
                    takeScreenshotButton.BackgroundColour = bgColor;

                    playlistButton.IconObject.FadeColour(accentColor, 500, Easing.OutQuint);
                    playlistButton.AccentColor = accentColor;
                    playlistButton.BackgroundColour = bgColor;

                    captionButton.IconObject.FadeColour(captionEnabled.Value ? bgColor : accentColor, 500, Easing.OutQuint);
                    captionButton.AccentColor = accentColor;
                    captionButton.BackgroundColour = bgColor;

                    pinButton.IconObject.FadeColour(alwaysShowControl.Value ? bgColor : accentColor, 500, Easing.OutQuint);
                    pinButton.AccentColor = accentColor;
                    pinButton.BackgroundColour = bgColor;

                    volumeBarBG.FadeColour(bgColor, 500, Easing.OutQuint);
                    volumeIcon.FadeColour(accentColor, 500, Easing.OutQuint);
                    volumeBarExpandIcon.FadeColour(accentColor, 500, Easing.OutQuint);
                    volumeBarBGGradient.Colour = ColourInfo.GradientVertical(bgColor.Darken(1f).Opacity(0f), bgColor.Darken(1f));

                    volumeText.FadeColour(accentColor, 500, Easing.OutQuint);

                    timeBG.FadeColour(bgColor, 500, Easing.OutQuint);
                    timeText.FadeColour(accentColor, 500, Easing.OutQuint);
                    timeBGGradient.Colour = ColourInfo.GradientVertical(bgColor.Darken(1f).Opacity(0f), bgColor.Darken(1f));

                    menuOverlayShow.BackgroundColour = bgColor;
                    menuOverlayShow.IconColour = accentColor;

                    sponsorBlockUndoButton.IconObject.FadeColour(accentColor, 500, Easing.OutQuint);
                    sponsorBlockUndoButton.AccentColor = accentColor;
                    sponsorBlockUndoButton.BackgroundColour = bgColor;
                });

                #endregion
            });
        }

        private Color4 accentColor;
        private Color4 bgColor;

        private string currentCommentsNextPageToken;

        private void updateVideoMetadata(string videoId)
        {
            if (string.IsNullOrWhiteSpace(videoId))
                return;

            Task.Run(async () =>
            {
                // metadata area
                videoData = api.GetVideo(videoId);

                channelData = api.GetChannel(videoData.Snippet.ChannelId);
                profileImage.UpdateProfileImage(videoData.Snippet.ChannelId);
                updateRatingButtons(videoId, videoData.Statistics.LikeCount != null);
                UpdateChannelSubscribeState(videoData.Snippet.ChannelId);

                videoMetadataDisplay.UpdateVideo(videoData);
                videoMetadataDisplayDetails.UpdateVideo(videoData);

                Schedule(() => GetPalette(videoData));
                Schedule(() => commentOpenButton.Enabled.Value = videoData.Statistics.CommentCount != null);

                if (googleOAuth2.SignedIn.Value)
                {
                    Schedule(() => reportOpenButton.Enabled.Value = true);
                    Schedule(() => saveVideoOpenButton.Enabled.Value = true);
                    Schedule(() => quickLikeButton.Enabled.Value = true);
                    Schedule(() => quickDislikeButton.Enabled.Value = true);
                }
                //Schedule(() => seekbar.GetPalette(videoData));

                commentsDisabled = videoData.Statistics.CommentCount == null;

                if (videoData.Statistics.CommentCount != null)
                {
                    Schedule(() => quickCommentOpenButton.Enabled.Value = true);
                }
                else
                {
                    Schedule(() => quickCommentOpenButton.Enabled.Value = false);
                }

                updateWindowTitle();
                //game.RequestUpdateWindowTitle($"{api.GetLocalizedChannelTitle(api.GetChannel(videoData.Snippet.ChannelId))} - {api.GetLocalizedVideoTitle(videoData)}");

                DateTimeOffset? dateTime = videoData.Snippet.PublishedAtDateTimeOffset;
                DateTime now = DateTime.Now;
                if (!string.IsNullOrEmpty(api.GetLocalizedVideoDescription(videoData)))
                {
                    //Schedule(() => videoDescription.Text = api.GetLocalizedVideoDescription(videoData));
                    Schedule(() => GetLocalizedVideoDescriptionRemake(videoData));
                }
                else
                {
                    videoDescription.Text = string.Empty;
                    Schedule(() => videoDescription.AddText(AXPlayerStrings.NoDescription, text =>
                    {
                        text.Font = PrismPlayerApp.DefaultFont.With(weight: "SemiBold");
                        text.Colour = overlayColourProvider1.Background1;
                    }));
                }
                // The video is decorated with the community branding when it is resolved: the title shown here is
                // the community's title, and the frame the community voted for is used as the background. The
                // background keeps the original URL to fall back to when that frame is not available yet.
                sessionStatics.GetBindable<string>(Static.CurrentThumbnailUrl).Value = videoData.Snippet.Thumbnails.High.Url;

                if (api.IsCommunityThumbnail(videoData.Snippet.Thumbnails.High.Url))
                    sessionStatics.GetBindable<string>(Static.OriginalThumbnailUrl).Value = api.GetOriginalThumbnailUrl(videoId) ?? string.Empty;
                else
                    sessionStatics.GetBindable<string>(Static.OriginalThumbnailUrl).Value = videoData.Snippet.Thumbnails.High.Url;

                // The thumbnail of the player is generated on demand by the DeArrow thumbnail service, so it is
                // warmed up while the streams are resolved.
                api.DeArrowBranding.WarmUp(videoData);
                //commentCount.Text = videoData.Statistics.CommentCount != null ? Convert.ToInt32(videoData.Statistics.CommentCount).ToStandardFormattedString(0) : NekoPlayerStrings.DisabledByUploader;
                /*
                try
                {
                    dislikeCount.Text = ReturnYouTubeDislike.GetDislikes(videoId).Dislikes > 0 ? Convert.ToDouble(ReturnYouTubeDislike.GetDislikes(videoId).Dislikes).ToMetric(decimals: 2) : Convert.ToDouble(ReturnYouTubeDislike.GetDislikes(videoId).RawDislikes).ToMetric(decimals: 2);
                    dislikeButton.TooltipText = NekoPlayerStrings.DislikeCountTooltip(ReturnYouTubeDislike.GetDislikes(videoId).Dislikes.ToStandardFormattedString(0), ReturnYouTubeDislike.GetDislikes(videoId).RawDislikes.ToStandardFormattedString(0));
                }
                catch
                {
                    dislikeCount.Text = "0";
                }
                */

                // The raw timestamp of a watch page is written with a numeric offset
                // ("2026-09-27T05:27:05-07:00"), which a DateTime cannot hold and which the format
                // "yyyy-MM-dd\THH:mm:ss\Z" never matched ("\Z" is a literal 'Z', not the offset), so
                // the timestamp the parser already resolved is used instead.
                DateTimeOffset uploadDate = videoData.Snippet.PublishedAtDateTimeOffset ?? default;

                // The offset is lost by a DateTime, so the local time is rendered instead.
                string uploadDateText = uploadDate == default ? string.Empty : uploadDate.LocalDateTime.ToString(CultureInfo.CurrentCulture);

                //likeCount.Text = videoData.Statistics.LikeCount != null ? Convert.ToDouble(videoData.Statistics.LikeCount).ToMetric(decimals: 2) : Convert.ToDouble(ReturnYouTubeDislike.GetDislikes(videoId).RawLikes).ToMetric(decimals: 2);
                //commentsContainerTitle.Text = NekoPlayerStrings.Comments(videoData.Statistics.CommentCount != null ? Convert.ToInt32(videoData.Statistics.CommentCount).ToStandardFormattedString(0) : NekoPlayerStrings.Disabled);
                videoInfoDetails.Text = AXPlayerStrings.VideoMetadataDescWithoutChannelName(videoData.Statistics.ViewCount.toFormattedCount(), uploadDateText);

                updateComments(videoId).FireAndForget();

                refreshLikeDislikeCount(videoId);

                Schedule(() =>
                {
                    updatePresence();

                    subscribeButton.Action = () =>
                    {
                        Task.Run(async () =>
                        {
                            if (!googleOAuth2.SignedIn.Value)
                                return; //log in to more actions

                            bool result = await api.IsChannelSubscribed(videoData.Snippet.ChannelId);
                            string subscriptionId = await api.GetSubscriptionId(videoData.Snippet.ChannelId);

                            Logger.Log("SubscribeClickAction clicked");

                            if (result)
                            {
                                Schedule(() => youtubeChannelMetadataDisplay.UpdateUser(api.GetChannel(videoData.Snippet.ChannelId)));

                                declineButton.Action = async () =>
                                {
                                    hideOverlayContainer(unsubscribeDialog);
                                };
                                acceptButton.Action = async () =>
                                {
                                    hideOverlayContainer(unsubscribeDialog);
                                    await api.UnsubscribeChannel(subscriptionId);

                                    Logger.Log("UnsubscribeChannel()");

                                    /*
                                    ToastBase toast = new ToastWithIcon(NekoPlayerStrings.General, NekoPlayerStrings.SubscriptionRemoved, MaterialSymbols.Filled.SignOutAlt);

                                    Schedule(() => onScreenDisplay.Display(toast));
                                    */
                                    Schedule(() =>
                                    {
                                        //notificationOverlay.Push(new PushNotificationContainer(MaterialSymbols.Filled.SignOutAlt, Color4.Red, AXPlayerStrings.SubscriptionRemoved, api.GetLocalizedChannelTitle(api.GetChannel(videoData.Snippet.ChannelId))));
                                        newToastOverlay.ShowToast(AXPlayerStrings.SubscriptionRemoved);
                                    });
                                    Schedule(() => UpdateChannelSubscribeState(videoData.Snippet.ChannelId));
                                };

                                Schedule(() =>
                                {
                                    hideOverlays();
                                    showOverlayContainer(unsubscribeDialog);
                                });
                            }
                            else
                            {
                                await api.SubscribeChannel(videoData.Snippet.ChannelId);

                                Logger.Log("SubscribeChannel()");

                                /*
                                ToastBase toast = new ToastWithIcon(NekoPlayerStrings.General, NekoPlayerStrings.SubscriptionAdded, MaterialSymbols.Filled.SignInAlt);

                                Schedule(() => onScreenDisplay.Display(toast));
                                */
                                Schedule(() =>
                                {
                                    //notificationOverlay.Push(new PushNotificationContainer(MaterialSymbols.Filled.SignInAlt, Color4.Green, AXPlayerStrings.SubscriptionAdded, api.GetLocalizedChannelTitle(api.GetChannel(videoData.Snippet.ChannelId))));
                                    newToastOverlay.ShowToast(AXPlayerStrings.SubscriptionAdded);
                                });
                                Schedule(() => UpdateChannelSubscribeState(videoData.Snippet.ChannelId));
                            }
                        });
                    };

                    reportButton.Action = () =>
                    {
                        if (!googleOAuth2.SignedIn.Value)
                            return;

                        Schedule(() =>
                        {
                            //notificationOverlay.Push(new PushNotificationContainer(MaterialSymbols.Filled.CheckCircle, Color4.Green, AXPlayerStrings.ReportSuccess, AXPlayerStrings.Report));
                            newToastOverlay.ShowToast(AXPlayerStrings.ReportSuccess);
                        });
                        //ToastBase toast = new ToastWithIcon(NekoPlayerStrings.Report, NekoPlayerStrings.ReportSuccess, MaterialSymbols.Filled.CheckCircle);
                        api.ReportAbuse(videoId, reportReason.Current.Value.Id, (reportReason.Current.Value.ContainsSecondaryReasons ? reportSubReason.Current.Value.Id : null), (!string.IsNullOrEmpty(reportComment.Current.Value) ? reportComment.Current.Value : null));
                        //Schedule(() => onScreenDisplay.Display(toast));
                        reportComment.Current.Value = string.Empty;
                        reportReason.Current.Value = reportReason.Items.ToArray()[0];
                        reportSubReason.Current.Value = reportSubReason.Items.ToArray()[0];
                        hideOverlayContainer(reportAbuseOverlay);
                    };

                    commentSendButton.ClickAction = _ =>
                    {
                        if (videoData == null)
                            return;

                        if (!googleOAuth2.SignedIn.Value)
                            return;

                        //ToastBase toast = new ToastWithIcon(NekoPlayerStrings.General, NekoPlayerStrings.CommentAdded, MaterialSymbols.Outlined.Comment);
                        api.SendComment(videoId, commentTextBox.Text);

                        Scheduler.AddDelayed(() =>
                        {
                            updateComments(videoId).FireAndForget();
                        }, 2000);

                        //Schedule(() => onScreenDisplay.Display(toast));
                        Schedule(() =>
                        {
                            //notificationOverlay.Push(new PushNotificationContainer(MaterialSymbols.Outlined.Comment, Color4.White, AXPlayerStrings.CommentAdded, AXPlayerStrings.General));
                            newToastOverlay.ShowToast(AXPlayerStrings.CommentAdded);
                        });

                        commentTextBox.Text = string.Empty;
                    };
                });

                commentsSort.BindValueChanged(sort =>
                {
                    updateComments(videoId).FireAndForget();
                });

                usernameDisplayMode.BindValueChanged(locale =>
                {
                    Schedule(() =>
                    {
                        updateWindowTitle();
                        //game.RequestUpdateWindowTitle($"{api.GetLocalizedChannelTitle(api.GetChannel(videoData.Snippet.ChannelId))} - {api.GetLocalizedVideoTitle(videoData)}");
                        if (api.TryToGetMineChannel() != null)
                            commentTextBox.PlaceholderText = AXPlayerStrings.CommentWith;
                    });
                }, true);

                showVideoMetadataOnWindowTitle.BindValueChanged(_ =>
                {
                    Schedule(() =>
                    {
                        updateWindowTitle();
                    });
                }, true);

                localeBindable.BindValueChanged(locale =>
                {
                    Task.Run(async () =>
                    {
                        Schedule(() =>
                        {
                            // The raw timestamp of a watch page is written with a numeric offset
                            // ("2026-09-27T05:27:05-07:00"), which a DateTime cannot hold and which the format
                            // "yyyy-MM-dd\THH:mm:ss\Z" never matched ("\Z" is a literal 'Z', not the offset), so
                            // the timestamp the parser already resolved is used instead.
                            DateTimeOffset uploadDate = videoData.Snippet.PublishedAtDateTimeOffset ?? default;

                            // The offset is lost by a DateTime, so the local time is rendered instead.
                            string uploadDateText = uploadDate == default ? string.Empty : uploadDate.LocalDateTime.ToString(CultureInfo.CurrentCulture);

                            updateWindowTitle();
                            //game.RequestUpdateWindowTitle($"{api.GetLocalizedChannelTitle(api.GetChannel(videoData.Snippet.ChannelId))} - {api.GetLocalizedVideoTitle(videoData)}");
                            if (!string.IsNullOrEmpty(api.GetLocalizedVideoDescription(videoData)))
                            {
                                //Schedule(() => videoDescription.Text = api.GetLocalizedVideoDescription(videoData));
                                Schedule(() => GetLocalizedVideoDescriptionRemake(videoData));
                            }
                            else
                            {
                                videoDescription.Text = string.Empty;
                                Schedule(() => videoDescription.AddText(AXPlayerStrings.NoDescription, text =>
                                {
                                    text.Font = PrismPlayerApp.DefaultFont.With(weight: "SemiBold");
                                    text.Colour = overlayColourProvider1.Background1;
                                }));
                            }
                            videoInfoDetails.Text = AXPlayerStrings.VideoMetadataDescWithoutChannelName(videoData.Statistics.ViewCount.toFormattedCount(), uploadDateText);
                        });
                    });
                });

                if (googleOAuth2.SignedIn.Value)
                {
                    try
                    {
                        foreach (var item in myPlaylistsDropdown.Items)
                        {
                            bool result = await api.IsVideoExistsOnPlaylist(item.Id, videoId);
                            Schedule(() => saveVideoOpenButton.Icon = result ? MaterialSymbols.Filled.Bookmark : MaterialSymbols.Outlined.Bookmark);
                        }
                    }
                    catch
                    {
                    }
                }

                TimeSpan duration = XmlConvert.ToTimeSpan(videoData.ContentDetails.Duration);
                videoDuration = duration;
                Schedule(() => videoDurationBindable.Value = duration.TotalSeconds);
                if (duration.Hours > 0)
                {
                    totalTimeText = $"{duration.Hours.ToString("0")}:{duration.Minutes.ToString("00")}:{duration.Seconds.ToString("00")}";
                }
                else
                {
                    totalTimeText = $"{duration.Minutes.ToString("0")}:{duration.Seconds.ToString("00")}";
                }
            });
        }

        private string totalTimeText;

        private TimeSpan videoDuration;

        /// <summary>
        /// The length of the video in seconds, used to place the SponsorBlock markers on the seek bar.
        /// </summary>
        private readonly Bindable<double> videoDurationBindable = new BindableDouble();

        private Bindable<UsernameDisplayMode> usernameDisplayMode;

        private Bindable<bool> showVideoMetadataOnWindowTitle;

        private void updateWindowTitle()
        {
            Task.Run(async () =>
            {
                string channelTitle = string.Empty;
                string videoTitle = string.Empty;

                channelTitle = TruncateWithEllipsis(api.GetLocalizedChannelTitle(channelData), 40);
                videoTitle = TruncateWithEllipsis(api.GetLocalizedVideoTitle(videoData), 50);

                if ((showVideoMetadataOnWindowTitle.Value) && (videoData != null))
                {
                    Schedule(() => game.RequestUpdateWindowTitle($"{channelTitle} - {videoTitle}"));
                }
                else
                {
                    Schedule(() => game.RequestUpdateWindowTitle(string.Empty));
                }
            });
        }

        private int parseTimestampFromURL(string url)
        {
            Match match = Regex.Match(url, @"[?&]t=(\d+)s?");

            if (match.Success)
            {
                int calculated = int.Parse(match.Groups[1].Value) * 1000;

                return calculated;
            }

            return 0;
        }

        private bool timestampInURL(string url)
        {
            Match match = Regex.Match(url, @"[?&]t=(\d+)s?");

            if (match.Success)
            {
                return true;
            }

            return false;
        }
    }
}
