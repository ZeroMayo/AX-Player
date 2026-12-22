// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using PrismPlayer.App.Overlays.OSD;
using NUnit.Framework;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Testing;
using osuTK.Graphics;

namespace PrismPlayer.App.Tests.Visual.Videos
{
    [TestFixture]
    public partial class TestSceneSpeedChangeToast : AXPlayerTestScene
    {
        private SpeedChangeToast toast = null!;

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("show speed change toast", () =>
            {
                Child = new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Children = new Drawable[]
                    {
                        new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = Color4.Black,
                        },
                        toast = new SpeedChangeToast(1.5),
                    },
                };
            });
        }

        [Test]
        public void TestSpeedIndicatorIsVisible()
        {
            AddAssert("speed gauge icon is shown", () => toast.ChildrenOfType<SpriteIcon>().Any());
        }
    }
}
