// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using PrismPlayer.App.Graphics.Containers;
using NUnit.Framework;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Testing;
using osuTK;
using osuTK.Graphics;

namespace PrismPlayer.App.Tests.Visual.Shaders
{
    [TestFixture]
    public partial class TestSceneProgressiveBlur : AXPlayerTestScene
    {
        private ProgressiveBlurContainer blur = null!;

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("show top and bottom progressive blur", () =>
            {
                blur = new ProgressiveBlurContainer
                {
                    Size = new Vector2(640, 360),
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    TopBlurHeight = 76,
                    BottomBlurHeight = 76,
                    BlurOpacity = 1,
                    Child = new Container
                    {
                        RelativeSizeAxes = Axes.Both,
                        Children = new Drawable[]
                        {
                            new Box { RelativeSizeAxes = Axes.Both, Colour = new Color4(24, 32, 48, 255) },
                            new Box { RelativeSizeAxes = Axes.Both, Size = new Vector2(1, 0.22f), Colour = new Color4(235, 80, 80, 255) },
                            new Box { RelativeSizeAxes = Axes.Both, Size = new Vector2(1, 0.22f), Anchor = Anchor.BottomLeft, Origin = Anchor.BottomLeft, Colour = new Color4(70, 170, 235, 255) },
                            new Box { RelativeSizeAxes = Axes.Both, Size = new Vector2(1, 0.12f), Anchor = Anchor.Centre, Origin = Anchor.Centre, Colour = new Color4(245, 210, 90, 255) },
                        },
                    },
                };

                Add(blur);
            });

            AddSliderStep("top blur height", 0, 160, 76, value => blur.TopBlurHeight = value);
            AddSliderStep("bottom blur height", 0, 160, 76, value => blur.BottomBlurHeight = value);
            AddSliderStep("blur opacity", 0, 1, 1, value => blur.BlurOpacity = value);
        }

        [Test]
        public void TestEdgeHeightsCanBeAdjusted()
        {
            AddAssert("top edge blur starts at 76", () => blur.TopBlurHeight == 76);
            AddAssert("bottom edge blur starts at 76", () => blur.BottomBlurHeight == 76);
            AddAssert("blur opacity starts at 1", () => blur.BlurOpacity == 1);
            AddStep("change edge heights", () =>
            {
                blur.TopBlurHeight = 120;
                blur.BottomBlurHeight = 32;
                blur.BlurOpacity = 0.4f;
            });
            AddAssert("top edge height updated", () => blur.TopBlurHeight == 120);
            AddAssert("bottom edge height updated", () => blur.BottomBlurHeight == 32);
            AddAssert("blur opacity updated", () => Math.Abs(blur.BlurOpacity - 0.4f) < 0.001f);
        }
    }
}
