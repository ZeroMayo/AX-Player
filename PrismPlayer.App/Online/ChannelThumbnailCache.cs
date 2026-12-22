// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Threading.Tasks;

namespace PrismPlayer.App.Online
{
    /// <summary>
    /// Loads channel profile thumbnails from the cache and downloads them when they are missing.
    /// </summary>
    public static class ChannelThumbnailCache
    {
        /// <summary>
        /// Retrieves the thumbnail of the supplied channel as an image encoded byte array.
        /// </summary>
        /// <param name="channelId">The id of the channel the thumbnail belongs to.</param>
        /// <param name="thumbnailUrl">The url to download the thumbnail from.</param>
        /// <returns>The bytes of the thumbnail.</returns>
        public static Task<byte[]> GetThumbnailAsync(string channelId, string thumbnailUrl)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(channelId);
            ArgumentException.ThrowIfNullOrWhiteSpace(thumbnailUrl);

            return MediaThumbnailCache.GetThumbnailAsync(MediaCacheKind.ChannelThumbnail, channelId, thumbnailUrl);
        }
    }
}
