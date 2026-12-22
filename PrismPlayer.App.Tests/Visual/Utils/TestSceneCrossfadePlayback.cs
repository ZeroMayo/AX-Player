// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using PrismPlayer.App.Utils;
using NUnit.Framework;

namespace PrismPlayer.App.Tests.Visual.Utils
{
    /// <summary>
    /// Covers the crossfade leaving the incoming track playing once the fade is over.
    /// </summary>
    [TestFixture]
    public partial class TestSceneCrossfadePlayback : AXPlayerTestScene
    {
        [Test]
        public void TestFinishedCrossfadeCompletesInsteadOfPausing()
        {
            AddAssert("the incoming track keeps playing when the outgoing track reached its end",
                () => CrossfadePlayback.ShouldCompleteTransition(outgoingReachedEnd: true, sourceSwitched: false));

            AddAssert("the incoming track keeps playing once it became the current source",
                () => CrossfadePlayback.ShouldCompleteTransition(outgoingReachedEnd: false, sourceSwitched: true));
        }

        [Test]
        public void TestPausedOutgoingKeepsTheIncomingPreviewPaused()
        {
            AddAssert("a paused outgoing track keeps the incoming preview paused to stay in sync",
                () => !CrossfadePlayback.ShouldCompleteTransition(outgoingReachedEnd: false, sourceSwitched: false));
        }
    }
}
