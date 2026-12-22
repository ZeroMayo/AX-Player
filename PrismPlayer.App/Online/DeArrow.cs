// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENSE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using PrismPlayer.App.Extensions;
using osu.Framework.Extensions;
using osu.Framework.Logging;

namespace PrismPlayer.App.Online
{
    /// <summary>
    /// The way the original title of a video without a community submission is shown.
    /// </summary>
    public enum DeArrowTitleCasing
    {
        /// <summary>
        /// The title exactly as the uploader wrote it.
        /// </summary>
        Original,

        /// <summary>
        /// The first word of the title capitalised, with the words written entirely in upper case lowered.
        /// </summary>
        TitleCase,

        /// <summary>
        /// Capitalising the first word of every sentence, with the words written entirely in upper case lowered.
        /// </summary>
        SentenceCase,

        /// <summary>
        /// The title lowered, so a shouting title is at least no longer shouting.
        /// </summary>
        LowerCase,
    }

    /// <summary>
    /// The branding of a video: the title to show and the URL of its (cached) thumbnail.
    /// </summary>
    public sealed record DeArrowBranding(string? Title, string? ThumbnailUrl)
    {
        /// <summary>
        /// Whether the title came from a community submission rather than from YouTube.
        /// </summary>
        public bool HasCommunityTitle { get; init; }

        /// <summary>
        /// The title the community submitted, exactly as it was written, or <c>null</c> when there is no
        /// submission. Kept so the branding can be shown in another casing without asking DeArrow again.
        /// </summary>
        public string? CommunityTitle { get; init; }

        /// <summary>
        /// Whether showing <see cref="Title"/> instead of YouTube's own title tells the user something: either
        /// the community replaced it, or the original title was formatted (a title that is just as clear as it
        /// was is left alone, so callers do not have to re-render rows for nothing).
        /// </summary>
        public bool DisplaysTitle { get; init; }
    }

    /// <summary>
    /// Retrieves community submitted titles and thumbnail timestamps from DeArrow.
    /// </summary>
    /// <remarks>
    /// Every request goes to a hash-prefix endpoint, so neither the exact id of a video nor the timestamp of
    /// its thumbnail is sent to the branding API: the service answers with the submissions of every video that
    /// shares the prefix. A branding always resolves to a title (the formatted original one when nothing was
    /// submitted) and a thumbnail (a cached frame of the video when nothing was submitted), so callers never
    /// have to deal with a partial result.
    /// </remarks>
    public static class DeArrow
    {
        public const string API_BASE_URL = @"https://sponsor.ajay.app/api";
        public const string THUMBNAIL_BASE_URL = @"https://dearrow-thumb.ajay.app/api/v1/getThumbnail";

        public const int MAX_CACHE_SIZE = 256;

        /// <summary>
        /// The number of leading characters of the video id hash the branding endpoint accepts.
        /// </summary>
        public const int HASH_PREFIX_LENGTH = 4;

        private static readonly TimeSpan cached_submission_lifetime = TimeSpan.FromDays(1);
        private static readonly TimeSpan cached_empty_lifetime = TimeSpan.FromMinutes(30);

        private static readonly HttpClient http_client = new HttpClient
        {
            // A slow API must never hold up a list of results, so lookups are given up on quickly.
            Timeout = TimeSpan.FromSeconds(5),
        };

        /// <summary>
        /// A lookup that returned nothing is kept for less time than a lookup that returned a submission, so a
        /// title that the community submits later is eventually picked up.
        /// </summary>
        private static readonly Dictionary<string, CachedBranding> cache = new(StringComparer.Ordinal);
        private static readonly Queue<string> cache_order = new();
        private static readonly object cache_lock = new();

        private static readonly JsonSerializerOptions json_options = new()
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new DeArrowApi.VotesConverter() },
        };

        private static DeArrowTitleCasing titleCasing = DeArrowTitleCasing.TitleCase;
        private static bool filmstripThumbnails = true;

        /// <summary>
        /// Applies the user facing preferences: how an original title is formatted when nothing was submitted
        /// for a video, and whether the cached thumbnails may be used.
        /// </summary>
        public static void Configure(DeArrowTitleCasing casing, bool useFilmstripThumbnails)
        {
            if (titleCasing == casing && filmstripThumbnails == useFilmstripThumbnails)
                return;

            titleCasing = casing;
            filmstripThumbnails = useFilmstripThumbnails;

            // Every cached branding was resolved with the previous preferences.
            ClearCache();
        }

        /// <summary>
        /// Drops every cached result. Intended for tests and for when the preferences change.
        /// </summary>
        public static void ClearCache()
        {
            lock (cache_lock)
            {
                cache.Clear();
                cache_order.Clear();
            }
        }

        /// <summary>
        /// The first <see cref="HASH_PREFIX_LENGTH"/> characters of the lower-case hex SHA-256 hash of a video id.
        /// </summary>
        public static string GetVideoHashPrefix(string videoId)
        {
            ArgumentNullException.ThrowIfNull(videoId);

            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(videoId));
            return Convert.ToHexString(hash, 0, HASH_PREFIX_LENGTH / 2).ToLowerInvariant();
        }

        /// <summary>
        /// Builds the hash-prefix endpoint used by DeArrow's privacy-preserving branding lookup.
        /// </summary>
        public static string BuildBrandingUrl(string videoId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(videoId);
            return $@"{API_BASE_URL}/branding/{GetVideoHashPrefix(videoId)}";
        }

        /// <summary>
        /// Builds the URL of the cached thumbnail of a video. The service generates the thumbnail from the
        /// timestamp the community submitted on its own, so the timestamp is never sent.
        /// </summary>
        public static string BuildThumbnailUrl(string videoId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(videoId);

            return $@"{THUMBNAIL_BASE_URL}"
                   + $@"?videoID={Uri.EscapeDataString(videoId)}"
                   + @"&generateNow=false&tryFarm=true&trySequence=false&quality=medium";
        }

        /// <summary>
        /// Returns the given title in the requested casing.
        /// </summary>
        /// <remarks>
        /// Words written entirely in upper case are lowered: a title shouting is exactly what the community
        /// submissions are there to replace. A word that already has a lower case letter keeps its own casing
        /// ("iPhone"), and the whitespace of the title is never touched, so the title keeps its width.
        /// </remarks>
        public static string ApplyTitleCasing(string title, DeArrowTitleCasing casing)
        {
            if (string.IsNullOrEmpty(title))
                return string.Empty;

            string? decoded = null;

            try
            {
                decoded = HttpUtility.HtmlDecode(title);
            }
            catch
            {
                // A malformed entity simply leaves the title as it is.
            }

            if (!string.IsNullOrEmpty(decoded))
                title = decoded;

            return casing switch
            {
                DeArrowTitleCasing.Original => title,
                DeArrowTitleCasing.LowerCase => title.ToLower(CultureInfo.CurrentCulture),
                DeArrowTitleCasing.SentenceCase => formatWords(title, sentenceCase: true),
                _ => formatWords(title, sentenceCase: false),
            };
        }

        private static string formatWords(string text, bool sentenceCase)
        {
            var builder = new StringBuilder(text.Length + 1);

            bool startOfSentence = true;
            int index = 0;

            while (index < text.Length)
            {
                if (char.IsWhiteSpace(text[index]))
                {
                    // Whitespace is copied as it is: the width of a title never changes.
                    builder.Append(text[index]);
                    index++;
                    continue;
                }

                int end = index;

                while (end + 1 < text.Length && !char.IsWhiteSpace(text[end + 1]))
                    end++;

                string word = text.Substring(index, end - index + 1);
                bool shouting = isUpperCaseWord(word);

                // A word that is not shouting may already be capitalised as it should be ("iPhone"), so only the
                // words that are entirely in upper case are rewritten.
                if (shouting)
                {
                    for (int i = 0; i < word.Length; i++)
                    {
                        if (char.IsLetter(word[i]))
                            builder.Append(lower(word[i]));
                        else
                            builder.Append(word[i]);
                    }

                    startOfSentence = false;
                }
                else
                {
                    for (int i = 0; i < word.Length; i++)
                    {
                        char character = word[i];

                        if (startOfSentence && char.IsLetter(character))
                        {
                            character = upper(character);
                            startOfSentence = false;
                        }
                        else if (startOfSentence && char.IsDigit(character))
                        {
                            startOfSentence = false;
                        }

                        builder.Append(character);
                    }
                }

                // A punctuation mark at the end of a word starts the next sentence.
                if (sentenceCase)
                    startOfSentence = endsSentence(word);

                index = end + 1;
            }

            return builder.ToString();
        }

        private static bool isUpperCaseWord(string word)
        {
            int letters = 0;

            foreach (char character in word)
            {
                if (!char.IsLetter(character))
                    continue;

                if (char.IsLower(character))
                    return false;

                letters++;
            }

            return letters > 1;
        }

        private static bool endsSentence(string word) => word.Length > 0 && word[^1] is '.' or '?' or '!' or '。' or '！' or '？';

        private static char upper(char character)
        {
            string converted = character.ToString().ToUpper(CultureInfo.CurrentCulture);
            return converted.Length > 0 ? converted[0] : character;
        }

        private static char lower(char character)
        {
            string converted = character.ToString().ToLower(CultureInfo.CurrentCulture);
            return converted.Length > 0 ? converted[0] : character;
        }

        /// <summary>
        /// The branding a video receives when the community submitted nothing (or when the lookup failed): the
        /// formatted original title, and the cached frame of the video instead of the original thumbnail.
        /// </summary>
        public static DeArrowBranding GetFallbackBranding(string videoId, string? originalTitle)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(videoId);

            string title = ApplyTitleCasing(originalTitle ?? string.Empty, titleCasing);

            return new DeArrowBranding(title.Length == 0 ? null : title, filmstripThumbnails ? BuildThumbnailUrl(videoId) : null)
            {
                // The formatted title is only worth showing when formatting changed it.
                DisplaysTitle = title.Length > 0 && !string.Equals(title, originalTitle, StringComparison.Ordinal),
            };
        }

        /// <summary>
        /// The branding a video receives when nothing at all is known about it (yet).
        /// </summary>
        public static DeArrowBranding GetEmptyBranding(string videoId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(videoId);

            return new DeArrowBranding(null, filmstripThumbnails ? BuildThumbnailUrl(videoId) : null);
        }

        /// <summary>
        /// Fetches (or reuses) the branding of a video: the title the community submitted (formatted when there
        /// is none) and the URL of the thumbnail to show. Nothing is awaited on the caller's thread.
        /// </summary>
        /// <param name="videoId">The id of the video.</param>
        /// <param name="originalTitle">The title YouTube reports, which is formatted when nothing was submitted.</param>
        /// <returns>The branding of the video, never <c>null</c>.</returns>
        public static async Task<DeArrowBranding> GetBrandingAsync(string videoId, string? originalTitle = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(videoId);

            string cacheKey = getCacheKey(videoId, originalTitle);

            Task<DeArrowBranding>? lookup = null;
            DeArrowBranding? resolved = null;

            lock (cache_lock)
            {
                if (cache.TryGetValue(cacheKey, out CachedBranding? cached))
                {
                    if (cached.IsPending)
                        lookup = cached.Pending!;
                    else if (!cached.IsExpired)
                    {
                        // A branding that was cached somewhere else (by another title or other preferences)
                        // holds the submission the video actually has, which is all that is needed to resolve
                        // the branding for the current preferences.
                        resolved = cached.Branding is { HasCommunityTitle: true } communityBranding
                            ? resolve(GetFallbackBranding(videoId, originalTitle), communityBranding)
                            : cached.Branding!;
                    }
                }

                lookup ??= resolved == null ? startLookup(videoId, originalTitle) : null;
            }

            return resolved ?? await lookup!.ConfigureAwait(false);
        }

        /// <summary>
        /// Starts the lookup of a branding, so showing the video later does not depend on the speed of the API.
        /// </summary>
        public static void WarmUp(string videoId, string? originalTitle = null)
        {
            if (string.IsNullOrWhiteSpace(videoId))
                return;

            string cacheKey = getCacheKey(videoId, originalTitle);

            lock (cache_lock)
            {
                if (cache.TryGetValue(cacheKey, out CachedBranding? cached) && (cached.IsPending || !cached.IsExpired))
                    return;

                startLookup(videoId, originalTitle);
            }
        }

        /// <summary>
        /// Creates the lookup of a branding. Must be called while the cache is locked.
        /// </summary>
        private static Task<DeArrowBranding> startLookup(string videoId, string? originalTitle)
        {
            string cacheKey = getCacheKey(videoId, originalTitle);

            Task<DeArrowBranding> lookup = fetchBrandingAsync(videoId, originalTitle, CancellationToken.None);

            cache[cacheKey] = new CachedBranding(null, DateTimeOffset.MaxValue, lookup);
            cache_order.Enqueue(cacheKey);

            while (cache_order.Count > MAX_CACHE_SIZE)
                cache.Remove(cache_order.Dequeue());

            // The result is announced to the cache as soon as it is resolved, while every caller awaits the
            // same task. (A failed lookup still has to leave the cache, otherwise it would stay pending forever.)
            lookup.ContinueWith(task =>
            {
                publish(cacheKey, lookup, task.Status == TaskStatus.RanToCompletion ? task.Result : GetFallbackBranding(videoId, originalTitle));
            }, TaskScheduler.Default);

            return lookup;
        }

        private static void publish(string cacheKey, Task<DeArrowBranding> lookup, DeArrowBranding branding)
        {
            lock (cache_lock)
            {
                if (!cache.TryGetValue(cacheKey, out CachedBranding? entry) || entry.Pending != lookup)
                    return;

                cache[cacheKey] = new CachedBranding(branding,
                    DateTimeOffset.UtcNow + (branding.HasCommunityTitle ? cached_submission_lifetime : cached_empty_lifetime), null);
            }
        }

        /// <summary>
        /// Loads the thumbnail of a video, falling back to YouTube's own thumbnail.
        /// </summary>
        /// <remarks>
        /// The DeArrow thumbnail service generates the frame on the first request, so it legitimately answers
        /// with "not available yet" (and the farm, the sequence and the generation itself can fail). That must
        /// never leave a row or the player without a thumbnail: whatever the loader returns for the DeArrow URL
        /// is rejected when it is not an image, and the original thumbnail is loaded instead.
        /// </remarks>
        /// <param name="url">The URL the branding asked for (possibly a DeArrow one).</param>
        /// <param name="originalUrl">The URL YouTube reports for the video, or <c>null</c> when there is none.</param>
        /// <param name="load">Loads the bytes behind a URL.</param>
        /// <returns>The bytes of the image to show, or <c>null</c> when neither URL produced one.</returns>
        public static async Task<byte[]?> GetThumbnailBytesAsync(string? url, string? originalUrl, Func<string, Task<byte[]>> load)
        {
            ArgumentNullException.ThrowIfNull(load);

            if (string.IsNullOrWhiteSpace(url))
                return await tryLoad(originalUrl).ConfigureAwait(false);

            byte[]? bytes = await tryLoad(url).ConfigureAwait(false);

            if (bytes != null || string.Equals(url, originalUrl, StringComparison.Ordinal))
                return bytes;

            Logger.Log($@"The DeArrow thumbnail [{url}] is not available; showing YouTube's thumbnail of the video.");
            return await tryLoad(originalUrl).ConfigureAwait(false);

            async Task<byte[]?> tryLoad(string? candidate)
            {
                if (string.IsNullOrWhiteSpace(candidate))
                    return null;

                try
                {
                    byte[] loaded = await load(candidate!).ConfigureAwait(false);
                    return IsImage(loaded) ? loaded : null;
                }
                catch (Exception exception)
                {
                    Logger.Log($@"Failed to load the thumbnail [{candidate}]: {exception.Message}", LoggingTarget.Network, LogLevel.Debug);
                    return null;
                }
            }
        }

        /// <summary>
        /// Whether the bytes are an image of a format the textures can decode (JPEG, PNG, WebP or GIF).
        /// </summary>
        public static bool IsImage(byte[]? bytes)
        {
            if (bytes == null || bytes.Length < 12)
                return false;

            // JPEG
            if (bytes[0] == 0xFF && bytes[1] == 0xD8)
                return true;

            // PNG
            if (bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
                return true;

            // GIF
            if (bytes[0] == 0x47 && bytes[1] == 0x49 && bytes[2] == 0x46)
                return true;

            // RIFF....WEBP
            return bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46
                   && bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50;
        }

        /// <summary>
        /// Warms the thumbnail cache of a video, so its thumbnail is already generated by the time it is shown.
        /// </summary>
        public static void WarmThumbnailCache(string videoId, DeArrowBranding? branding = null)
        {
            if (string.IsNullOrWhiteSpace(videoId) || !filmstripThumbnails)
                return;

            Task.Run(async () =>
            {
                DeArrowBranding resolved = branding ?? await GetBrandingAsync(videoId).ConfigureAwait(false);
                if (string.IsNullOrEmpty(resolved.ThumbnailUrl))
                    return;

                using var request = new HttpRequestMessage(HttpMethod.Get, resolved.ThumbnailUrl);
                request.Headers.UserAgent.ParseAdd(@"AXPlayer");

                using HttpResponseMessage response = await http_client.SendAsync(request).ConfigureAwait(false);
                _ = response.StatusCode;
            }).FireAndForget();
        }

        /// <summary>
        /// The branding of a video that was already resolved, without waiting for a lookup.
        /// </summary>
        public static bool TryGetCachedBranding(string videoId, out DeArrowBranding? branding)
        {
            string prefix = $@"{videoId}";

            lock (cache_lock)
            {
                foreach ((string key, CachedBranding cached) in cache)
                {
                    if (cached.IsPending || cached.IsExpired || cached.Branding == null || !key.StartsWith(prefix, StringComparison.Ordinal))
                        continue;

                    branding = cached.Branding;
                    return true;
                }
            }

            branding = null;
            return false;
        }

        /// <summary>
        /// Carries a branding that was already resolved for the same video over to the current preferences: the
        /// community title (which does not depend on them) is formatted again.
        /// </summary>
        private static DeArrowBranding resolve(DeArrowBranding fallback, DeArrowBranding cached)
        {
            if (cached.CommunityTitle == null)
                return fallback;

            return new DeArrowBranding(ApplyTitleCasing(cached.CommunityTitle, titleCasing), cached.ThumbnailUrl ?? fallback.ThumbnailUrl)
            {
                HasCommunityTitle = true,
                CommunityTitle = cached.CommunityTitle,
                DisplaysTitle = true,
            };
        }

        /// <summary>
        /// A resolved branding with the moment it expires, or the lookup that is still running.
        /// </summary>
        private sealed record CachedBranding(DeArrowBranding? Branding, DateTimeOffset ExpiresAt, Task<DeArrowBranding>? Pending)
        {
            public bool IsPending => Pending != null;

            public bool IsExpired => !IsPending && DateTimeOffset.UtcNow >= ExpiresAt;
        }

        /// <summary>
        /// The key of a branding consists of the video id followed by the preferences it was resolved with, so
        /// every key of a video starts with its id.
        /// </summary>
        private static string getCacheKey(string videoId, string? originalTitle) => $@"{videoId}|{originalTitle}|{(int)titleCasing}|{filmstripThumbnails}";

        private static async Task<DeArrowBranding> fetchBrandingAsync(string videoId, string? originalTitle, CancellationToken cancellationToken)
        {
            DeArrowBranding fallback = GetFallbackBranding(videoId, originalTitle);

            // Without a title to format and without the cached thumbnails, nothing the API answers with could
            // change the result.
            if (!filmstripThumbnails && string.IsNullOrWhiteSpace(originalTitle))
                return fallback;

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, BuildBrandingUrl(videoId));
                request.Headers.UserAgent.ParseAdd(@"AXPlayer");

                using HttpResponseMessage response = await http_client.SendAsync(request, cancellationToken).ConfigureAwait(false);

                // 404 means that nobody submitted anything for any video sharing this hash prefix.
                if (!response.IsSuccessStatusCode)
                    return fallback;

                await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);

                Dictionary<string, DeArrowApi.BrandingResponse>? results = await JsonSerializer.DeserializeAsync<Dictionary<string, DeArrowApi.BrandingResponse>>(
                    responseStream, json_options, cancellationToken).ConfigureAwait(false);

                if (results == null || !results.TryGetValue(videoId, out DeArrowApi.BrandingResponse? result) || result == null)
                    return fallback;

                string? thumbnailUrl = pickThumbnail(videoId, result.Thumbnails);
                string? communityTitle = pickTitle(result.Titles);

                if (communityTitle != null)
                {
                    return new DeArrowBranding(ApplyTitleCasing(communityTitle, titleCasing), thumbnailUrl ?? fallback.ThumbnailUrl)
                    {
                        HasCommunityTitle = true,
                        CommunityTitle = communityTitle,
                        DisplaysTitle = true,
                    };
                }

                return new DeArrowBranding(fallback.Title, thumbnailUrl ?? fallback.ThumbnailUrl);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return fallback;
            }
            catch (Exception exception)
            {
                // DeArrow is an optional enhancement. Network or response failures fall back to YouTube's data.
                Logger.Error(exception, $@"Failed to fetch DeArrow branding for {videoId}: {exception.GetDescription()}");
                return fallback;
            }
        }

        /// <summary>
        /// The best title of a branding, with the filters the DeArrow extension applies: a locked title wins, a
        /// title needs a non-negative score and may not have been downvoted into nothing.
        /// </summary>
        private static string? pickTitle(List<DeArrowApi.TitleSubmission>? submissions)
        {
            string? best = null;
            int bestRank = int.MinValue;

            if (submissions == null)
                return null;

            foreach (DeArrowApi.TitleSubmission submission in submissions)
            {
                if (string.IsNullOrWhiteSpace(submission.Title))
                    continue;

                if (!submission.Locked && (submission.Votes < 0 || submission.Downvotes > 1))
                    continue;

                int rank = submission.Locked ? int.MaxValue : submission.Votes;

                if (rank <= bestRank)
                    continue;

                bestRank = rank;

                // An "original" submission votes for YouTube's own title, so there is nothing to override.
                best = submission.Original ? null : submission.Title;
            }

            return best;
        }

        /// <summary>
        /// The URL of the thumbnail of a branding: the cached frame the community voted for, or the cached
        /// deterministic frame when nothing was submitted. <c>null</c> keeps YouTube's own thumbnail, which is
        /// what an original thumbnail submission votes for.
        /// </summary>
        private static string? pickThumbnail(string videoId, List<DeArrowApi.ThumbnailSubmission>? submissions)
        {
            if (!filmstripThumbnails)
                return null;

            DeArrowApi.ThumbnailSubmission? best = null;
            int bestRank = int.MinValue;

            if (submissions != null)
            {
                foreach (DeArrowApi.ThumbnailSubmission submission in submissions)
                {
                    if (!submission.Locked && (submission.Votes < 1 || submission.Downvotes > 2))
                        continue;

                    int rank = submission.Locked ? int.MaxValue : submission.Votes;

                    if (rank <= bestRank)
                        continue;

                    bestRank = rank;
                    best = submission;
                }
            }

            // An original submission is a vote for YouTube's thumbnail, so the original one is kept.
            if (best is { Original: true })
                return null;

            return BuildThumbnailUrl(videoId);
        }
    }
}
