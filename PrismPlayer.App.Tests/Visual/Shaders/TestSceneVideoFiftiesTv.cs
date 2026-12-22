// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using PrismPlayer.App.Graphics.Shaders.New;
using PrismPlayer.App.Graphics.Shaders.New.FiftiesTV;
using PrismPlayer.App.Graphics.Sprites;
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
    public partial class TestSceneVideoFiftiesTv : AXPlayerTestScene
    {
        private FiftiesTvContainer tv = null!;

        [SetUpSteps]
        public void SetUpSteps()
        {
            tv = new FiftiesTvContainer
            {
                RelativeSizeAxes = Axes.Both,
                Strength = 1f,
                Child = new TestPattern(),
            };

            AddStep("create comparison", () =>
            {
                Add(new FillFlowContainer
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Direction = FillDirection.Horizontal,
                    Spacing = new Vector2(24, 0),
                    AutoSizeAxes = Axes.Both,
                    Children = new Drawable[]
                    {
                        createPanel("Original", new TestPattern()),
                        createPanel("1950s TV", tv),
                    },
                });
            });

            AddSliderStep("strength", 0f, 1f, 1f, value => tv.Strength = value);
            AddSliderStep("curvature", 0f, 1f, 0.35f, value => tv.Curvature = value);
            AddSliderStep("static", 0f, 1f, 0.25f, value => tv.Noise = value);
        }

        [Test]
        public void TestEffectStateAndAnimation()
        {
            AddAssert("shader type is 50s TV", () => tv.Type == ShaderType.FiftiesTv);
            AddUntilStep("effect is loaded", () => tv.IsLoaded);
            AddUntilStep("time advances", () => tv.ElapsedTime > 0);
            AddStep("change effect parameters", () =>
            {
                tv.Strength = 0.5f;
                tv.Curvature = 0.2f;
                tv.Noise = 0.1f;
            });
            AddAssert("parameters are applied", () => tv.Strength == 0.5f && tv.Curvature == 0.2f && tv.Noise == 0.1f);
        }

        private static Drawable createPanel(string title, Drawable content)
        {
            return new FillFlowContainer
            {
                Direction = FillDirection.Vertical,
                AutoSizeAxes = Axes.Both,
                Spacing = new Vector2(0, 8),
                Children = new Drawable[]
                {
                    new ProjectYomiSpriteText
                    {
                        Text = title,
                        Font = PrismPlayerApp.DefaultFont.With(size: 18),
                        Anchor = Anchor.TopCentre,
                        Origin = Anchor.TopCentre,
                    },
                    new Container
                    {
                        Size = new Vector2(520, 292),
                        Masking = true,
                        CornerRadius = 8,
                        Child = content,
                    },
                },
            };
        }

        private partial class TestPattern : Container
        {
            public TestPattern()
            {
                RelativeSizeAxes = Axes.Both;

                Add(new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    Colour = new Color4(18 / 255f, 20 / 255f, 27 / 255f, 1f),
                });

                for (int i = 0; i < 8; i++)
                {
                    float level = i / 7f;
                    Add(new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                        Size = new Vector2(1f / 8f, 1f),
                        RelativePositionAxes = Axes.X,
                        X = i / 8f,
                        Colour = new Color4(level, level, level, 1f),
                    });
                }

                Add(new ProjectYomiSpriteText
                {
                    Text = "1950s",
                    Font = PrismPlayerApp.DefaultFont.With(size: 64),
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Colour = Color4.White,
                });
            }
        }
    }
}
