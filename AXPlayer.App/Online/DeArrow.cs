// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENSE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using osu.Framework.Extensions;
using osu.Framework.Logging;

namespace AXPlayer.App.Online
{
    /// <summary>
    /// Retrieves community submitted titles and thumbnail timestamps from DeArrow.
    /// </summary>
    public static class DeArrow
    {
        public const string API_BASE_URL = @"https://sponsor.ajay.app/api";
        public const string THUMBNAIL_BASE_URL = @"https://dearrow-thumb.ajay.app/api/v1/getThumbnail";
        public const int MAX_CACHE_SIZE = 64;

        private static readonly HttpClient http_client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        private static readonly Dictionary<string, DeArrowBranding?> cache = new(StringComparer.Ordinal);
        private static readonly Queue<string> cache_order = new();
        private static readonly object cache_lock = new();

        private static readonly JsonSerializerOptions json_options = new() { PropertyNameCaseInsensitive = true };

        public sealed record DeArrowBranding(string? Title, string? ThumbnailUrl);

        private sealed class BrandingResponse
        {
            [JsonPropertyName("titles")]
            public List<TitleSubmission>? Titles { get; set; }

            [JsonPropertyName("thumbnails")]
            public List<ThumbnailSubmission>? Thumbnails { get; set; }
        }

        private sealed class TitleSubmission
        {
            [JsonPropertyName("title")]
            public string? Title { get; set; }

            [JsonPropertyName("votes")]
            public int Votes { get; set; }

            [JsonPropertyName("locked")]
            public bool Locked { get; set; }
        }

        private sealed class ThumbnailSubmission
        {
            [JsonPropertyName("timestamp")]
            public double? Timestamp { get; set; }

            [JsonPropertyName("original")]
            public bool Original { get; set; }

            [JsonPropertyName("votes")]
            public int Votes { get; set; }

            [JsonPropertyName("locked")]
            public bool Locked { get; set; }
        }

        /// <summary>
        /// Fetches trusted community branding. A four-character hash prefix is used so the lookup does not send
        /// the exact YouTube video id to the branding API.
        /// </summary>
        public static async Task<DeArrowBranding?> GetBrandingAsync(string videoId, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(videoId);

            lock (cache_lock)
            {
                if (cache.TryGetValue(videoId, out DeArrowBranding? cached))
                    return cached;
            }

            DeArrowBranding? branding = await fetchBrandingAsync(videoId, cancellationToken).ConfigureAwait(false);

            if (!cancellationToken.IsCancellationRequested)
            {
                lock (cache_lock)
                {
                    if (!cache.ContainsKey(videoId))
                    {
                        cache[videoId] = branding;
                        cache_order.Enqueue(videoId);

                        while (cache_order.Count > MAX_CACHE_SIZE)
                            cache.Remove(cache_order.Dequeue());
                    }
                }
            }

            return branding;
        }

        /// <summary>
        /// Builds the hash-prefix endpoint used by DeArrow's privacy-preserving branding lookup.
        /// </summary>
        public static string BuildBrandingUrl(string videoId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(videoId);
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(videoId));
            string prefix = Convert.ToHexString(hash, 0, 2).ToLowerInvariant();
            return $@"{API_BASE_URL}/branding/{prefix}";
        }

        /// <summary>
        /// Builds the URL for a cached thumbnail generated from a DeArrow timestamp submission.
        /// </summary>
        public static string BuildThumbnailUrl(string videoId, double timestamp)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(videoId);
            return $@"{THUMBNAIL_BASE_URL}?videoID={Uri.EscapeDataString(videoId)}&time={timestamp.ToString("R", System.Globalization.CultureInfo.InvariantCulture)}";
        }

        /// <summary>
        /// Drops cached results. Intended for tests.
        /// </summary>
        public static void ClearCache()
        {
            lock (cache_lock)
            {
                cache.Clear();
                cache_order.Clear();
            }
        }

        private static async Task<DeArrowBranding?> fetchBrandingAsync(string videoId, CancellationToken cancellationToken)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, BuildBrandingUrl(videoId));
                request.Headers.UserAgent.ParseAdd(@"AXPlayer/1.0 (DeArrow integration)");

                using HttpResponseMessage response = await http_client.SendAsync(request, cancellationToken).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                    return null;

                await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
                Dictionary<string, BrandingResponse>? results = await JsonSerializer.DeserializeAsync<Dictionary<string, BrandingResponse>>(
                    responseStream, json_options, cancellationToken).ConfigureAwait(false);

                if (results == null || !results.TryGetValue(videoId, out BrandingResponse? result))
                    return null;

                string? title = result.Titles?.Find(submission => (submission.Locked || submission.Votes >= 0)
                                                                   && !string.IsNullOrWhiteSpace(submission.Title))?.Title;
                ThumbnailSubmission? thumbnail = result.Thumbnails?.Find(submission => submission.Locked || submission.Votes >= 0);
                string? thumbnailUrl = thumbnail is { Original: false, Timestamp: double timestamp }
                    ? BuildThumbnailUrl(videoId, timestamp)
                    : null;

                return title is null && thumbnailUrl is null ? null : new DeArrowBranding(title, thumbnailUrl);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return null;
            }
            catch (Exception exception)
            {
                // DeArrow is an optional enhancement. Network or response failures leave YouTube's original branding in place.
                Logger.Error(exception, $@"Failed to fetch DeArrow branding for {videoId}: {exception.GetDescription()}");
                return null;
            }
        }
    }
}
