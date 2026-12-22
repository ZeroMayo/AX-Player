// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using PrismPlayer.App.Online;
using NUnit.Framework;
using osu.Framework.Platform;
using osu.Framework.Testing;

namespace PrismPlayer.App.Tests.Visual.Online
{
    /// <summary>
    /// Covers storing live chat replays in the content addressed media cache and reading them back.
    /// </summary>
    [TestFixture]
    public partial class TestSceneLiveChatReplayCache : AXPlayerTestScene
    {
        private TemporaryNativeStorage storage = null!;

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("create isolated cache storage", () =>
            {
                MediaCache.Reset();
                storage = new TemporaryNativeStorage(@"live-chat-replay-cache-test");
                MediaCache.Initialise(storage);
            });
        }

        [TearDownSteps]
        public void TearDownSteps()
        {
            AddStep("dispose the cache storage", () =>
            {
                MediaCache.Reset();
                storage?.Dispose();
            });
        }

        [Test]
        public void TestReplayIsSavedInTheContentAddressedFolder()
        {
            const string video_id = "cached-video";
            IReadOnlyList<LiveChatReplayMessage> messages = createMessages();

            AddStep("save a replay", () => LiveChatReplayCache.SaveAsync(video_id, messages).GetAwaiter().GetResult());

            AddAssert("the replay is stored as files/<sha256>", () =>
            {
                if (!MediaCache.TryGetFile(MediaCacheKind.LiveChatReplay, video_id, out string path))
                    return false;

                string expectedHash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

                return File.Exists(path)
                       && string.Equals(Path.GetDirectoryName(path), storage.GetFullPath(MediaCache.FILES_DIRECTORY), StringComparison.OrdinalIgnoreCase)
                       && Path.GetFileName(path) == expectedHash;
            });

            AddAssert("the replay is read back unchanged", () =>
            {
                IReadOnlyList<LiveChatReplayMessage> cached = LiveChatReplayCache.TryGetAsync(video_id).GetAwaiter().GetResult();

                return cached != null
                       && cached.Count == messages.Count
                       && cached[0].Id == messages[0].Id
                       && cached[0].Kind == messages[0].Kind
                       && cached[0].OffsetTimeMsec == messages[0].OffsetTimeMsec
                       && cached[0].AuthorName == messages[0].AuthorName
                       && cached[0].AuthorChannelId == messages[0].AuthorChannelId
                       && cached[0].AuthorPhotoUrl == messages[0].AuthorPhotoUrl
                       && cached[0].Text == messages[0].Text
                       && cached[0].AmountText == messages[0].AmountText
                       && cached[0].Segments.Count == 2
                       && cached[0].Segments[0].Kind == LiveChatReplayTextSegmentKind.Emoji
                       && cached[0].Segments[0].ImageUrl == "https://example.com/emoji.png"
                       && cached[0].Segments[0].IsCustomEmoji
                       && cached[0].Segments[1].Text == messages[0].Segments[1].Text
                       && cached[0].Badges.Count == 1
                       && cached[0].Badges[0].Label == "Member (1 year)"
                       && cached[0].Badges[0].IconUrl == "https://example.com/badge.png"
                       && cached[1].Text == messages[1].Text;
            });
        }

        [Test]
        public void TestCachedReplayIsIndexed()
        {
            const string video_id = "indexed-video";

            AddStep("save a replay", () => LiveChatReplayCache.SaveAsync(video_id, createMessages()).GetAwaiter().GetResult());

            AddAssert("the replay is indexed", () => MediaCache.TryGetFile(MediaCacheKind.LiveChatReplay, video_id, out string cachedPath)
                                       && string.Equals(Path.GetDirectoryName(cachedPath), storage.GetFullPath(MediaCache.FILES_DIRECTORY), StringComparison.OrdinalIgnoreCase));

            AddAssert("the cache statistics include the replay", () => MediaCache.GetStatistics().LengthByKind.ContainsKey(MediaCacheKind.LiveChatReplay));
        }

        [Test]
        public void TestEmptyReplayIsNotCached()
        {
            const string video_id = "no-replay-video";

            AddStep("save an empty replay", () => LiveChatReplayCache.SaveAsync(video_id, Array.Empty<LiveChatReplayMessage>()).GetAwaiter().GetResult());

            AddAssert("nothing is read back", () => !MediaCache.TryGetFile(MediaCacheKind.LiveChatReplay, video_id, out _)
                                       && LiveChatReplayCache.TryGetAsync(video_id).GetAwaiter().GetResult() == null);
        }

        [Test]
        public void TestExpiredReplayIsIgnored()
        {
            const string video_id = "expired-video";

            AddStep("save a replay", () => LiveChatReplayCache.SaveAsync(video_id, createMessages()).GetAwaiter().GetResult());
            AddStep("age the cached replay", () =>
            {
                if (MediaCache.TryGetFile(MediaCacheKind.LiveChatReplay, video_id, out string path))
                    File.SetLastWriteTimeUtc(path, DateTime.UtcNow - TimeSpan.FromDays(2));
            });

            AddAssert("the stale replay is not reused", () => LiveChatReplayCache.TryGetAsync(video_id).GetAwaiter().GetResult() == null);
        }

        [Test]
        public void TestCorruptReplayIsIgnored()
        {
            const string video_id = "corrupt-video";

            AddStep("write a corrupt cache file", () => MediaCache.StoreAsync(MediaCacheKind.LiveChatReplay, video_id, Encoding.UTF8.GetBytes("{ not json")).GetAwaiter().GetResult());

            AddAssert("the corrupt replay is not used", () => LiveChatReplayCache.TryGetAsync(video_id).GetAwaiter().GetResult() == null);
            AddAssert("the corrupt entry is removed", () => !MediaCache.TryGetFile(MediaCacheKind.LiveChatReplay, video_id, out _));
        }

        private static IReadOnlyList<LiveChatReplayMessage> createMessages() => new[]
        {
            new LiveChatReplayMessage
            {
                Id = "message-1",
                Kind = LiveChatReplayMessageKind.Text,
                OffsetTimeMsec = 5000,
                AuthorName = "Author",
                AuthorChannelId = "channel-id",
                AuthorPhotoUrl = "https://example.com/photo.png",
                Text = ":clapping_hands: hello",
                AmountText = "$5.00",
                Segments = new[]
                {
                    new LiveChatReplayTextSegment
                    {
                        Kind = LiveChatReplayTextSegmentKind.Emoji,
                        Text = ":clapping_hands:",
                        ImageUrl = "https://example.com/emoji.png",
                        IsCustomEmoji = true,
                    },
                    new LiveChatReplayTextSegment
                    {
                        Kind = LiveChatReplayTextSegmentKind.Text,
                        Text = " hello",
                    },
                },
                Badges = new[]
                {
                    new LiveChatReplayBadge
                    {
                        Label = "Member (1 year)",
                        IconUrl = "https://example.com/badge.png",
                    },
                },
            },
            new LiveChatReplayMessage
            {
                Id = "message-2",
                Kind = LiveChatReplayMessageKind.ViewerEngagement,
                OffsetTimeMsec = 15000,
                Text = "Live chat replay is on.",
            },
        };
    }
}
