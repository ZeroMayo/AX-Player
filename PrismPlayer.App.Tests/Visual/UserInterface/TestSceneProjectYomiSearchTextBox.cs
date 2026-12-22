// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using PrismPlayer.App.Graphics.UserInterface;
using NUnit.Framework;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Testing;

namespace PrismPlayer.App.Tests.Visual.UserInterface
{
    [TestFixture]
    public partial class TestSceneProjectYomiSearchTextBox : AXPlayerTestScene
    {
        private ProjectYomiSearchTextBox search = null!;

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("create search bar", () =>
            {
                Child = new Container
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Width = 400,
                    AutoSizeAxes = Axes.Y,
                    Child = search = new ProjectYomiSearchTextBox
                    {
                        RelativeSizeAxes = Axes.X,
                        Height = 40,
                        PlaceholderText = "Search",
                    },
                };
            });
        }

        [Test]
        public void TestClearButton()
        {
            IconButton clearButton = null!;

            AddStep("find clear button", () => clearButton = search.ChildrenOfType<IconButton>().Single(button => button.Name == "Clear search"));
            AddAssert("clear button starts hidden", () => clearButton.Alpha == 0);

            AddStep("enter query", () => search.Current.Value = "karaoke");
            AddUntilStep("clear button is shown", () => clearButton.Alpha > 0.9f && clearButton.Enabled.Value);

            AddStep("click clear button", () => clearButton.TriggerClick());
            AddAssert("query is cleared", () => search.Current.Value == string.Empty);
            AddAssert("clear button is disabled", () => !clearButton.Enabled.Value);
            AddUntilStep("clear button is hidden", () => clearButton.Alpha < 0.01f);
        }
    }
}
