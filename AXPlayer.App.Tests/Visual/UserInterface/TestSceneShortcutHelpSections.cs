// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using AXPlayer.App.Graphics.Containers;
using AXPlayer.App.Graphics.UserInterface;
using AXPlayer.App.Graphics.UserInterfaceV2;
using AXPlayer.App.Input.Binding;
using NUnit.Framework;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Testing;

namespace AXPlayer.App.Tests.Visual.UserInterface
{
    /// <summary>
    /// Renders the shortcut help overlay with its shortcuts grouped by category.
    /// </summary>
    [TestFixture]
    public partial class TestSceneShortcutHelpSections : AXPlayerTestScene
    {
        private ShortcutHelpOverlay overlay = null!;

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("show the shortcut overlay", () =>
            {
                Child = overlay = new ShortcutHelpOverlay();
                overlay.Show();
            });
        }

        [Test]
        public void TestEveryShortcutIsCategorised()
        {
            AddAssert("every action belongs to exactly one category", () =>
            {
                GlobalAction[] categorised = GlobalShortcutCategories.All.SelectMany(section => section.Actions).ToArray();
                GlobalAction[] allActions = Enum.GetValues<GlobalAction>();

                return categorised.Length == allActions.Length
                       && categorised.Distinct().Count() == categorised.Length
                       && allActions.All(action => categorised.Contains(action));
            });

            AddAssert("all category headers are shown", () =>
                overlay.ChildrenOfType<SettingsSectionHeader>().Count() == Enum.GetValues<GlobalShortcutCategory>().Length);

            AddAssert("all category titles are resolved", () =>
                overlay.ChildrenOfType<SettingsSectionHeader>().All(header => !string.IsNullOrWhiteSpace(header.Title.ToString())));

            AddAssert("all category titles are distinct", () =>
                overlay.ChildrenOfType<SettingsSectionHeader>().Select(header => header.Title.ToString()).Distinct().Count()
                == Enum.GetValues<GlobalShortcutCategory>().Length);

            AddAssert("every action is listed", () =>
                overlay.ChildrenOfType<HotkeyDisplay>().Count() == Enum.GetValues<GlobalAction>().Length);

            AddAssert("category tab bar is shown", () =>
                overlay.ChildrenOfType<AXPlayerSettingsTabBar>().Count() == 1);

            AddAssert("every category has a tab", () =>
                overlay.ChildrenOfType<AXPlayerSettingsTabBar.Button>().Count() == Enum.GetValues<GlobalShortcutCategory>().Length);

            AddAssert("category tabs are labelled", () =>
                overlay.ChildrenOfType<AXPlayerSettingsTabBar.Button>().All(button => !string.IsNullOrWhiteSpace(button.Name)));

            AddStep("click the application category tab", () =>
                overlay.ChildrenOfType<AXPlayerSettingsTabBar.Button>()
                       .Single(button => button.Name == "Keyboard Shortcuts Tab - Application")
                       .TriggerClick());

            AddUntilStep("application shortcuts are scrolled into view", () =>
            {
                ProjectYomiScrollContainer scroll = overlay.ChildrenOfType<ProjectYomiScrollContainer>().Single();
                SettingsSectionHeader header = overlay.ChildrenOfType<SettingsSectionHeader>()
                                                      .Single(header => header.Name == "Keyboard Shortcuts - Application");

                return scroll.ScreenSpaceDrawQuad.Contains(header.ScreenSpaceDrawQuad.Centre);
            });
        }
    }
}
