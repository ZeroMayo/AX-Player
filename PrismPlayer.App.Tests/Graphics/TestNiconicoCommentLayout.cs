// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using PrismPlayer.App.Graphics.UserInterface.NiconicoComments;
using NUnit.Framework;

namespace PrismPlayer.App.Tests.Graphics
{
    [TestFixture]
    public class TestNiconicoCommentLayout
    {
        [TestCase(0, 200, 0, 100, false)]
        [TestCase(0, 200, 500, 100, false)]
        [TestCase(0, 200, 1000, 100, true)]
        [TestCase(0, 200, 2000, 100, true)]
        [TestCase(0, 200, 5000, 100, true)]
        [TestCase(0, 200, 2000, 3000, false)]
        [TestCase(0, 1200, 3000, 100, true)]
        public void FollowDistanceIsSafe(double leadingStart, float leadingWidth, double trailingStart, float trailingWidth, bool expected)
        {
            bool canShare = NiconicoCommentLayout.CanShareLane(
                leadingStart,
                leadingWidth,
                trailingStart,
                trailingWidth,
                viewWidth: 1000,
                travelDurationMs: 5000,
                minimumGap: 10);

            Assert.That(canShare, Is.EqualTo(expected));
        }

        [Test]
        public void TrailingCommentCannotStartBeforeTheLeadingOne()
        {
            Assert.That(
                NiconicoCommentLayout.CanShareLane(1000, 200, 500, 100, 1000, 5000, 10),
                Is.False);
        }

        [Test]
        public void ZeroDurationNeverBlocks()
        {
            Assert.That(
                NiconicoCommentLayout.CanShareLane(0, 500, 0, 500, 1000, 0, 10),
                Is.True);
        }
    }
}
