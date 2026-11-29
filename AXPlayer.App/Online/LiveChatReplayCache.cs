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
using osu.Framework.Platform;

namespace AXPlayer.App.Online
{
    /// <summary>
    /// Stores live chat replays in the cache folder, so that a replay that has already been fetched once does
    /// not have to be rebuilt from every continuation page again.
    /// </summary>
    public static class LiveChatReplayCache
    {
        /// <summary>
        /// Replays of streams that are still running keep growing, so a cached replay expires after this time.
        /// </summary>
        private static readonly TimeSpan max_age = TimeSpan.FromHours(12);

        private const int format_version = 1;

        private static readonly JsonSerializerOptions serializer_options = new()
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        };

        /// <summary>
        /// The cache file the live chat replay of a video is stored in.
        /// </summary>
        public static string GetPath(Storage cacheStorage, string videoId)
        {
            ArgumentNullException.ThrowIfNull(cacheStorage);
            ArgumentException.ThrowIfNullOrWhiteSpace(videoId);

            return cacheStorage.GetStorageForDirectory(MediaCache.LIVE_CHAT_REPLAY_DIRECTORY).GetFullPath($"{videoId}.json");
        }

        /// <summary>
        /// Reads the cached live chat replay of a video.
        /// </summary>
        /// <returns>The cached messages, or <c>null</c> when the replay is not cached (or has expired).</returns>
        public static async Task<IReadOnlyList<LiveChatReplayMessage>?> TryGetAsync(Storage? cacheStorage, string videoId, CancellationToken cancellationToken = default)
        {
            if (cacheStorage == null || string.IsNullOrWhiteSpace(videoId))
                return null;

            string path = GetPath(cacheStorage, videoId);

            try
            {
                if (!MediaCache.TryGetFile(MediaCacheKind.LiveChatReplay, videoId, path, out string cachedPath))
                    return null;

                if (DateTime.UtcNow - File.GetLastWriteTimeUtc(cachedPath) > max_age)
                    return null;

                await using var stream = new FileStream(cachedPath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous);
                LiveChatReplayCacheFile? cache = await JsonSerializer.DeserializeAsync<LiveChatReplayCacheFile>(stream, serializer_options, cancellationToken).ConfigureAwait(false);

                if (cache == null || cache.Version != format_version || cache.Messages == null || cache.Messages.Count == 0)
                    return null;

                return cache.Messages;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                Logger.Error(exception, $"Failed to read the cached live chat replay of '{videoId}': {exception.GetDescription()}");
                MediaCache.Remove(MediaCacheKind.LiveChatReplay, videoId);
                return null;
            }
        }

        /// <summary>
        /// Writes the live chat replay of a video into the cache folder.
        /// </summary>
        /// <remarks>An empty replay is not cached, because it usually means the video has no replay at all.</remarks>
        public static async Task SaveAsync(Storage? cacheStorage, string videoId, IReadOnlyList<LiveChatReplayMessage>? messages, CancellationToken cancellationToken = default)
        {
            if (cacheStorage == null || string.IsNullOrWhiteSpace(videoId) || messages == null || messages.Count == 0)
                return;

            string path = GetPath(cacheStorage, videoId);
            string temporaryPath = $"{path}.tmp";

            try
            {
                string? directory = Path.GetDirectoryName(path);

                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);

                // Writing next to the target and swapping the file in afterwards keeps a half written replay from
                // ever being read back as a complete one.
                await using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.Asynchronous))
                {
                    await JsonSerializer.SerializeAsync(stream, new LiveChatReplayCacheFile
                    {
                        Version = format_version,
                        VideoId = videoId,
                        SavedAtUtc = DateTimeOffset.UtcNow,
                        Messages = messages,
                    }, serializer_options, cancellationToken).ConfigureAwait(false);
                }

                File.Move(temporaryPath, path, true);
                MediaCache.Record(MediaCacheKind.LiveChatReplay, videoId, path);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                Logger.Error(exception, $"Failed to cache the live chat replay of '{videoId}': {exception.GetDescription()}");

                try
                {
                    File.Delete(temporaryPath);
                }
                catch
                {
                    // A leftover temporary file is ignored the next time the replay is written.
                }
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