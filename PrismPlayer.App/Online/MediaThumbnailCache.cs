// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using osu.Framework.Logging;

namespace PrismPlayer.App.Online
{
    /// <summary>
    /// Loads thumbnails from the cache when possible and downloads them otherwise.
    /// </summary>
    /// <remarks>
    /// The same thumbnail can be requested by multiple drawables at once (for example a metadata display and a
    /// tooltip), so downloads for a given kind and key are shared instead of running in parallel. The downloaded
    /// bytes are handed to <see cref="MediaCache"/>, which stores them as <c>files/&lt;sha256&gt;</c>.
    /// </remarks>
    public static class MediaThumbnailCache
    {
        private static readonly HttpClient http_client = new HttpClient();

        private static readonly ConcurrentDictionary<string, Lazy<Task<byte[]>>> pending_downloads =
            new ConcurrentDictionary<string, Lazy<Task<byte[]>>>(StringComparer.Ordinal);

        /// <summary>
        /// Retrieves a thumbnail as an image encoded byte array.
        /// </summary>
        /// <param name="kind">The cache kind used to index the thumbnail.</param>
        /// <param name="key">The key used to index the thumbnail.</param>
        /// <param name="thumbnailUrl">The url to download the thumbnail from when it is not cached.</param>
        /// <returns>The bytes of the thumbnail.</returns>
        public static async Task<byte[]> GetThumbnailAsync(MediaCacheKind kind, string key, string? thumbnailUrl)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key);
            ArgumentException.ThrowIfNullOrWhiteSpace(thumbnailUrl);

            string pendingKey = $"{(int)kind}|{key}";

            Lazy<Task<byte[]>> download = pending_downloads.GetOrAdd(pendingKey, _ => new Lazy<Task<byte[]>>(() => loadAndCacheAsync(kind, key, thumbnailUrl)));
            Task<byte[]> downloadTask = download.Value;

            try
            {
                return await downloadTask.ConfigureAwait(false);
            }
            finally
            {
                // Failed downloads must not be kept around, otherwise every later request would reuse the failure.
                if (downloadTask.IsCompleted)
                    pending_downloads.TryRemove(new KeyValuePair<string, Lazy<Task<byte[]>>>(pendingKey, download));
            }
        }

        /// <summary>
        /// Downloads a thumbnail without storing it in the cache.
        /// </summary>
        /// <remarks>
        /// Used for the thumbnails that do not belong to the video the cache entry is keyed by (the community
        /// thumbnail of a latest video shown as a channel's avatar, for example): the entry of a video must
        /// always hold YouTube's own thumbnail, so that turning DeArrow off restores it.
        /// </remarks>
        /// <param name="kind">The cache kind the thumbnail would belong to.</param>
        /// <param name="thumbnailUrl">The url to download the thumbnail from.</param>
        /// <returns>The bytes of the thumbnail.</returns>
        public static async Task<byte[]> DownloadThumbnailAsync(MediaCacheKind kind, string? thumbnailUrl)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(thumbnailUrl);

            string pendingKey = $"{(int)kind}|{thumbnailUrl}";

            Lazy<Task<byte[]>> download = pending_downloads.GetOrAdd(pendingKey,
                _ => new Lazy<Task<byte[]>>(() => http_client.GetByteArrayAsync(thumbnailUrl)));
            Task<byte[]> downloadTask = download.Value;

            try
            {
                return await downloadTask.ConfigureAwait(false);
            }
            finally
            {
                if (downloadTask.IsCompleted)
                    pending_downloads.TryRemove(new KeyValuePair<string, Lazy<Task<byte[]>>>(pendingKey, download));
            }
        }

        private static async Task<byte[]> loadAndCacheAsync(MediaCacheKind kind, string key, string thumbnailUrl)
        {
            if (MediaCache.TryGetFile(kind, key, out string cachedPath))
            {
                try
                {
                    return await File.ReadAllBytesAsync(cachedPath).ConfigureAwait(false);
                }
                catch (Exception exception)
                {
                    Logger.Error(exception, $"Failed to read the cached thumbnail [{cachedPath}]; downloading it again.");
                    MediaCache.Remove(kind, key, deleteFile: true);
                }
            }

            byte[] imageBytes = await http_client.GetByteArrayAsync(thumbnailUrl).ConfigureAwait(false);

            await MediaCache.StoreAsync(kind, key, imageBytes).ConfigureAwait(false);

            return imageBytes;
        }
    }
}
