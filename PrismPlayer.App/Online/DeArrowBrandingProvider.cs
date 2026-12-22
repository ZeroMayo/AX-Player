// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Threading.Tasks;
using PrismPlayer.App.Extensions;
using Google.Apis.YouTube.v3.Data;
using osu.Framework.Bindables;

namespace PrismPlayer.App.Online
{
    /// <summary>
    /// Replaces the titles and thumbnails of the library objects with the ones the DeArrow community
    /// submitted, everywhere the application shows them.
    /// </summary>
    /// <remarks>
    /// The videos and channels the Innertube layer hands out are decorated as they leave it, so every consumer
    /// (the player, Discord's rich presence, the window title, the search results, the playlists, the watch
    /// history) shows the community branding without asking for it. The decoration only ever uses the results
    /// that are already resolved, and starts a missing lookup in its own task: a list of results must never wait
    /// for the branding API, and the list asks for the full branding itself once, so its own rows are decorated
    /// when they are resolved again.
    /// </remarks>
    public sealed class DeArrowBrandingProvider
    {
        private readonly YouTubeAPI api;
        private readonly Bindable<bool> enabled;

        public DeArrowBrandingProvider(YouTubeAPI api, Bindable<bool> enabled)
        {
            this.api = api;
            this.enabled = enabled;
        }

        public bool Enabled => enabled.Value;

        /// <summary>
        /// Returns the video with the community title and thumbnail, once they are resolved.
        /// </summary>
        public Video? Apply(Video? video)
        {
            if (video?.Snippet == null || string.IsNullOrWhiteSpace(video.Id) || !enabled.Value)
                return video;

            if (!DeArrow.TryGetCachedBranding(video.Id, out DeArrowBranding? branding) || branding == null)
            {
                // Nothing is resolved yet. The lookup is started (rather than awaited) so that nothing that waits
                // for this call waits for the branding API.
                DeArrow.WarmUp(video.Id, video.Snippet.Title);

                return video;
            }

            return decorate(video, branding);
        }

        /// <summary>
        /// Returns the channel with the community thumbnail of its latest video, when that video is already known
        /// (the caller resolves it right before it asks for its channel).
        /// </summary>
        public Channel? Apply(Channel? channel)
        {
            if (channel?.Snippet == null || string.IsNullOrWhiteSpace(channel.Id) || !enabled.Value)
                return channel;

            Video? latest = api.TryGetLatestVideoFromChannel(channel.Id);

            if (latest?.Snippet == null)
                return channel;

            if (!enabled.Value || !DeArrow.TryGetCachedBranding(latest.Id, out DeArrowBranding? branding) || branding?.ThumbnailUrl == null)
            {
                DeArrow.WarmUp(latest.Id, latest.Snippet.Title);
                return channel;
            }

            Channel decorated = YouTubeApiCopier.Copy(channel);
            api.rememberCommunityThumbnail(branding.ThumbnailUrl);
            decorated.Snippet.Thumbnails = YouTubeApiCopier.Copy(channel.Snippet.Thumbnails, branding.ThumbnailUrl);

            return decorated;
        }

        /// <summary>
        /// The branding of a video that is about to be shown (in a list or in the player). The lookups are shared,
        /// so the rows of a list and the player request the branding of a video only once.
        /// </summary>
        public Task<DeArrowBranding> GetBrandingAsync(string videoId, string? originalTitle)
            => enabled.Value
                ? DeArrow.GetBrandingAsync(videoId, originalTitle)
                : Task.FromResult(DeArrow.GetFallbackBranding(videoId, originalTitle) with { ThumbnailUrl = null });

        /// <summary>
        /// Starts resolving the branding of a video (and generating its thumbnail), so showing it later does not
        /// depend on the speed of the API.
        /// </summary>
        public void WarmUp(Video video)
        {
            if (!enabled.Value || string.IsNullOrWhiteSpace(video.Id))
                return;

            Task.Run(async () =>
            {
                DeArrowBranding branding = await DeArrow.GetBrandingAsync(video.Id, video.Snippet?.Title).ConfigureAwait(false);
                DeArrow.WarmThumbnailCache(video.Id, branding);
            }).FireAndForget();
        }

        private Video decorate(Video video, DeArrowBranding branding)
        {
            if (video.Snippet == null)
                return video;

            bool displaysTitle = branding.DisplaysTitle && !string.IsNullOrEmpty(branding.Title);

            if (!displaysTitle && string.IsNullOrEmpty(branding.ThumbnailUrl))
                return video;

            Video decorated = YouTubeApiCopier.Copy(video);

            if (displaysTitle)
                decorated.Snippet.Title = branding.Title!;

            if (!string.IsNullOrEmpty(branding.ThumbnailUrl))
            {
                api.rememberCommunityThumbnail(branding.ThumbnailUrl);

                // Remembered so a view can fall back to YouTube's thumbnail when the DeArrow frame is missing.
                api.rememberOriginalThumbnail(video.Id, video.Snippet.Thumbnails?.High?.Url);

                decorated.Snippet.Thumbnails = YouTubeApiCopier.Copy(video.Snippet.Thumbnails, branding.ThumbnailUrl);
            }

            return decorated;
        }
    }
}
