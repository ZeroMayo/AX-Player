// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using PrismPlayer.App.Online;
using NUnit.Framework;

namespace PrismPlayer.App.Tests.Online
{
    [TestFixture]
    public class TestSponsorBlock
    {
        [TestCase(@"dQw4w9WgXcQ", @"5f6b")]
        [TestCase(@"", @"e3b0")]
        [TestCase(@"jNQXAC9IVRw", @"6745")]
        public void TestHashPrefix(string videoId, string expectedPrefix)
        {
            Assert.That(SponsorBlock.GetVideoHashPrefix(videoId), Is.EqualTo(expectedPrefix));
        }

        [Test]
        public void TestBuildSkipSegmentsUrl()
        {
            string url = SponsorBlock.BuildSkipSegmentsUrl(@"dQw4w9WgXcQ", new[] { SponsorBlockCategory.Sponsor, SponsorBlockCategory.Intro });

            // The category list is sent as a JSON array, url escaped.
            Assert.That(url, Does.StartWith(@"https://sponsor.ajay.app/api/skipSegments/5f6b?categories="));
            Assert.That(url, Does.Contain(Uri.EscapeDataString(@"[""intro"",""sponsor""]")));
            Assert.That(url, Does.Contain(Uri.EscapeDataString(@"[""skip"",""mute""]")));
        }

        [Test]
        public void TestBuildSkipSegmentsUrlIsStable()
        {
            // The same selection in a different order must produce the same request, so the cache can be reused.
            Assert.That(
                SponsorBlock.BuildSkipSegmentsUrl(@"dQw4w9WgXcQ", new[] { SponsorBlockCategory.Intro, SponsorBlockCategory.Sponsor }),
                Is.EqualTo(SponsorBlock.BuildSkipSegmentsUrl(@"dQw4w9WgXcQ", new[] { SponsorBlockCategory.Sponsor, SponsorBlockCategory.Intro })));
        }

        [Test]
        public void TestParseCategories()
        {
            Assert.That(SponsorBlockCategoryExtensions.ParseCategories(null), Is.Empty);
            Assert.That(SponsorBlockCategoryExtensions.ParseCategories(string.Empty), Is.Empty);
            Assert.That(SponsorBlockCategoryExtensions.ParseCategories(@" , ,"), Is.Empty);

            // Unknown names are ignored, the order is the one the settings use, and duplicates do not repeat.
            var parsed = SponsorBlockCategoryExtensions.ParseCategories(@"outro, unknown, sponsor,sponsor , music_offtopic");

            Assert.That(parsed, Is.EqualTo(new[] { SponsorBlockCategory.Sponsor, SponsorBlockCategory.Outro, SponsorBlockCategory.MusicOfftopic }));
        }

        [Test]
        public void TestPoiHighlightIsNeverSelected()
        {
            // poi_highlight returns unfiltered segment data, so it must not be requested even when it is stored.
            Assert.That(SponsorBlockCategoryExtensions.ParseCategories(@"poi_highlight,sponsor"), Is.EqualTo(new[] { SponsorBlockCategory.Sponsor }));
            Assert.That(SponsorBlockCategoryExtensions.ALL, Does.Not.Contain(SponsorBlockCategory.PoiHighlight));
        }

        [Test]
        public void TestFormatCategoriesRoundTrips()
        {
            var categories = new[] { SponsorBlockCategory.Sponsor, SponsorBlockCategory.Filler };
            string formatted = SponsorBlockCategoryExtensions.FormatCategories(categories);

            // Formatting keeps the order it is given, parsing returns the order the settings offer.
            Assert.That(formatted, Is.EqualTo(@"sponsor,filler"));
            Assert.That(SponsorBlockCategoryExtensions.ParseCategories(formatted), Is.EqualTo(categories));
        }

        private const string api_example = """
        [{"videoID":"dQw4w9WgXcQ","segments":[{"segment":[0,31.861],"UUID":"00000000-0000-0000-0000-000000000000","category":"sponsor","videoDuration":213,"actionType":"skip","locked":0,"votes":1,"description":""},{"segment":[31.861,45.5],"UUID":"11111111-0000-0000-0000-000000000000","category":"intro","videoDuration":213,"actionType":"skip","locked":0,"votes":0,"description":""}],"hash":"5f6b"}]
        """;

        [Test]
        public void TestParseSegments()
        {
            var segments = SponsorBlockParser.ParseSegments(api_example, @"dQw4w9WgXcQ");

            Assert.That(segments, Has.Count.EqualTo(2));

            Assert.That(segments[0].Category, Is.EqualTo(SponsorBlockCategory.Sponsor));
            Assert.That(segments[0].ActionType, Is.EqualTo(SponsorBlockActionType.Skip));
            Assert.That(segments[0].Start, Is.EqualTo(0).Within(0.001));
            Assert.That(segments[0].End, Is.EqualTo(31.861).Within(0.001));
            Assert.That(segments[0].Duration, Is.EqualTo(31.861).Within(0.001));
            Assert.That(segments[0].ShouldSkip, Is.True);
            Assert.That(segments[0].Uuid, Is.EqualTo(@"00000000-0000-0000-0000-000000000000"));
            Assert.That(segments[0].Description, Is.Null.Or.Empty);

            Assert.That(segments[1].Category, Is.EqualTo(SponsorBlockCategory.Intro));
        }

        [Test]
        public void TestSegmentContains()
        {
            var segment = SponsorBlockParser.ParseSegments(api_example, @"dQw4w9WgXcQ")[0];

            Assert.That(segment.Contains(0), Is.True);
            Assert.That(segment.Contains(31.86), Is.True);

            // The end of the segment is the first moment outside of it.
            Assert.That(segment.Contains(31.861), Is.False);
            Assert.That(segment.Contains(-1), Is.False);
        }

        [Test]
        public void TestParseSegmentsOfOtherVideoIsEmpty()
        {
            // The API answers with every video sharing the hash prefix, so the segments of others must not leak in.
            Assert.That(SponsorBlockParser.ParseSegments(api_example, @"jNQXAC9IVRw"), Is.Empty);
        }

        [TestCase("")]
        [TestCase("null")]
        [TestCase("not json")]
        [TestCase("{}")]
        [TestCase("[]")]
        public void TestParseSegmentsWithoutData(string json)
        {
            Assert.That(SponsorBlockParser.ParseSegments(json, @"dQw4w9WgXcQ"), Is.Empty);
        }

        [Test]
        public void TestParseSegmentsDropsInvalidSegments()
        {
            const string json = """
            [{"videoID":"dQw4w9WgXcQ","segments":[{"segment":[10,5],"category":"sponsor","actionType":"skip"},{"segment":[-2,5],"category":"sponsor","actionType":"skip"},{"segment":[1],"category":"sponsor","actionType":"skip"},{"segment":[5,10],"category":"sponsor","actionType":"skip"}]}]
            """;

            var segments = SponsorBlockParser.ParseSegments(json, @"dQw4w9WgXcQ");

            Assert.That(segments, Has.Count.EqualTo(1));
            Assert.That(segments[0].Start, Is.EqualTo(5));
        }

        [Test]
        public void TestParseSegmentsOfUnknownCategoryIsDropped()
        {
            // A category this build does not know about cannot be skipped, so the segment is ignored rather than crashing the load.
            const string json = """
            [{"videoID":"dQw4w9WgXcQ","segments":[{"segment":[5,10],"category":"some_future_category","actionType":"skip"}]}]
            """;

            Assert.That(SponsorBlockParser.ParseSegments(json, @"dQw4w9WgXcQ"), Is.Empty);
        }

        [Test]
        public void TestParseMuteSegment()
        {
            const string json = """
            [{"videoID":"dQw4w9WgXcQ","segments":[{"segment":[5,10],"category":"music_offtopic","actionType":"mute"}]}]
            """;

            var segments = SponsorBlockParser.ParseSegments(json, @"dQw4w9WgXcQ");

            Assert.That(segments, Has.Count.EqualTo(1));
            Assert.That(segments[0].ActionType, Is.EqualTo(SponsorBlockActionType.Mute));
            Assert.That(segments[0].ShouldSkip, Is.False);
            Assert.That(segments[0].Category, Is.EqualTo(SponsorBlockCategory.MusicOfftopic));
        }

        [Test]
        public void TestParseUnknownActionTypeAsSkip()
        {
            // An action this build does not know about is treated as a plain skip rather than failing the response.
            const string json = """
            [{"videoID":"dQw4w9WgXcQ","segments":[{"segment":[5,10],"category":"sponsor","actionType":"some_future_action"}]}]
            """;

            var segments = SponsorBlockParser.ParseSegments(json, @"dQw4w9WgXcQ");

            Assert.That(segments, Has.Count.EqualTo(1));
            Assert.That(segments[0].ActionType, Is.EqualTo(SponsorBlockActionType.Skip));
        }

        [Test]
        public void TestPoiHighlightIsNeverRequested()
        {
            // Highlights are points rather than ranges, and the API returns them unordered, so asking for them would
            // produce segments that cannot be skipped correctly.
            Assert.That(SponsorBlock.BuildSkipSegmentsUrl(@"dQw4w9WgXcQ", new[] { SponsorBlockCategory.PoiHighlight, SponsorBlockCategory.Sponsor }),
                        Does.Not.Contain(@"poi_highlight"));

            Assert.That(SponsorBlock.GetSkipSegmentsAsync(@"dQw4w9WgXcQ", new[] { SponsorBlockCategory.PoiHighlight }).GetAwaiter().GetResult(), Is.Empty);
        }

        [Test]
        public void TestAllCategoriesAreMapped()
        {
            // Every category must survive a round trip through the configuration and have a name to show.
            foreach (SponsorBlockCategory category in Enum.GetValues<SponsorBlockCategory>())
            {
                Assert.That(SponsorBlockCategoryExtensions.FromApiValue(category.ToApiValue()), Is.EqualTo(category));
                Assert.That(category.GetLocalisableName().ToString(), Is.Not.Empty);
            }
        }

        [Test]
        public void TestCacheReturnsPreloadedSegments()
        {
            SponsorBlock.ClearCache();

            var preloaded = new[] { SponsorBlockParser.ParseSegments(api_example, @"dQw4w9WgXcQ")[0] };
            SponsorBlock.Preload(@"dQw4w9WgXcQ", new[] { SponsorBlockCategory.Sponsor }, preloaded);

            // No network access is needed (or attempted) for a video that was preloaded with the same categories.
            var segments = SponsorBlock.GetSkipSegmentsAsync(@"dQw4w9WgXcQ", new[] { SponsorBlockCategory.Sponsor }).GetAwaiter().GetResult();

            Assert.That(segments.Single(), Is.SameAs(preloaded[0]));

            SponsorBlock.ClearCache();
        }
    }
}
