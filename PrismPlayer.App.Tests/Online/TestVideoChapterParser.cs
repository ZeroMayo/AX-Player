// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using PrismPlayer.App.Online;
using NUnit.Framework;

namespace PrismPlayer.App.Tests.Online
{
    [TestFixture]
    public class TestVideoChapterParser
    {
        [TestCase(@"0:10", 10)]
        [TestCase(@"1:00", 60)]
        [TestCase(@"12:34", 754)]
        [TestCase(@"1:02:03", 3723)]
        [TestCase(@"0:00", 0)]
        [TestCase(@" 0:05 ", 5)]
        public void TestParseTimestamp(string value, double expected)
        {
            Assert.That(VideoChapterParser.ParseTimestamp(value), Is.EqualTo(expected));
        }

        [TestCase(@"")]
        [TestCase(null)]
        [TestCase(@"abc")]
        [TestCase(@"0")]
        [TestCase(@"-1:30")]
        [TestCase(@"1:2:3:4")]
        [TestCase(@"1::30")]
        [TestCase(@"+1:30")]
        [TestCase(@"99999999999999999999:00")]
        public void TestParseTimestampRejectsInvalidInput(string value)
        {
            Assert.That(VideoChapterParser.ParseTimestamp(value), Is.Null);
        }

        [Test]
        public void TestParseDescriptionChapters()
        {
            const string description =
                "이 영상은 챕터로 나뉘어 있습니다.\n"
                + "0:00 [인트로]\n"
                + "0:10 [챕터 이름]\n"
                + "1:05 두 번째 챕터\n"
                + "10:30 - 마지막 챕터\n";

            IReadOnlyList<VideoChapter> chapters = VideoChapterParser.ParseDescription(description);

            Assert.That(chapters.Select(c => c.Start), Is.EqualTo(new double[] { 0, 10, 65, 630 }));
            Assert.That(chapters.Select(c => c.Title), Is.EqualTo(new[] { @"인트로", @"챕터 이름", @"두 번째 챕터", @"마지막 챕터" }));
            Assert.That(chapters.All(c => c.Source == VideoChapterSource.Description), Is.True);
        }

        [Test]
        public void TestParseDescriptionKeepsBracketsInsideTitle()
        {
            const string description = "0:00 Intro\n0:10 [Live] Part (1)\n";

            IReadOnlyList<VideoChapter> chapters = VideoChapterParser.ParseDescription(description);

            // Only the outer brackets are the separators, the ones the title uses itself stay.
            Assert.That(chapters[1].Title, Is.EqualTo(@"[Live] Part (1)"));
        }

        [Test]
        public void TestParseDescriptionIgnoresTimestampsInsideSentences()
        {
            // A timestamp that starts a line but has no name of its own is a link into the video, not a chapter.
            const string description = "0:00\n0:30\n1:00\n1:30\n";

            Assert.That(VideoChapterParser.ParseDescription(description), Is.Empty);
        }

        [Test]
        public void TestParseDescriptionNeedsAtLeastTwoChapters()
        {
            // A lone timestamp is a link, and marking it as a chapter would be a guess.
            Assert.That(VideoChapterParser.ParseDescription(@"Watch the best part at" + "\n" + @"2:15 here"), Is.Empty);
            Assert.That(VideoChapterParser.ParseDescription(@"2:15 here"), Is.Empty);
        }

        [Test]
        public void TestParseDescriptionIgnoresDecreasingTimestamps()
        {
            const string description = "0:00 A\n1:00 B\n0:30 C\n2:00 D\n";

            IReadOnlyList<VideoChapter> chapters = VideoChapterParser.ParseDescription(description);

            Assert.That(chapters.Select(c => c.Title), Is.EqualTo(new[] { @"A", @"B", @"D" }));
        }

        [Test]
        public void TestParseDescriptionHandlesWindowsLineEndings()
        {
            IReadOnlyList<VideoChapter> chapters = VideoChapterParser.ParseDescription("0:00 A\r\n0:30 B\r\n");

            Assert.That(chapters.Select(c => c.Title), Is.EqualTo(new[] { @"A", @"B" }));
        }

        [Test]
        public void TestParseDescriptionWithoutInput()
        {
            Assert.That(VideoChapterParser.ParseDescription(null), Is.Empty);
            Assert.That(VideoChapterParser.ParseDescription(@"") , Is.Empty);
        }

        [Test]
        public void TestMergePrefersSponsorBlockButKeepsMissingTitles()
        {
            var description = new List<VideoChapter>
            {
                new VideoChapter { Start = 0, Title = @"Intro", Source = VideoChapterSource.Description },
                new VideoChapter { Start = 60, Title = @"Body", Source = VideoChapterSource.Description },
            };

            var sponsorBlock = new List<VideoChapter>
            {
                // The same chapter as the description names, only moved and renamed by the community.
                new VideoChapter { Start = 0.4, Title = @"Cold open", Source = VideoChapterSource.SponsorBlock },
                // A chapter of its own that the description does not mention.
                new VideoChapter { Start = 300, Title = @"Ending", Source = VideoChapterSource.SponsorBlock },
                // A chapter part of the description already covers, but without a name.
                new VideoChapter { Start = 60.2, Title = @"", Source = VideoChapterSource.SponsorBlock },
            };

            IReadOnlyList<VideoChapter> merged = VideoChapterParser.Merge(description, sponsorBlock);

            Assert.That(merged.Select(c => c.Start), Is.EqualTo(new[] { 0.4, 60.2, 300 }));
            Assert.That(merged.Select(c => c.Title), Is.EqualTo(new[] { @"Cold open", @"Body", @"Ending" }));
            Assert.That(merged[0].Source, Is.EqualTo(VideoChapterSource.SponsorBlock));
            Assert.That(merged[1].Source, Is.EqualTo(VideoChapterSource.SponsorBlock));
        }

        [Test]
        public void TestMergeWithoutOneSource()
        {
            var description = new List<VideoChapter> { new VideoChapter { Start = 5, Title = @"A" } };
            var sponsorBlock = new List<VideoChapter> { new VideoChapter { Start = 1, Title = @"B" } };

            Assert.That(VideoChapterParser.Merge(description, null), Is.EqualTo(description));
            Assert.That(VideoChapterParser.Merge(null, null), Is.Empty);

            // A single source is still sorted, so the dots always come in playback order.
            IReadOnlyList<VideoChapter> merged = VideoChapterParser.Merge(new[] { description[0], sponsorBlock[0] }, null);
            Assert.That(merged.Select(c => c.Start), Is.EqualTo(new double[] { 1, 5 }));
        }

        [Test]
        public void TestParseSponsorBlockChapters()
        {
            const string json =
                "[{\"videoID\":\"other\",\"segments\":[{\"segment\":[0,5],\"description\":\"Wrong video\",\"category\":\"chapter\",\"actionType\":\"chapter\"}]},"
                + "{\"videoID\":\"dQw4w9WgXcQ\",\"segments\":["
                + "{\"segment\":[65.5,120],\"description\":\"Second\",\"category\":\"chapter\",\"actionType\":\"chapter\"},"
                + "{\"segment\":[0,10],\"description\":\" First \",\"category\":\"chapter\",\"actionType\":\"chapter\"},"
                + "{\"segment\":[10,10],\"description\":\"Empty\",\"category\":\"chapter\",\"actionType\":\"chapter\"},"
                + "{\"segment\":[-1,10],\"description\":\"Negative\",\"category\":\"chapter\",\"actionType\":\"chapter\"}"
                + "]}]";

            IReadOnlyList<VideoChapter> chapters = SponsorBlockChapterParser.ParseChapters(json, @"dQw4w9WgXcQ");

            Assert.That(chapters.Select(c => c.Start), Is.EqualTo(new double[] { 0, 65.5 }));
            Assert.That(chapters.Select(c => c.Title), Is.EqualTo(new[] { @"First", @"Second" }));
            Assert.That(chapters.All(c => c.Source == VideoChapterSource.SponsorBlock), Is.True);
        }

        [Test]
        public void TestParseSponsorBlockChaptersWithoutDescription()
        {
            const string json = "[{\"videoID\":\"v\",\"segments\":[{\"segment\":[0,10],\"category\":\"chapter\",\"actionType\":\"chapter\"}]}]";

            IReadOnlyList<VideoChapter> chapters = SponsorBlockChapterParser.ParseChapters(json, @"v");

            // A chapter without a name is still somewhere the viewer can jump to.
            Assert.That(chapters, Has.Count.EqualTo(1));
            Assert.That(chapters[0].Title, Is.Empty);
        }

        [TestCase(null)]
        [TestCase(@""    )]
        [TestCase(@"not json")]
        [TestCase(@"[]")]
        [TestCase(@"[{""videoID"":""dQw4w9WgXcQ""}]")]
        public void TestParseSponsorBlockChaptersWithoutSegments(string json)
        {
            Assert.That(SponsorBlockChapterParser.ParseChapters(json, @"dQw4w9WgXcQ"), Is.Empty);
        }

        [Test]
        public void TestBuildChaptersUrl()
        {
            string url = SponsorBlock.BuildChaptersUrl(@"dQw4w9WgXcQ");

            Assert.That(url, Does.StartWith(@"https://sponsor.ajay.app/api/skipSegments/5f6b?categories="));
            Assert.That(url, Does.Contain(Uri.EscapeDataString(@"[""chapter""]")));
            Assert.That(url, Does.Contain(@"?categories=" + Uri.EscapeDataString(@"[""chapter""]") + @"&actionTypes=" + Uri.EscapeDataString(@"[""chapter""]")));
        }

        [Test]
        public void TestChaptersRequestIsNotTheSegmentsRequest()
        {
            // Chapters are their own category, so they never take part in the segments that are skipped.
            string chaptersUrl = SponsorBlock.BuildChaptersUrl(@"dQw4w9WgXcQ");
            string segmentsUrl = SponsorBlock.BuildSkipSegmentsUrl(@"dQw4w9WgXcQ", SponsorBlockCategoryExtensions.ALL);

            Assert.That(chaptersUrl, Is.Not.EqualTo(segmentsUrl));
        }
    }
}
