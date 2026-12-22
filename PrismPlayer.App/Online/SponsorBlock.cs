// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using osu.Framework.Extensions;
using osu.Framework.Logging;

namespace PrismPlayer.App.Online
{
    /// <summary>
    /// Fetches crowd-sourced sponsorship segments from the SponsorBlock API.
    /// </summary>
    /// <remarks>
    /// The API is queried with the first four characters of the SHA-256 hash of the video id, which is how
    /// SponsorBlock keeps the requests (and what they reveal about what the user watches) reasonably private.
    /// </remarks>
    public static class SponsorBlock
    {
        public const string API_BASE_URL = @"https://sponsor.ajay.app/api";

        public const int MAX_CACHE_SIZE = 32;

        /// <summary>
        /// The number of leading characters of the video id hash the API accepts.
        /// </summary>
        public const int HASH_PREFIX_LENGTH = 4;

        private static readonly HttpClient http_client = new HttpClient
        {
            // A slow API must never hold up the start of a video, so lookups are given up on quickly.
            Timeout = TimeSpan.FromSeconds(5),
        };

        private static readonly Dictionary<string, IReadOnlyList<SponsorBlockSegment>> cache = new();
        private static readonly Queue<string> cache_order = new();

        // Chapters are requested with a different query than the skipped segments, so they are cached on their own.
        private static readonly Dictionary<string, IReadOnlyList<VideoChapter>> chapter_cache = new();
        private static readonly Queue<string> chapter_cache_order = new();

        private static readonly object cache_lock = new();

        /// <summary>
        /// Drops every cached result. Used by tests.
        /// </summary>
        public static void ClearCache()
        {
            lock (cache_lock)
            {
                cache.Clear();
                cache_order.Clear();
                chapter_cache.Clear();
                chapter_cache_order.Clear();
            }
        }

        /// <summary>
        /// Stores the segments of an already resolved lookup, so the next lookup of the same video and categories
        /// (for example when the player is created) does not have to hit the network again.
        /// </summary>
        public static void Preload(string videoId, IReadOnlyCollection<SponsorBlockCategory> categories, IReadOnlyList<SponsorBlockSegment> segments)
        {
            if (string.IsNullOrEmpty(videoId) || categories.Count == 0)
                return;

            string cacheKey = getCacheKey(videoId, categories);

            lock (cache_lock)
            {
                if (cache.ContainsKey(cacheKey))
                    return;

                cache[cacheKey] = segments;
                cache_order.Enqueue(cacheKey);

                while (cache_order.Count > MAX_CACHE_SIZE)
                    cache.Remove(cache_order.Dequeue());
            }
        }

        private static string getCacheKey(string videoId, IEnumerable<SponsorBlockCategory> categories)
            => $@"{videoId}:{string.Join(@",", getApiValues(categories))}";

        /// <summary>
        /// Highlights are not a range of the video but a point in it, and the API returns them unordered and unfiltered,
        /// so they are never requested.
        /// </summary>
        private static bool containsPoiHighlight(IEnumerable<SponsorBlockCategory> categories) => categories.Contains(SponsorBlockCategory.PoiHighlight);

        /// <summary>
        /// The categories of a lookup in a fixed order, so that the same selection always produces the same request.
        /// </summary>
        private static IEnumerable<string> getApiValues(IEnumerable<SponsorBlockCategory> categories)
            => categories.Select(c => c.ToApiValue()).Distinct().OrderBy(c => c, StringComparer.Ordinal);

        /// <summary>
        /// The first <see cref="HASH_PREFIX_LENGTH"/> characters of the lower-case hex SHA-256 hash of a video id.
        /// </summary>
        public static string GetVideoHashPrefix(string videoId)
        {
            ArgumentNullException.ThrowIfNull(videoId);

            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(videoId));
            return Convert.ToHexString(hash, 0, HASH_PREFIX_LENGTH / 2).ToLowerInvariant();
        }

        public static string BuildSkipSegmentsUrl(string videoId, IReadOnlyCollection<SponsorBlockCategory> categories)
        {
            ArgumentNullException.ThrowIfNull(videoId);
            ArgumentNullException.ThrowIfNull(categories);

            string categoryList = string.Join(@",", getApiValues(categories).Select(c => $@"""{c}"""));

            return $@"{API_BASE_URL}/skipSegments/{GetVideoHashPrefix(videoId)}"
                   + $@"?categories={Uri.EscapeDataString($@"[{categoryList}]")}"
                   + $@"&actionTypes={Uri.EscapeDataString(@"[""skip"",""mute""]")}";
        }

        /// <summary>
        /// Returns the segments of a video that belong to one of the given categories.
        /// A video without any segments (404 from the API) and any network failure both result in an empty list.
        /// </summary>
        public static async Task<IReadOnlyList<SponsorBlockSegment>> GetSkipSegmentsAsync(string videoId, IReadOnlyCollection<SponsorBlockCategory> categories,
                                                                                           CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(videoId) || categories.Count == 0 || containsPoiHighlight(categories))
                return Array.Empty<SponsorBlockSegment>();

            string cacheKey = getCacheKey(videoId, categories);

            lock (cache_lock)
            {
                if (cache.TryGetValue(cacheKey, out IReadOnlyList<SponsorBlockSegment>? cached))
                    return cached;
            }

            IReadOnlyList<SponsorBlockSegment> segments = await fetchAsync(videoId, categories, cancellationToken).ConfigureAwait(false);

            if (cancellationToken.IsCancellationRequested)
                return segments;

            lock (cache_lock)
            {
                if (!cache.ContainsKey(cacheKey))
                {
                    cache[cacheKey] = segments;
                    cache_order.Enqueue(cacheKey);

                    while (cache_order.Count > MAX_CACHE_SIZE)
                        cache.Remove(cache_order.Dequeue());
                }
            }

            return segments;
        }

        /// <summary>
        /// The request for the chapters of a video. Chapters are their own category and action type, so they are not
        /// part of the selection the viewer makes for the skipped segments.
        /// </summary>
        public static string BuildChaptersUrl(string videoId)
        {
            ArgumentNullException.ThrowIfNull(videoId);

            return $@"{API_BASE_URL}/skipSegments/{GetVideoHashPrefix(videoId)}"
                   + $@"?categories={Uri.EscapeDataString(@"[""chapter""]")}"
                   + $@"&actionTypes={Uri.EscapeDataString(@"[""chapter""]")}";
        }

        /// <summary>
        /// Returns the chapters of a video that the SponsorBlock community submitted, in playback order.
        /// A video without any chapters (404 from the API) and any network failure both result in an empty list.
        /// </summary>
        public static async Task<IReadOnlyList<VideoChapter>> GetChaptersAsync(string videoId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(videoId))
                return Array.Empty<VideoChapter>();

            lock (cache_lock)
            {
                if (chapter_cache.TryGetValue(videoId, out IReadOnlyList<VideoChapter>? cached))
                    return cached;
            }

            IReadOnlyList<VideoChapter> chapters = await fetchChaptersAsync(videoId, cancellationToken).ConfigureAwait(false);

            if (cancellationToken.IsCancellationRequested)
                return chapters;

            lock (cache_lock)
            {
                if (!chapter_cache.ContainsKey(videoId))
                {
                    chapter_cache[videoId] = chapters;
                    chapter_cache_order.Enqueue(videoId);

                    while (chapter_cache_order.Count > MAX_CACHE_SIZE)
                        chapter_cache.Remove(chapter_cache_order.Dequeue());
                }
            }

            return chapters;
        }

        private static async Task<IReadOnlyList<VideoChapter>> fetchChaptersAsync(string videoId, CancellationToken cancellationToken)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, BuildChaptersUrl(videoId));
                request.Headers.UserAgent.ParseAdd(@"AXPlayer");

                using HttpResponseMessage response = await http_client.SendAsync(request, cancellationToken).ConfigureAwait(false);

                // 404 simply means that nobody has submitted a chapter for this video yet.
                if (!response.IsSuccessStatusCode)
                    return Array.Empty<VideoChapter>();

                string json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

                return SponsorBlockChapterParser.ParseChapters(json, videoId);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return Array.Empty<VideoChapter>();
            }
            catch (Exception e)
            {
                Logger.Error(e, $@"Failed to fetch SponsorBlock chapters for {videoId}: {e.GetDescription()}");
                return Array.Empty<VideoChapter>();
            }
        }

        private static async Task<IReadOnlyList<SponsorBlockSegment>> fetchAsync(string videoId, IReadOnlyCollection<SponsorBlockCategory> categories, CancellationToken cancellationToken)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, BuildSkipSegmentsUrl(videoId, categories));
                request.Headers.UserAgent.ParseAdd(@"AXPlayer");

                using HttpResponseMessage response = await http_client.SendAsync(request, cancellationToken).ConfigureAwait(false);

                // 404 simply means that nobody has submitted a segment for this video yet.
                if (!response.IsSuccessStatusCode)
                    return Array.Empty<SponsorBlockSegment>();

                string json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

                return SponsorBlockParser.ParseSegments(json, videoId);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return Array.Empty<SponsorBlockSegment>();
            }
            catch (Exception e)
            {
                Logger.Error(e, $@"Failed to fetch SponsorBlock segments for {videoId}: {e.GetDescription()}");
                return Array.Empty<SponsorBlockSegment>();
            }
        }
    }
}
