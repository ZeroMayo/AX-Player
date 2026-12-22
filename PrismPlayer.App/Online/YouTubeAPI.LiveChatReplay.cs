// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using osu.Framework.Extensions;
using osu.Framework.Logging;

namespace PrismPlayer.App.Online
{
    public partial class YouTubeAPI
    {
        private const string web_client_version = @"2.20260101.00.00";
        private const string web_user_agent = @"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

        /// <summary>
        /// Upper bound for the replay continuations. A page holds up to a few hundred messages, so this covers
        /// chats of any realistic length while a broken continuation chain cannot keep the player fetching
        /// forever.
        /// </summary>
        private const int live_chat_replay_max_pages = 2000;

        /// <summary>
        /// A replay page stops at its end instead of asking for the next one, so a failed request is retried
        /// before the rest of the chat would be lost.
        /// </summary>
        private const int live_chat_replay_request_attempts = 3;

        private static readonly string[] continuation_data_names =
        {
            @"reloadContinuationData",
            @"replayContinuationData",
            @"invalidationContinuationData",
            @"timedContinuationData",
            @"liveChatReplayContinuationData",
        };

        /// <summary>
        /// Fetches the full live chat replay of a video, ordered by the video offset at which each message appeared.
        /// </summary>
        /// <remarks>
        /// Returns an empty list when the video has no live chat replay (which is the case for regular uploads
        /// and for streams whose chat replay has expired).
        /// </remarks>
        public async Task<IReadOnlyList<LiveChatReplayMessage>> GetLiveChatReplayAsync(string videoId, CancellationToken cancellationToken = default)
        {
            var messages = new List<LiveChatReplayMessage>();

            if (string.IsNullOrWhiteSpace(videoId))
                return messages;

            var seenIds = new HashSet<string>(StringComparer.Ordinal);

            try
            {
                // A replay continuation can start at any point of the stream, so the pages have to be read from
                // the first message of the video until the chain ends. Asking for the offset the chain was created
                // with keeps the server from keeping the original position, which previously returned the same
                // first page over and over while an offset of zero asked to jump back to the start.
                long anchorOffsetMs = 0;

                foreach (string continuation in await findLiveChatReplayContinuationsAsync(videoId, cancellationToken).ConfigureAwait(false))
                {
                    string? current = continuation;
                    long offsetMs = anchorOffsetMs;

                    for (int page = 0; page < live_chat_replay_max_pages; page++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        JsonDocument? document = await sendLiveChatReplayPageAsync(current, offsetMs, cancellationToken).ConfigureAwait(false);

                        if (document == null)
                            break;

                        using (document)
                        {
                            if (!document.RootElement.TryGetProperty("continuationContents", out JsonElement continuationContents)
                                || continuationContents.ValueKind != JsonValueKind.Object
                                || !continuationContents.TryGetProperty("liveChatContinuation", out JsonElement liveChatContinuation))
                            {
                                Logger.Log($@"The live chat replay page of '{videoId}' returned no chat (response: {describeElement(document.RootElement)}).",
                                    LoggingTarget.Network);
                                break;
                            }

                            // The replay actions carry the offset of every message themselves. The items are read
                            // as well, because a response that renders an item only through the actions of its
                            // continuation command would otherwise lose that message.
                            if (liveChatContinuation.TryGetProperty("actions", out JsonElement actions))
                                addMessages(messages, actions, seenIds);

                            if (liveChatContinuation.TryGetProperty("items", out JsonElement items))
                                addMessages(messages, items, seenIds);

                            current = findReplayContinuation(liveChatContinuation, out long nextOffsetMs);

                            if (string.IsNullOrEmpty(current))
                                break;

                            if (nextOffsetMs > offsetMs)
                                anchorOffsetMs = Math.Max(anchorOffsetMs, nextOffsetMs);

                            // The requested offset is only taken as a hint: the server answers relative to the
                            // position the token actually points at, so the furthest position reached is kept.
                            offsetMs = anchorOffsetMs;
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                Logger.Error(exception, $@"Failed to fetch the live chat replay for video '{videoId}': {exception.GetDescription()}");
            }

            // The replay chain is chronological, so ordering by offset restores it even when playback started
            // in the middle of the video and the pages had to be extended towards the start.
            messages.Sort(static (a, b) => a.OffsetTimeMsec.CompareTo(b.OffsetTimeMsec));

            if (messages.Count == 0)
                Logger.Log($@"No live chat replay of '{videoId}' was found.", LoggingTarget.Network);

            return messages;
        }

        /// <summary>
        /// Adds the messages of a page to <paramref name="messages" />, skipping the ones that were already
        /// collected because consecutive pages overlap at their edges.
        /// </summary>
        private static void addMessages(List<LiveChatReplayMessage> messages, JsonElement element, HashSet<string> seenIds)
        {
            foreach (LiveChatReplayMessage message in LiveChatReplayParser.Parse(element))
            {
                if (!string.IsNullOrEmpty(message.Id) && !seenIds.Add(message.Id))
                    continue;

                messages.Add(message);
            }
        }

        /// <summary>
        /// Requests a replay page at the given position of the video, retrying a failed request because the rest
        /// of the chat could not be reached through the continuation that page would have returned.
        /// </summary>
        private async Task<JsonDocument?> sendLiveChatReplayPageAsync(string continuation, long playerOffsetMs, CancellationToken cancellationToken)
        {
            for (int attempt = 1; attempt <= live_chat_replay_request_attempts; attempt++)
            {
                JsonDocument? document = await sendInnertubeRequestAsync(@"live_chat/get_live_chat_replay", new
                {
                    context = createWebContext(),
                    continuation,
                    currentPlayerState = new
                    {
                        playerOffsetMs = playerOffsetMs.ToString(CultureInfo.InvariantCulture),
                    },
                }, cancellationToken).ConfigureAwait(false);

                if (document != null)
                    return document;

                if (attempt < live_chat_replay_request_attempts)
                {
                    Logger.Log($@"Retrying the live chat replay page at {playerOffsetMs}ms (attempt {attempt + 1} of {live_chat_replay_request_attempts}).",
                        LoggingTarget.Network);

                    await Task.Delay(TimeSpan.FromMilliseconds(250 * attempt), cancellationToken).ConfigureAwait(false);
                }
            }

            return null;
        }

        /// <summary>
        /// Finds the continuation that continues the replay from the last shown message.
        /// </summary>
        /// <remarks>
        /// The continuations of a replay response are chained to each other. When the chain advertises a player
        /// continuation, the position it points at is returned through <paramref name="playerOffsetMs" /> so the
        /// next page is read from there; otherwise the position stays at zero and the token is followed as is.
        /// </remarks>
        private static string? findReplayContinuation(JsonElement liveChatContinuation, out long playerOffsetMs)
        {
            playerOffsetMs = 0;

            if (liveChatContinuation.TryGetProperty("continuations", out JsonElement continuations)
                && continuations.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement continuation in continuations.EnumerateArray())
                {
                    if (!continuation.TryGetProperty("liveChatReplayPlayerStateContinuationData", out JsonElement playerState)
                        || playerState.ValueKind != JsonValueKind.Object)
                        continue;

                    playerOffsetMs = readPlayerOffsetMs(playerState);
                }
            }

            return findContinuation(liveChatContinuation);
        }

        /// <summary>
        /// Reads the position of the video a replay player state points at, in milliseconds.
        /// </summary>
        internal static long readPlayerOffsetMs(JsonElement playerState)
        {
            if (!playerState.TryGetProperty("playerOffsetMs", out JsonElement offset))
                return 0;

            switch (offset.ValueKind)
            {
                case JsonValueKind.Number when offset.TryGetInt64(out long number):
                    return Math.Max(0, number);

                case JsonValueKind.String when long.TryParse(offset.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed):
                    return Math.Max(0, parsed);

                default:
                    return 0;
            }
        }

        /// <summary>
        /// Collects the continuations that can open the chat replay of a video.
        /// </summary>
        /// <remarks>
        /// The live chat renderer offers the replay in its initial content while the buttons of the message
        /// input advertise a live continuation, so the renderer is searched for the replay continuation first
        /// and the rest of the response is only used as a fallback. A replay continuation is also collected
        /// from the watch page, since the initial data of the player does not always carry one.
        /// </remarks>
        private async Task<IReadOnlyList<string>> findLiveChatReplayContinuationsAsync(string videoId, CancellationToken cancellationToken)
        {
            var candidates = new List<string>();

            void add(string? continuation)
            {
                if (string.IsNullOrEmpty(continuation))
                    return;

                if (!candidates.Contains(continuation, StringComparer.Ordinal))
                    candidates.Add(continuation);
            }

            using (JsonDocument? document = await sendInnertubeRequestAsync(@"next", new
            {
                videoId,
                context = createWebContext(),
            }, cancellationToken).ConfigureAwait(false))
            {
                if (document != null)
                {
                    JsonElement? liveChatRenderer = findProperty(document.RootElement, @"liveChatRenderer");

                    if (liveChatRenderer != null)
                    {
                        add(findProperty(liveChatRenderer.Value, @"liveChatContinuation") is { } liveChatContinuation
                                ? findReplayContinuation(liveChatContinuation, out _)
                                : null);

                        add(findContinuation(liveChatRenderer.Value));
                    }

                    add(findContinuation(document.RootElement));
                }
            }

            add(await resolveContinuationFromWatchPageAsync(videoId, cancellationToken).ConfigureAwait(false));

            if (candidates.Count == 0)
                Logger.Log($@"None of the live chat continuations of '{videoId}' was found.", LoggingTarget.Network);

            return candidates;
        }

        /// <summary>
        /// Some chat replays are only advertised in the watch page's initial data, so this is used
        /// as an additional candidate for the innertube "next" response.
        /// </summary>
        private async Task<string?> resolveContinuationFromWatchPageAsync(string videoId, CancellationToken cancellationToken)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, $@"https://www.youtube.com/watch?v={videoId}&hl=en&gl=US");
                request.Headers.TryAddWithoutValidation(@"User-Agent", web_user_agent);
                request.Headers.TryAddWithoutValidation(@"Accept-Language", @"en-US,en;q=0.9");

                using HttpResponseMessage response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);

                if (!response.IsSuccessStatusCode)
                    return null;

                string html = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                const string renderer_key = "\"liveChatRenderer\"";
                int rendererIndex = html.IndexOf(renderer_key, StringComparison.Ordinal);

                if (rendererIndex < 0)
                    return null;

                int objectStart = html.IndexOf('{', rendererIndex + renderer_key.Length);

                if (objectStart < 0)
                    return null;

                string? json = extractBalancedJson(html, objectStart);

                if (json == null)
                    return null;

                using JsonDocument document = JsonDocument.Parse(json);

                return findProperty(document.RootElement, @"liveChatContinuation") is { } liveChatContinuation
                    ? findReplayContinuation(liveChatContinuation, out _)
                    : findContinuation(document.RootElement);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                Logger.Error(exception, $@"Failed to resolve the live chat replay continuation from the watch page: {exception.GetDescription()}");
                return null;
            }
        }

        /// <summary>
        /// Extracts a complete JSON object starting at <paramref name="start" /> from an HTML document.
        /// </summary>
        private static string? extractBalancedJson(string text, int start)
        {
            int depth = 0;
            bool inString = false;
            bool escaped = false;

            for (int i = start; i < text.Length; i++)
            {
                char character = text[i];

                if (inString)
                {
                    if (escaped)
                        escaped = false;
                    else if (character == '\\')
                        escaped = true;
                    else if (character == '"')
                        inString = false;

                    continue;
                }

                switch (character)
                {
                    case '"':
                        inString = true;
                        break;

                    case '{':
                        depth++;
                        break;

                    case '}':
                        depth--;

                        if (depth == 0)
                            return text.Substring(start, i - start + 1);

                        break;
                }
            }

            return null;
        }

        private async Task<JsonDocument?> sendInnertubeRequestAsync(string endpoint, object payload, CancellationToken cancellationToken, bool authenticate = false)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, $@"https://www.youtube.com/youtubei/v1/{endpoint}?prettyPrint=false");

                request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, @"application/json");
                request.Headers.TryAddWithoutValidation(@"User-Agent", web_user_agent);
                request.Headers.TryAddWithoutValidation(@"Accept-Language", @"en-US,en;q=0.9");
                request.Headers.TryAddWithoutValidation(@"X-Youtube-Client-Name", @"1");
                request.Headers.TryAddWithoutValidation(@"X-Youtube-Client-Version", web_client_version);

                if (authenticate && googleOAuth2.SignedIn.Value)
                {
                    string accessToken = googleOAuth2.GetAccessToken();

                    request.Headers.TryAddWithoutValidation(@"Authorization", $@"Bearer {accessToken}");
                    request.Headers.TryAddWithoutValidation(@"X-Goog-AuthUser", @"0");
                    request.Headers.TryAddWithoutValidation(@"X-Youtube-Bootstrap-Logged-In", @"true");
                    request.Headers.TryAddWithoutValidation(@"Origin", @"https://www.youtube.com");
                }

                using HttpResponseMessage response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);

                if (!response.IsSuccessStatusCode)
                {
                    Logger.Log($@"Innertube request to '{endpoint}' failed with status code {(int)response.StatusCode}.", LoggingTarget.Network);
                    return null;
                }

                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);

                return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                Logger.Error(exception, $@"Innertube request to '{endpoint}' failed: {exception.GetDescription()}");
                return null;
            }
        }

        private static object createWebContext() => new
        {
            client = new
            {
                clientName = @"WEB",
                clientVersion = web_client_version,
                hl = @"en",
                gl = @"US",
            },
        };

        private static JsonElement? findProperty(JsonElement element, string propertyName)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.Object:
                    if (element.TryGetProperty(propertyName, out JsonElement value))
                        return value;

                    foreach (JsonProperty property in element.EnumerateObject())
                    {
                        JsonElement? result = findProperty(property.Value, propertyName);

                        if (result != null)
                            return result;
                    }

                    break;

                case JsonValueKind.Array:
                    foreach (JsonElement child in element.EnumerateArray())
                    {
                        JsonElement? result = findProperty(child, propertyName);

                        if (result != null)
                            return result;
                    }

                    break;
            }

            return null;
        }

        private static string? findContinuation(JsonElement element)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.Object:
                    foreach (string dataName in continuation_data_names)
                    {
                        if (element.TryGetProperty(dataName, out JsonElement data)
                            && data.ValueKind == JsonValueKind.Object
                            && data.TryGetProperty("continuation", out JsonElement continuation)
                            && continuation.ValueKind == JsonValueKind.String)
                        {
                            string? token = continuation.GetString();

                            if (!string.IsNullOrEmpty(token))
                                return token;
                        }
                    }

                    if (element.TryGetProperty("continuationCommand", out JsonElement command)
                        && command.ValueKind == JsonValueKind.Object
                        && command.TryGetProperty("token", out JsonElement commandToken)
                        && commandToken.ValueKind == JsonValueKind.String)
                    {
                        string? token = commandToken.GetString();

                        if (!string.IsNullOrEmpty(token))
                            return token;
                    }

                    foreach (JsonProperty property in element.EnumerateObject())
                    {
                        string? result = findContinuation(property.Value);

                        if (!string.IsNullOrEmpty(result))
                            return result;
                    }

                    break;

                case JsonValueKind.Array:
                    foreach (JsonElement child in element.EnumerateArray())
                    {
                        string? result = findContinuation(child);

                        if (!string.IsNullOrEmpty(result))
                            return result;
                    }

                    break;
            }

            return null;
        }
    }
}
