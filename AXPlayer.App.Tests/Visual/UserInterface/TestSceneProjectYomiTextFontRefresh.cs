// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using AXPlayer.App.Graphics.Sprites;
using AXPlayer.App.Graphics.UserInterface;
using NUnit.Framework;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Testing;

namespace AXPlayer.App.Tests.Visual.UserInterface
{
    [TestFixture]
    public partial class TestSceneProjectYomiTextFontRefresh : AXPlayerTestScene
    {
        private const string old_family = @"Rubik";
        private const string new_family = @"GoogleSansFlex";

        private FontUsage staleFont;

        private ProjectYomiSpriteText defaultText, boldText;
        private ProjectYomiTextFlowContainer textFlow;
        private SpriteText frameworkDefaultText;

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("use the old font as default", () =>
            {
                staleFont = AXPlayerApp.DefaultFont;

                // the runner sets up the correct font for the scene, only its family is needed here.
                AXPlayerApp.DefaultFont = staleFont.With(old_family);
            });

            AddStep("create texts", () =>
            {
                Add(new FillFlowContainer
                {
                    AutoSizeAxes = Axes.Both,
                    Direction = FillDirection.Vertical,
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Children = new Drawable[]
                    {
                        defaultText = new ProjectYomiSpriteText { Text = @"Collector" },
                        boldText = new ProjectYomiSpriteText { Text = @"x99", Font = AXPlayerApp.DefaultFont.With(weight: "Bold") },
                        textFlow = new ProjectYomiTextFlowContainer(t => t.Font = AXPlayerApp.DefaultFont.With(weight: "SemiBold")) { Text = @"Flow text" },
                        frameworkDefaultText = new SpriteText { Text = @"Framework default text", Font = staleFont },
                    },
                });
            });
        }

        [TearDownSteps]
        public void TearDownSteps()
        {
            AddStep("restore default font", () => AXPlayerApp.DefaultFont = staleFont);
        }

        [Test]
        public void TestRefreshOnDefaultFontChange()
        {
            AddStep("change default font", () =>
            {
                var previousFont = AXPlayerApp.DefaultFont;
                AXPlayerApp.DefaultFont = previousFont.With(new_family);
                AXPlayerApp.ScheduleRefreshFonts(this, previousFont);
            });

            AddUntilStep("all texts use the new font", () => renderedTexts().Any() && renderedTexts().All(t => t.Font.Family == new_family));
            AddAssert("sizes and weights are preserved", () => defaultText.Font.Size == 16
                                                        && defaultText.Font.Weight == "Regular"
                                                        && boldText.Font.Size == 16
                                                        && boldText.Font.Weight == "Bold"
                                                        && renderedTexts().Any(t => t.Font.Weight == "SemiBold"));
        }

        [Test]
        public void TestRefreshOfTextCreatedWhileChanging()
        {
            AddStep("change default font and create a text at the same time", () =>
            {
                var previousFont = AXPlayerApp.DefaultFont;
                Add(new ProjectYomiSpriteText { Text = @"late", Font = previousFont });
                AXPlayerApp.DefaultFont = previousFont.With(new_family);
                AXPlayerApp.ScheduleRefreshFonts(this, previousFont);
            });

            AddUntilStep("late text uses the new font", () => renderedTexts().Any(t => t.Text.ToString() == @"late") && renderedTexts().All(t => t.Font.Family == new_family));
        }

        private SpriteText[] renderedTexts() => this.ChildrenOfType<SpriteText>().Where(t => !string.IsNullOrEmpty(t.Text.ToString())).ToArray();
    }
}
