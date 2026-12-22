// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using PrismPlayer.App.Config;
using PrismPlayer.App.Online;
using NUnit.Framework;

namespace PrismPlayer.App.Tests.Online
{
    [TestFixture]
    public class TestDeArrow
    {
        [SetUp]
        public void SetUp()
        {
            // Every test starts from the defaults the application ships with.
            DeArrow.Configure(DeArrowTitleCasing.TitleCase, true);
            DeArrow.ClearCache();
        }

        [TearDown]
        public void TearDown()
        {
            DeArrow.Configure(DeArrowTitleCasing.TitleCase, true);
            DeArrow.ClearCache();
        }

        [TestCase(@"dQw4w9WgXcQ", @"5f6b")]
        [TestCase(@"", @"e3b0")]
        [TestCase(@"jNQXAC9IVRw", @"6745")]
        public void TestHashPrefix(string videoId, string expectedPrefix)
        {
            Assert.That(DeArrow.GetVideoHashPrefix(videoId), Is.EqualTo(expectedPrefix));
        }

        [Test]
        public void TestHashPrefixHidesTheVideoId()
        {
            string url = DeArrow.BuildBrandingUrl(@"dQw4w9WgXcQ");

            Assert.That(url, Is.EqualTo(@"https://sponsor.ajay.app/api/branding/5f6b"));
            Assert.That(url, Does.Not.Contain(@"dQw4w9WgXcQ"));
        }

        [Test]
        public void TestBuildThumbnailUrlNeverSendsATimestamp()
        {
            string url = DeArrow.BuildThumbnailUrl(@"dQw4w9WgXcQ");

            Assert.That(url, Does.StartWith(DeArrow.THUMBNAIL_BASE_URL));
            Assert.That(url, Does.Contain(@"videoID=dQw4w9WgXcQ"));

            // The farm returns the frame the community voted for (or the generated one) on its own.
            Assert.That(url, Does.Contain(@"tryFarm=true"));
            Assert.That(url, Does.Contain(@"generateNow=false"));
            Assert.That(url, Does.Not.Contain(@"time="));
        }

        [Test]
        public void TestVideoIdIsEscaped()
        {
            Assert.That(DeArrow.BuildThumbnailUrl(@"a&b=c"), Does.Contain(@"videoID=a%26b%3Dc"));
        }

        [TestCase(@"i am a normal title", DeArrowTitleCasing.Original, @"i am a normal title")]
        [TestCase(@"i am a normal title", DeArrowTitleCasing.TitleCase, @"I am a normal title")]
        [TestCase(@"i am a normal title", DeArrowTitleCasing.SentenceCase, @"I am a normal title")]
        [TestCase(@"i am a normal title", DeArrowTitleCasing.LowerCase, @"i am a normal title")]
        [TestCase(@"McDonald's best burger", DeArrowTitleCasing.TitleCase, @"McDonald's best burger")]
        [TestCase(@"McDonald's best burger", DeArrowTitleCasing.LowerCase, @"mcdonald's best burger")]
        public void TestApplyTitleCasing(string title, DeArrowTitleCasing casing, string expected)
        {
            Assert.That(DeArrow.ApplyTitleCasing(title, casing), Is.EqualTo(expected));
        }

        [Test]
        public void TestShoutingWordsAreLowered()
        {
            // A title shouting is what the community submissions exist to replace, so the words that are
            // entirely in upper case are lowered. Only the first word of the title is then capitalised again,
            // as the words of a title are written in lower case.
            Assert.That(DeArrow.ApplyTitleCasing(@"THIS IS A LOUD TITLE", DeArrowTitleCasing.TitleCase), Is.EqualTo(@"this is A loud title"));
            Assert.That(DeArrow.ApplyTitleCasing(@"THIS IS A LOUD TITLE", DeArrowTitleCasing.LowerCase), Is.EqualTo(@"this is a loud title"));
        }

        [Test]
        public void TestExistingCasingIsKept()
        {
            // A word that has a lower case letter keeps its own casing ("iPhone"), only the first word of the
            // title is capitalised.
            Assert.That(DeArrow.ApplyTitleCasing(@"the iPhone review", DeArrowTitleCasing.TitleCase), Is.EqualTo(@"The iPhone review"));
            Assert.That(DeArrow.ApplyTitleCasing(@"the iPhone review", DeArrowTitleCasing.SentenceCase), Is.EqualTo(@"The iPhone review"));
        }

        [Test]
        public void TestSingleLetterWordsAreNotShouting()
        {
            // "A" is a word of a single letter, lowering it would break the title.
            Assert.That(DeArrow.ApplyTitleCasing(@"A B C", DeArrowTitleCasing.TitleCase), Is.EqualTo(@"A B C"));
            Assert.That(DeArrow.ApplyTitleCasing(@"A B C", DeArrowTitleCasing.LowerCase), Is.EqualTo(@"a b c"));
        }

        [Test]
        public void TestSentenceCaseStartsEverySentence()
        {
            Assert.That(DeArrow.ApplyTitleCasing(@"one. two! three? four", DeArrowTitleCasing.SentenceCase), Is.EqualTo(@"One. Two! Three? Four"));
        }

        [Test]
        public void TestWhitespaceIsPreserved()
        {
            // The width of a title never changes, so the whitespace around it is copied as it is.
            Assert.That(DeArrow.ApplyTitleCasing(@"  spaced   out  ", DeArrowTitleCasing.TitleCase), Is.EqualTo(@"  Spaced   out  "));
            Assert.That(DeArrow.ApplyTitleCasing(@"  spaced   out  ", DeArrowTitleCasing.SentenceCase), Is.EqualTo(@"  Spaced   out  "));
        }

        [Test]
        public void TestEmptyTitleStaysEmpty()
        {
            Assert.That(DeArrow.ApplyTitleCasing(string.Empty, DeArrowTitleCasing.TitleCase), Is.Empty);
            Assert.That(DeArrow.ApplyTitleCasing(null!, DeArrowTitleCasing.SentenceCase), Is.Empty);
        }

        [Test]
        public void TestFallbackBrandingFormatstheTitle()
        {
            DeArrowBranding branding = DeArrow.GetFallbackBranding(@"dQw4w9WgXcQ", @"a loud TITLE");

            Assert.That(branding.Title, Is.EqualTo(@"A loud title"));
            Assert.That(branding.ThumbnailUrl, Is.EqualTo(DeArrow.BuildThumbnailUrl(@"dQw4w9WgXcQ")));
            Assert.That(branding.HasCommunityTitle, Is.False);
            Assert.That(branding.DisplaysTitle, Is.True);
        }

        [Test]
        public void TestFallbackBrandingKeepsATitleThatIsAlreadyFine()
        {
            // A title the formatting formula would not change must not be reported as something to display.
            DeArrowBranding branding = DeArrow.GetFallbackBranding(@"dQw4w9WgXcQ", @"A Fine Title");

            Assert.That(branding.Title, Is.EqualTo(@"A Fine Title"));
            Assert.That(branding.DisplaysTitle, Is.False);
        }

        [Test]
        public void TestFallbackBrandingRespectsThePreferences()
        {
            DeArrow.Configure(DeArrowTitleCasing.Original, false);
            DeArrowBranding branding = DeArrow.GetFallbackBranding(@"dQw4w9WgXcQ", @"a loud TITLE");

            Assert.That(branding.Title, Is.EqualTo(@"a loud TITLE"));
            Assert.That(branding.DisplaysTitle, Is.False);

            // With the generated thumbnails turned off, YouTube's own thumbnail is kept.
            Assert.That(branding.ThumbnailUrl, Is.Null);
        }

        [Test]
        public void TestFallbackBrandingWithoutATitle()
        {
            DeArrowBranding branding = DeArrow.GetFallbackBranding(@"dQw4w9WgXcQ", null);

            Assert.That(branding.Title, Is.Null);
            Assert.That(branding.DisplaysTitle, Is.False);
        }

        [Test]
        public void TestCachedBrandingIsNotReportedBeforeTheLookupFinishes()
        {
            // Nothing was resolved yet, so the lists must keep YouTube's data and wait for the lookup.
            Assert.That(DeArrow.TryGetCachedBranding(@"dQw4w9WgXcQ", out DeArrowBranding? branding), Is.False);
            Assert.That(branding, Is.Null);
        }

        [Test]
        public void TestConfigureDropsTheCache()
        {
            DeArrow.Configure(DeArrowTitleCasing.SentenceCase, true);
            Assert.That(DeArrow.GetFallbackBranding(@"dQw4w9WgXcQ", @"a loud TITLE").Title, Is.EqualTo(@"A loud title"));

            DeArrow.Configure(DeArrowTitleCasing.TitleCase, true);
            Assert.That(DeArrow.GetFallbackBranding(@"dQw4w9WgXcQ", @"a loud TITLE").Title, Is.EqualTo(@"a loud title"));

            DeArrow.Configure(DeArrowTitleCasing.Original, true);
            Assert.That(DeArrow.GetFallbackBranding(@"dQw4w9WgXcQ", @"a loud TITLE").Title, Is.EqualTo(@"a loud TITLE"));
        }

        [Test]
        public void TestEmptyBrandingKeepsYoutubeThumbnailWhenFilmstripIsOff()
        {
            DeArrow.Configure(DeArrowTitleCasing.TitleCase, false);
            Assert.That(DeArrow.GetEmptyBranding(@"dQw4w9WgXcQ").ThumbnailUrl, Is.Null);
            Assert.That(DeArrow.GetEmptyBranding(@"dQw4w9WgXcQ").Title, Is.Null);
        }

        [Test]
        public void TestCasingModeMapsToTitleCasing()
        {
            Assert.That(DeArrowTitleCasingMode.Original.ToTitleCasing(), Is.EqualTo(DeArrowTitleCasing.Original));
            Assert.That(DeArrowTitleCasingMode.TitleCase.ToTitleCasing(), Is.EqualTo(DeArrowTitleCasing.TitleCase));
            Assert.That(DeArrowTitleCasingMode.SentenceCase.ToTitleCasing(), Is.EqualTo(DeArrowTitleCasing.SentenceCase));
            Assert.That(DeArrowTitleCasingMode.LowerCase.ToTitleCasing(), Is.EqualTo(DeArrowTitleCasing.LowerCase));
        }

        [Test]
        public void TestInvalidVideoIdIsRejected()
        {
            Assert.Throws<ArgumentException>(() => DeArrow.GetVideoHashPrefix(null!));
            Assert.Throws<ArgumentException>(() => DeArrow.BuildBrandingUrl(@" "));
            Assert.Throws<ArgumentException>(() => DeArrow.BuildThumbnailUrl(string.Empty));
        }

        [Test]
        public void TestOnlyImagesAreAccepted()
        {
            // The DeArrow thumbnail service answers with JSON (or an error page) while the frame is generated.
            Assert.That(DeArrow.IsImage(jpeg_bytes), Is.True);
            Assert.That(DeArrow.IsImage(png_bytes), Is.True);
            Assert.That(DeArrow.IsImage(webp_bytes), Is.True);
            Assert.That(DeArrow.IsImage(Encoding.ASCII.GetBytes(@"{""error"":""thumbnail not ready""}")), Is.False);
            Assert.That(DeArrow.IsImage(Encoding.ASCII.GetBytes(@"<!DOCTYPE html>")), Is.False);
            Assert.That(DeArrow.IsImage(Array.Empty<byte>()), Is.False);
            Assert.That(DeArrow.IsImage(null), Is.False);
        }

        [Test]
        public async Task TestThumbnailFallsBackWhenTheDeArrowFrameIsMissing()
        {
            var requested = new List<string>();

            byte[]? bytes = await DeArrow.GetThumbnailBytesAsync(@"https://dearrow-thumb/dQw4w9WgXcQ", @"https://i.ytimg/high.jpg", load);

            Assert.That(bytes, Is.EqualTo(jpeg_bytes));
            Assert.That(requested, Is.EqualTo(new[] { @"https://dearrow-thumb/dQw4w9WgXcQ", @"https://i.ytimg/high.jpg" }));

            Task<byte[]> load(string url)
            {
                requested.Add(url);

                // The not-yet-generated frame answers with an error document instead of an image.
                return Task.FromResult(url.Contains(@"dearrow-thumb") ? Encoding.ASCII.GetBytes(@"{""error"":1}") : jpeg_bytes);
            }
        }

        [Test]
        public async Task TestThumbnailFallsBackWhenTheDeArrowRequestFails()
        {
            var requested = new List<string>();

            byte[]? bytes = await DeArrow.GetThumbnailBytesAsync(@"https://dearrow-thumb/dQw4w9WgXcQ", @"https://i.ytimg/high.jpg", load);

            Assert.That(bytes, Is.EqualTo(jpeg_bytes));
            Assert.That(requested, Has.Count.EqualTo(2));

            Task<byte[]> load(string url)
            {
                requested.Add(url);

                return url.Contains(@"dearrow-thumb")
                    ? throw new HttpRequestException(@"404 (Not Found)")
                    : Task.FromResult(jpeg_bytes);
            }
        }

        [Test]
        public async Task TestThumbnailIsNotLoadedTwiceWhenItWorks()
        {
            var requested = new List<string>();

            byte[]? bytes = await DeArrow.GetThumbnailBytesAsync(@"https://dearrow-thumb/dQw4w9WgXcQ", @"https://i.ytimg/high.jpg", url =>
            {
                requested.Add(url);
                return Task.FromResult(jpeg_bytes);
            });

            Assert.That(bytes, Is.EqualTo(jpeg_bytes));
            Assert.That(requested, Has.Count.EqualTo(1));
            Assert.That(requested[0], Is.EqualTo(@"https://dearrow-thumb/dQw4w9WgXcQ"));
        }

        [Test]
        public async Task TestThumbnailWithoutOriginalKeepsWhatItGot()
        {
            // Without a fallback there is nothing else to load, so nothing more is requested.
            var requested = new List<string>();

            byte[]? bytes = await DeArrow.GetThumbnailBytesAsync(@"https://dearrow-thumb/dQw4w9WgXcQ", null, url =>
            {
                requested.Add(url);
                return Task.FromResult(Encoding.ASCII.GetBytes(@"{""error"":1}"));
            });

            Assert.That(bytes, Is.Null);
            Assert.That(requested, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task TestThumbnailWithoutUrlLoadsTheOriginal()
        {
            var requested = new List<string>();

            byte[]? bytes = await DeArrow.GetThumbnailBytesAsync(null, @"https://i.ytimg/high.jpg", url =>
            {
                requested.Add(url);
                return Task.FromResult(png_bytes);
            });

            Assert.That(bytes, Is.EqualTo(png_bytes));
            Assert.That(requested, Is.EqualTo(new[] { @"https://i.ytimg/high.jpg" }));
        }

        [Test]
        public async Task TestThumbnailKeepsTheOriginalWhenBothFail()
        {
            var requested = new List<string>();

            byte[]? bytes = await DeArrow.GetThumbnailBytesAsync(@"https://dearrow-thumb/dQw4w9WgXcQ", @"https://i.ytimg/high.jpg", url =>
            {
                requested.Add(url);
                throw new HttpRequestException(url);
            });

            Assert.That(bytes, Is.Null);
            Assert.That(requested, Has.Count.EqualTo(2));
        }

        [Test]
        public void TestThumbnailLoaderIsRequired()
        {
            Assert.ThrowsAsync<ArgumentNullException>(() => DeArrow.GetThumbnailBytesAsync(@"https://dearrow-thumb/x", null, null!));
        }

        private static readonly byte[] jpeg_bytes = { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01 };

        private static readonly byte[] png_bytes = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D };

        private static readonly byte[] webp_bytes = { 0x52, 0x49, 0x46, 0x46, 0x24, 0x00, 0x00, 0x00, 0x57, 0x45, 0x42, 0x50 };
    }
}
