// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using osu.Framework.Extensions;
using osu.Framework.Logging;

namespace PrismPlayer.App.Online
{
    /// <summary>
    /// Stores live chat replays in the media cache, so that a replay that has already been fetched once does
    /// not have to be rebuilt from every continuation page again.
    /// </summary>
    public static class LiveChatReplayCache
    {
        /// <summary>
        /// Replays of streams that are still running keep growing, so a cached replay expires after this time.
        /// </summary>
        private static readonly TimeSpan max_age = TimeSpan.FromHours(12);

        /// <summary>
        /// The version of the stored layout. Bumped whenever the read of a replay changes which messages end up
        /// in it, so that a replay that was stored incomplete is fetched again instead of being reused.
        /// </summary>
        private const int format_version = 2;

        private static readonly JsonSerializerOptions serializer_options = new()
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        };

        /// <summary>
        /// Reads the cached live chat replay of a video.
        /// </summary>
        /// <returns>The cached messages, or <c>null</c> when the replay is not cached (or has expired).</returns>
        public static async Task<IReadOnlyList<LiveChatReplayMessage>?> TryGetAsync(string videoId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(videoId))
                return null;

            if (!MediaCache.TryGetFile(MediaCacheKind.LiveChatReplay, videoId, out string cachedPath))
                return null;

            try
            {
                if (DateTime.UtcNow - File.GetLastWriteTimeUtc(cachedPath) > max_age)
                {
                    MediaCache.Remove(MediaCacheKind.LiveChatReplay, videoId, deleteFile: true);
                    return null;
                }

                await using var stream = new FileStream(cachedPath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous);
                LiveChatReplayCacheFile? cache = await JsonSerializer.DeserializeAsync<LiveChatReplayCacheFile>(stream, serializer_options, cancellationToken).ConfigureAwait(false);

                if (cache == null || cache.Version != format_version || cache.Messages == null || cache.Messages.Count == 0)
                {
                    MediaCache.Remove(MediaCacheKind.LiveChatReplay, videoId, deleteFile: true);
                    return null;
                }

                return cache.Messages;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                Logger.Error(exception, $"Failed to read the cached live chat replay of '{videoId}': {exception.GetDescription()}");
                MediaCache.Remove(MediaCacheKind.LiveChatReplay, videoId, deleteFile: true);
                return null;
            }
        }

        /// <summary>
        /// Writes the live chat replay of a video into the media cache.
        /// </summary>
        /// <remarks>An empty replay is not cached, because it usually means the video has no replay at all.</remarks>
        public static async Task SaveAsync(string videoId, IReadOnlyList<LiveChatReplayMessage>? messages, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(videoId) || messages == null || messages.Count == 0)
                return;

            try
            {
                byte[] contents = JsonSerializer.SerializeToUtf8Bytes(new LiveChatReplayCacheFile
                {
                    Version = format_version,
                    VideoId = videoId,
                    SavedAtUtc = DateTimeOffset.UtcNow,
                    Messages = messages,
                }, serializer_options);

                await MediaCache.StoreAsync(MediaCacheKind.LiveChatReplay, videoId, contents, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                Logger.Error(exception, $"Failed to cache the live chat replay of '{videoId}': {exception.GetDescription()}");
            }
        }

        private sealed class LiveChatReplayCacheFile
        {
            public int Version { get; set; }

            public string VideoId { get; set; } = string.Empty;

            public DateTimeOffset SavedAtUtc { get; set; }

            public IReadOnlyList<LiveChatReplayMessage>? Messages { get; set; }
        }
    }
}
