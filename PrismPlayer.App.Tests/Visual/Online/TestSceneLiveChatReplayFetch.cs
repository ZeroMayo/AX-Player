// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using PrismPlayer.App.Config;
using PrismPlayer.App.Online;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Configuration;
using osu.Framework.Extensions;
using osu.Framework.Testing;

namespace PrismPlayer.App.Tests.Visual.Online
{
    /// <summary>
    /// Covers reading a full live chat replay out of the paged replay responses.
    /// </summary>
    /// <remarks>
    /// The responses are served by a fake transport that emulates YouTube's pagination, so the scene never
    /// touches the network. It replays the shapes the player relies on: a live chat renderer that advertises a
    /// live continuation next to the replay, pages that are linked through a replay player continuation, a
    /// chain that ends, and messages that carry their own video offset.
    /// </remarks>
    [TestFixture]
    public partial class TestSceneLiveChatReplayFetch : AXPlayerTestScene
    {
        private const string video_id = @"replay-video";

        [Resolved]
        private FrameworkConfigManager frameworkConfig { get; set; } = null!;

        [Resolved]
        private AXPlayerConfigManager localConfig { get; set; } = null!;

        /// <summary>
        /// The app that hosts the scene. It is reached through the runner that executes the scene, because the
        /// scene itself is not part of the app's drawable tree until its test step ran.
        /// </summary>
        private PrismPlayerAppBase? testRunner;

        [SetUp]
        public void SetUp()
        {
            FieldInfo? runnerField = typeof(TestScene).GetField(@"stepRunner", BindingFlags.Instance | BindingFlags.NonPublic);
            testRunner = runnerField?.GetValue(this) as PrismPlayerAppBase;
        }

        [Test]
        public void TestReadsEveryPageOfTheReplay()
        {
            var source = new PageSource(120, 25, 0, 0);
            RecordingHandler handler = createReplayHandler(source);

            IReadOnlyList<LiveChatReplayMessage> messages = fetch(handler);

            AddAssert("every page is requested", () => handler.Requests.Count == 5);
            AddAssert("the messages of every page are returned", () => messages.Count == 120);
            AddAssert("the replay continuation is read", () => handler.Requests.All(request => request.Endpoint == @"live_chat/get_live_chat_replay"));
            AddAssert("the live continuation is not read", () => handler.Requests.All(request => request.Continuation != live_continuation));
            AddAssert("the first message is kept", () => messages[0].Text == textOf(0, 0));
            AddAssert("the last message is kept", () => messages[^1].Text == textOf(4, 24));
            AddAssert("the messages are ordered by their offset", () => isOrdered(messages));
        }

        [Test]
        public void TestReadsTheChatFromTheFirstMessage()
        {
            // The previous request pinned every page to the player position it sent first, so a chain that
            // answers relative to its own position kept returning the same page.
            var source = new PageSource(60, 10, 3, 0);
            RecordingHandler handler = createReplayHandler(source, ignoreRequestedOffset: true);

            IReadOnlyList<LiveChatReplayMessage> messages = fetch(handler);

            AddAssert("the whole chain is read", () => messages.Count == 60);
            AddAssert("the chain is read from the position it starts at", () => handler.Requests[0].PlayerOffsetMs == source.Start * 1000);
            AddAssert("the chain is read to its end", () => handler.Requests.Count == 6);
        }

        [Test]
        public void TestReadsTheItemsOfAResponse()
        {
            var source = new PageSource(24, 8, 0, 0);
            RecordingHandler handler = createReplayHandler(source, renderItems: true);

            IReadOnlyList<LiveChatReplayMessage> messages = fetch(handler);

            AddAssert("the items of every page are returned", () => messages.Count == 24);
        }

        [Test]
        public void TestDropsMessagesThatOverlapTwoPages()
        {
            var source = new PageSource(30, 10, 0, 2);
            RecordingHandler handler = createReplayHandler(source);

            IReadOnlyList<LiveChatReplayMessage> messages = fetch(handler);

            AddAssert("an overlapping message is kept once", () => messages.Count == 30);
            AddAssert("the message of the overlap is the one of the first page", () => messages[10].Text == textOf(1, 0));
        }

        [Test]
        public void TestResolvesTheReplayFromTheWatchPage()
        {
            var source = new PageSource(20, 10, 0, 0);
            RecordingHandler handler = createReplayHandler(source, replayOfTheNextResponseOnly: true);

            IReadOnlyList<LiveChatReplayMessage> messages = fetch(handler);

            AddAssert("the replay is resolved from the watch page", () => handler.Requests.Select(request => request.Endpoint)
                                                                                       .Distinct()
                                                                                       .SequenceEqual(new[] { @"next", @"watch", @"live_chat/get_live_chat_replay" }));
            AddAssert("the whole chat is read", () => messages.Count == 20);
        }

        [Test]
        public void TestRetriesAPageThatFails()
        {
            var source = new PageSource(30, 10, 0, 0);
            RecordingHandler handler = createReplayHandler(source, failures: new[] { 1, 3 });

            IReadOnlyList<LiveChatReplayMessage> messages = fetch(handler);

            AddAssert("the whole chat is read", () => messages.Count == 30);
        }

        [Test]
        public void TestNoReplayIsReturnedForARegularVideo()
        {
            RecordingHandler handler = createReplayHandler(new PageSource(0, 10, 0, 0), hasReplay: false);

            IReadOnlyList<LiveChatReplayMessage> messages = fetch(handler);

            AddAssert("no message is returned", () => messages.Count == 0);
        }

        [Test]
        public void TestEmptyVideoIdIsNotRequested()
        {
            RecordingHandler handler = createReplayHandler(new PageSource(10, 10, 0, 0));

            IReadOnlyList<LiveChatReplayMessage> messages = createApi(handler).GetLiveChatReplayAsync(string.Empty).GetResultSafely();

            AddAssert("no request is sent", () => handler.Requests.Count == 0);
            AddAssert("no message is returned", () => messages.Count == 0);
        }

        private const string live_continuation = @"live-token";

        private const string replay_continuation = @"replay-token";

        /// <summary>
        /// Creates an API whose requests are answered by <paramref name="handler" />. The API itself does not
        /// talk to the network, so the scene is driven by the fake transport alone.
        /// </summary>
        private YouTubeAPI createApi(HttpMessageHandler handler)
        {
            var client = new HttpClient(handler);
            PrismPlayerAppBase app = testRunner ?? throw new InvalidOperationException(@"The runner of the scene was not set up.");

            return new YouTubeAPI(
                app,
                frameworkConfig,
                new GoogleTranslate(app, frameworkConfig),
                localConfig,
                new GoogleOAuth2(localConfig, true),
                false,
                client);
        }

        private IReadOnlyList<LiveChatReplayMessage> fetch(RecordingHandler handler)
        {
            IReadOnlyList<LiveChatReplayMessage> messages = createApi(handler).GetLiveChatReplayAsync(video_id).GetResultSafely();

            AddAssert("the messages are all distinct", () =>
            {
                string[] ids = messages.Select(message => message.Id).ToArray();
                return ids.SequenceEqual(ids.Distinct());
            });

            return messages;
        }

        private static bool isOrdered(IReadOnlyList<LiveChatReplayMessage> messages)
        {
            for (int i = 1; i < messages.Count; i++)
            {
                if (messages[i].OffsetTimeMsec < messages[i - 1].OffsetTimeMsec)
                    return false;
            }

            return true;
        }

        /// <summary>
        /// The text of a message, which also tells which part of the chat it belongs to.
        /// </summary>
        private static string textOf(int page, int index) => $@"page {page} message {index}";

        /// <summary>
        /// Serves the replay the way YouTube does, see <see cref="createPage" />.
        /// </summary>
        /// <param name="source">The chat that is served.</param>
        /// <param name="ignoreRequestedOffset">Whether the pages are answered relative to the position of the
        /// token instead of the requested one, which is what the server does.</param>
        /// <param name="renderItems">Whether the pages render their messages as items as well as actions.</param>
        /// <param name="replayOfTheNextResponseOnly">Whether only the watch page advertises the replay.</param>
        /// <param name="hasReplay">Whether the video has a chat replay at all.</param>
        /// <param name="failures">The numbers of the replay requests that are answered with a server error.</param>
        private static RecordingHandler createReplayHandler(PageSource source, bool ignoreRequestedOffset = false, bool renderItems = false,
                                                            bool replayOfTheNextResponseOnly = false, bool hasReplay = true, int[]? failures = null)
        {
            return new RecordingHandler((requests, request) =>
            {
                string endpoint = request.RequestUri!.AbsolutePath.Split('/').Last();
                JsonElement payload = readPayload(request);

                if (endpoint == @"next")
                {
                    // The live chat renderer offers the live continuation in its content and the replay one
                    // only in a place the player has to prefer, like the buttons of the message input.
                    string replay = replayOfTheNextResponseOnly || !hasReplay ? string.Empty : replay_continuation;

                    return json(@"{""contents"":{""twoColumnWatchNextResults"":{""conversationBar"":{""liveChatRenderer"":" + createLiveChatRenderer(replay) + "}}}");
                }

                if (endpoint == @"watch")
                {
                    string renderer = createLiveChatRenderer(hasReplay ? replay_continuation : string.Empty);

                    return html(@"<html><body><script>var ytInitialData = {""contents"":{""watch"":{""liveChatRenderer"":" + renderer + "}}};</script></body></html>");
                }

                string continuation = getContinuation(payload);
                long playerOffsetMs = getPlayerOffsetMs(payload);

                requests.Add(new ReplayRequest(endpoint, continuation, playerOffsetMs));

                if (failures != null && failures.Contains(requests.Count))
                    return new HttpResponseMessage(HttpStatusCode.InternalServerError);

                if (!hasReplay || continuation == live_continuation)
                    return json(@"{""continuationContents"":{""liveChatContinuation"":{""actions"":[]}}}");

                int page = continuation.StartsWith(@"replay-", StringComparison.Ordinal)
                    ? int.Parse(continuation.Substring(@"replay-".Length), CultureInfo.InvariantCulture)
                    : source.Start / source.PerPage;

                // A page is answered relative to the position of its token, so the requested position is only a
                // hint unless the server is emulated as one that honours it.
                long responsePositionMs = ignoreRequestedOffset ? page * source.PerPage * 1000 : playerOffsetMs;

                return json(createPage(source, page, responsePositionMs, renderItems));
            });
        }

        /// <summary>
        /// Creates the <c>liveChatRenderer</c> of a video, which carries the replay continuation of its chat.
        /// </summary>
        private static string createLiveChatRenderer(string replayContinuation)
        {
            return $$"""
                     {
                       "continuations": [ { "liveChatPlayerStateContinuationData": { "playerOffsetMs": 0 } } ],
                       "initialContent": { "message": { "simpleText": "Live chat replay is on." } },
                       "actions": [
                         { "replaceChatItemAction": { "replacementItem": { "liveChatModeChangeMessageRenderer": { "message": { "runs": [ { "text": "Members only" } ] } } } } },
                         { "addChatItemAction": { "item": { "liveChatViewerEngagementMessageRenderer": { "id": "bootstrap", "message": { "runs": [ { "text": "Live chat replay is on." } ] } } } } },
                         { "updateLiveChatPollAction": { "pollRenderer": { "liveChatPollContinuationData": { "continuation": "{{live_continuation}}" } } } },
                         { "liveChatContinuationCommand": { "token": "{{replayContinuation}}" } }
                       ],
                       "continuationContents": {
                         "liveChatContinuation": {
                           "continuations": [ { "timedContinuationData": { "continuation": "{{live_continuation}}", "timeoutMs": 5000 } } ]
                         }
                       },
                       "isReplay": true
                     }
                     """;
        }

        /// <summary>
        /// Creates a replay page. Every message carries its own offset, and the page links to the next one
        /// through a replay player continuation, which is not one of the continuation types of a live chat.
        /// </summary>
        private static string createPage(PageSource source, int page, long responsePositionMs, bool renderItems)
        {
            // The first token of a video points at the start the chain was created for; every following token
            // points at the first message the player has not seen yet.
            int first = page == source.Start / source.PerPage ? source.Start : page * source.PerPage;

            int last = Math.Min(first + source.PerPage, source.Total);

            var builder = new StringBuilder();
            builder.Append(@"{""continuationContents"":{""liveChatContinuation"":{""actions"":[");

            for (int index = first; index < last; index++)
            {
                if (index > first)
                    builder.Append(',');

                builder.Append(createReplayAction(index, source.PerPage));
            }

            builder.Append(@"],");

            if (renderItems)
            {
                builder.Append(@"""items"":[");

                // The items repeat the messages of the actions, which the player has to keep only once.
                for (int index = first; index < last; index++)
                {
                    if (index > first)
                        builder.Append(',');

                    builder.Append(createTextRenderer(index, source.PerPage));
                }

                builder.Append(@"],");
            }

            builder.Append($@"""continuations"":[{{""liveChatReplayPlayerStateContinuationData"":{{""playerOffsetMs"":{responsePositionMs.ToString(CultureInfo.InvariantCulture)},""timeoutMs"":5000}}}}]");

            // A page moves on to the first message the player has not seen yet, which repeats the overlap of the
            // pages. A chain that repeats no message moves on after the last one of a full page.
            int nextFirst = last - source.Overlap;

            if (nextFirst < first)
                nextFirst = last;

            if (nextFirst < source.Total)
                builder.Append($@",{{""liveChatReplayContinuationData"":{{""continuation"":""replay-{nextFirst / source.PerPage}"",""time"":0}}}}");

            builder.Append(@",""isReplay"":true}}}");

            return builder.ToString();
        }

        private static string createReplayAction(int index, int perPage)
            => $@"{{""replayChatItemAction"":{{""actions"":[{{""addChatItemAction"":{{""item"":{createTextRenderer(index, perPage)}}}}}],""videoOffsetTimeMsec"":""{index * 1000}""}}}}";

        private static string createTextRenderer(int index, int perPage)
            => $@"{{""liveChatTextMessageRenderer"":{{""id"":""{index}"",""authorName"":{{""simpleText"":""Retsi""}},""message"":{{""runs"":[{{""text"":""{textOf(index / perPage, index % perPage)}""}}]}}}}}}";

        private static JsonElement readPayload(HttpRequestMessage request)
        {
            if (request.Content == null)
                return default;

            // The transport is called from the update thread, where blocking on a task is safe.
            string body = request.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            return body.Length == 0 ? default : JsonDocument.Parse(body).RootElement;
        }

        private static string getContinuation(JsonElement payload)
            => payload.ValueKind == JsonValueKind.Object && payload.TryGetProperty(@"continuation", out JsonElement continuation)
                ? continuation.GetString() ?? string.Empty
                : string.Empty;

        private static long getPlayerOffsetMs(JsonElement payload)
        {
            if (payload.ValueKind != JsonValueKind.Object
                || !payload.TryGetProperty(@"currentPlayerState", out JsonElement playerState)
                || !playerState.TryGetProperty(@"playerOffsetMs", out JsonElement offset))
                return 0;

            return long.Parse(offset.GetString() ?? @"0", CultureInfo.InvariantCulture);
        }

        private static HttpResponseMessage json(string body) => new(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, @"application/json"),
        };

        private static HttpResponseMessage html(string body) => new(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, @"text/html"),
        };

        private sealed record ReplayRequest(string Endpoint, string Continuation, long PlayerOffsetMs);

        /// <summary>
        /// The chat that the fake transport serves, as pages of <see cref="PerPage" /> messages starting at
        /// <see cref="Start" />, with <see cref="Overlap" /> messages repeated by each following page.
        /// </summary>
        private sealed class PageSource
        {
            public int Total { get; }
            public int PerPage { get; }
            public int Start { get; }
            public int Overlap { get; }

            public PageSource(int total, int perPage, int start, int overlap)
            {
                Total = total;
                PerPage = perPage;
                Start = start;
                Overlap = overlap;
            }
        }

        private class RecordingHandler : HttpMessageHandler
        {
            private readonly Func<List<ReplayRequest>, HttpRequestMessage, HttpResponseMessage> responder;

            public List<ReplayRequest> Requests { get; } = new();

            public RecordingHandler(Func<List<ReplayRequest>, HttpRequestMessage, HttpResponseMessage> responder) => this.responder = responder;

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
                => Task.FromResult(responder(Requests, request));
        }
    }
}
