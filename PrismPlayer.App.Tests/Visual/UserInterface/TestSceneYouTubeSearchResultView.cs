// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using PrismPlayer.App.Extensions;
using PrismPlayer.App.Graphics.UserInterface;
using PrismPlayer.App.Localisation;
using NUnit.Framework;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Sprites;

namespace PrismPlayer.App.Tests.Visual.UserInterface
{
    [TestFixture]
    public partial class TestSceneYouTubeSearchResultView : AXPlayerTestScene
    {
        private YouTubeSearchResultView videoMetadataDisplay = null!;
        private SpriteText metadataText = null!;

        public TestSceneYouTubeSearchResultView()
        {
            Add(videoMetadataDisplay = new YouTubeSearchResultView { Width = 400 });
            Add(metadataText = new SpriteText { Y = 200 });
        }

        [Test]
        public void TestAResultWithoutAPublishDateStillRenders()
        {
            // A search result that arrives without its publish date used to throw while its metadata
            // line was filled in, which ended the game.
            AddStep("show the metadata line without a date", () =>
            {
                metadataText.Text = AXPlayerStrings.VideoMetadataDescWithoutChannelName(
                    ((ulong?)15_000_000_000).toFormattedCount(),
                    ((DateTimeOffset?)null).toRelativeDate());
            });

            AddAssert("the counter is shown", () => metadataText.Text.ToString(), () => Does.Contain("15"));
            AddAssert("the line has no relative date", () => metadataText.Text.ToString().Trim().Length, () => Is.LessThan(30));
        }

        [Test]
        public void TestCommunityTitleOverridesOriginalTitle()
        {
            AddStep("show the DeArrow title", () => metadataText.Text = YouTubeSearchResultView.GetDisplayTitle("Original clickbait title", "Clear community title"));
            AddAssert("the community title is displayed", () => metadataText.Text.ToString(), () => Is.EqualTo("Clear community title"));
        }

        [Test]
        public void TestOriginalTitleIsUsedWithoutCommunitySubmission()
        {
            AddStep("show the original title", () => metadataText.Text = YouTubeSearchResultView.GetDisplayTitle("Original title", null));
            AddAssert("the original title is displayed", () => metadataText.Text.ToString(), () => Is.EqualTo("Original title"));
        }

        [Test]
        public void TestBlankTitleFallsBackToTheOriginalTitle()
        {
            // A branding without a title (a video the lookup did not answer for) keeps YouTube's own title.
            AddStep("show an empty DeArrow title", () => metadataText.Text = YouTubeSearchResultView.GetDisplayTitle("Original title", "  "));
            AddAssert("the original title is displayed", () => metadataText.Text.ToString(), () => Is.EqualTo("Original title"));
        }
    }
}
