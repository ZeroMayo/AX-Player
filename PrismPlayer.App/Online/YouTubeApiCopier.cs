// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using Google.Apis.YouTube.v3.Data;

namespace PrismPlayer.App.Online
{
    /// <summary>
    /// Copies the library objects of the YouTube API layer.
    /// </summary>
    internal static class YouTubeApiCopier
    {
        /// <summary>
        /// Returns a copy of a video that can be modified without affecting the cached instance. The remaining
        /// details (which are never modified) and the publication date (which lives on the snippet) are shared.
        /// </summary>
        public static Video Copy(Video video)
        {
            return new Video
            {
                Id = video.Id,
                Kind = video.Kind,
                ETag = video.ETag,
                Snippet = Copy(video.Snippet),
                Localizations = video.Localizations,
                ContentDetails = video.ContentDetails,
                Statistics = video.Statistics,
                TopicDetails = video.TopicDetails,
                LiveStreamingDetails = video.LiveStreamingDetails,
                Status = video.Status,
                Player = video.Player,
                RecordingDetails = video.RecordingDetails,
                FileDetails = video.FileDetails,
                ProcessingDetails = video.ProcessingDetails,
                Suggestions = video.Suggestions,
            };
        }

        /// <summary>
        /// Returns a copy of a channel that can be modified without affecting the cached instance.
        /// </summary>
        public static Channel Copy(Channel channel)
        {
            return new Channel
            {
                Id = channel.Id,
                Kind = channel.Kind,
                ETag = channel.ETag,
                Snippet = Copy(channel.Snippet),
                Localizations = channel.Localizations,
                ContentDetails = channel.ContentDetails,
                Statistics = channel.Statistics,
                TopicDetails = channel.TopicDetails,
                Status = channel.Status,
                BrandingSettings = channel.BrandingSettings,
                AuditDetails = channel.AuditDetails,
            };
        }

        /// <summary>
        /// Returns a copy of a channel snippet.
        /// </summary>
        public static ChannelSnippet? Copy(ChannelSnippet? snippet)
        {
            if (snippet == null)
                return null;

            return new ChannelSnippet
            {
                Title = snippet.Title,
                Description = snippet.Description,
                CustomUrl = snippet.CustomUrl,
                PublishedAtRaw = snippet.PublishedAtRaw,
                PublishedAtDateTimeOffset = snippet.PublishedAtDateTimeOffset,
                Thumbnails = CopyVerbatim(snippet.Thumbnails),
                Localized = snippet.Localized,
            };
        }

        /// <summary>
        /// Returns a copy of a video snippet.
        /// </summary>
        public static VideoSnippet? Copy(VideoSnippet? snippet)
        {
            if (snippet == null)
                return null;

            return new VideoSnippet
            {
                Title = snippet.Title,
                Description = snippet.Description,
                ChannelId = snippet.ChannelId,
                ChannelTitle = snippet.ChannelTitle,
                Thumbnails = CopyVerbatim(snippet.Thumbnails),
                PublishedAtRaw = snippet.PublishedAtRaw,
                PublishedAtDateTimeOffset = snippet.PublishedAtDateTimeOffset,
                Tags = snippet.Tags,
                CategoryId = snippet.CategoryId,
                LiveBroadcastContent = snippet.LiveBroadcastContent,
                DefaultLanguage = snippet.DefaultLanguage,
                DefaultAudioLanguage = snippet.DefaultAudioLanguage,
                Localized = snippet.Localized,
            };
        }

        /// <summary>
        /// Returns the thumbnails with every size pointing at the given URL, or a copy of the thumbnails when
        /// no URL is given.
        /// </summary>
        /// <remarks>
        /// The URL is deliberately required: passing no URL means "copy the URLs as they are", which is what
        /// <see cref="CopyVerbatim"/> is for. A default value would make a bare <c>Copy(thumbnails)</c> silently
        /// valid again, and that overload performs the copy itself.
        /// </remarks>
        public static ThumbnailDetails? Copy(ThumbnailDetails? thumbnails, string? url)
        {
            if (thumbnails == null)
                return null;

            return new ThumbnailDetails
            {
                Default__ = Copy(thumbnails.Default__, url),
                Medium = Copy(thumbnails.Medium, url),
                High = Copy(thumbnails.High, url),
                Standard = Copy(thumbnails.Standard, url),
                Maxres = Copy(thumbnails.Maxres, url),
            };
        }

        /// <summary>
        /// Returns a copy of the thumbnails that keeps every URL.
        /// </summary>
        public static ThumbnailDetails? CopyVerbatim(ThumbnailDetails? thumbnails) => Copy(thumbnails, null);

        private static Thumbnail? Copy(Thumbnail? thumbnail, string url) => thumbnail == null
            ? null
            : new Thumbnail
            {
                Url = url,
                Width = thumbnail.Width,
                Height = thumbnail.Height,
            };
    }
}
