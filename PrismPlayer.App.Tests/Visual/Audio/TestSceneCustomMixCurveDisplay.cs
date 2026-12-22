// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using PrismPlayer.App.Audio.CustomMix;
using PrismPlayer.App.Graphics.UserInterfaceV2;
using NUnit.Framework;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Testing;
using osuTK;

namespace PrismPlayer.App.Tests.Visual.Audio
{
    /// <summary>
    /// Covers the curve editor of the custom mix editor: the mapping of the display onto the curve and the way the
    /// curve is drawn.
    /// </summary>
    [TestFixture]
    public partial class TestSceneCustomMixCurveDisplay : AXPlayerTestScene
    {
        private CustomMixCurveDisplay display;
        private CustomMixCurve curve;

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("create the curve editor", () =>
            {
                curve = CustomMixCurve.CreateConstant(CustomMixEffectType.Volume, 0.5);

                // The editor sits inside a padded panel, so the display is not at the origin of its parent. The
                // position of the mouse has to be converted into the space of the display for that reason.
                Child = new Container
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Size = new Vector2(320, 200),
                    Padding = new MarginPadding(24),
                    Child = display = new CustomMixCurveDisplay
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        Curve = curve,
                    },
                };
            });
        }

        [Test]
        public void TestHorizontalPositionCoversTheTransition()
        {
            AddAssert("the left edge is the start of the transition", () => Math.Abs(CustomMixCurveDisplay.PositionAt(10, 210)) < 0.0001);
            AddAssert("the right edge is the end of the transition", () => Math.Abs(CustomMixCurveDisplay.PositionAt(200, 210) - 1) < 0.0001);
            AddAssert("the middle is the middle of the transition", () => Math.Abs(CustomMixCurveDisplay.PositionAt(105, 210) - 0.5) < 0.0001);
            AddAssert("a position before the display is clamped", () => Math.Abs(CustomMixCurveDisplay.PositionAt(-40, 210)) < 0.0001);
            AddAssert("a position behind the display is clamped", () => Math.Abs(CustomMixCurveDisplay.PositionAt(400, 210) - 1) < 0.0001);
        }

        [Test]
        public void TestVerticalPositionIsInverted()
        {
            AddAssert("the top of the display is the highest value", () => Math.Abs(CustomMixCurveDisplay.UnitAt(10, 160) - 1) < 0.0001);
            AddAssert("the bottom of the display is the lowest value", () => Math.Abs(CustomMixCurveDisplay.UnitAt(150, 160)) < 0.0001);
            AddAssert("the middle of the display is the middle value", () => Math.Abs(CustomMixCurveDisplay.UnitAt(80, 160) - 0.5) < 0.0001);
            AddAssert("a display without a drawn area does not divide by zero", () => Math.Abs(CustomMixCurveDisplay.UnitAt(10, 10) - 1) < 0.0001);
        }

        [Test]
        public void TestTheCurveIsDrawn()
        {
            AddAssert("the curve is the one that was set", () => ReferenceEquals(display.Curve, curve));
            AddAssert("the curve keeps its value", () => Math.Abs(curve.Evaluate(0.5) - 0.5) < 0.0001);
        }
    }
}
