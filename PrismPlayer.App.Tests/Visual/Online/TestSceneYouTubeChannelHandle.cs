// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using PrismPlayer.App.Online;
using NUnit.Framework;

namespace PrismPlayer.App.Tests.Visual.Online
{
    [TestFixture]
    public partial class TestSceneYouTubeChannelHandle : AXPlayerTestScene
    {
        [Test]
        public void TestHandleExtraction()
        {
            AddAssert("channel URL returns its handle", () => AXPlayerDescriptionParser.GetYouTubeChannelHandle("https://www.youtube.com/@handle") == "@handle");
            AddAssert("channel subpage returns its handle", () => AXPlayerDescriptionParser.GetYouTubeChannelHandle("https://youtube.com/@SomeCreator/videos") == "@SomeCreator");
            AddAssert("non YouTube URL returns empty", () => AXPlayerDescriptionParser.GetYouTubeChannelHandle("https://example.com/@handle") == string.Empty);
        }
    }
}
