// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using PrismPlayer.App.Graphics.Containers;
using PrismPlayer.App.Graphics.Sprites;
using PrismPlayer.App.Graphics.UserInterface;
using PrismPlayer.App.Graphics.UserInterfaceV2;
using PrismPlayer.App.Input.Binding;
using NUnit.Framework;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Testing;

namespace PrismPlayer.App.Tests.Visual.UserInterface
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

        [Test]
        public void TestSearchFiltersShortcuts()
        {
            SearchTextBox search = null!;
            IconButton clearButton = null!;
            IconButton searchButton = null!;

            AddStep("find the shortcut search box", () => search = overlay.ChildrenOfType<SearchTextBox>().Single());
            AddAssert("shortcut search is initially hidden", () => !search.IsPresent);
            AddStep("open the shortcut search", () =>
            {
                searchButton = overlay.ChildrenOfType<IconButton>().Single(button => button.Name == "Search shortcuts");
                searchButton.TriggerClick();
            });
            AddAssert("shortcut search is shown", () => search.IsPresent);
            AddStep("find the clear search button", () => clearButton = overlay.ChildrenOfType<IconButton>().Single(button => button.Name == "Clear search"));
            AddStep("search for karaoke", () => search.Current.Value = "karaoke");

            AddUntilStep("only the karaoke shortcut is shown", () => visibleHotkeyCount() == 1);
            AddAssert("only the audio effects header is shown", () =>
                overlay.ChildrenOfType<SettingsSectionHeader>().Count(header => header.IsPresent) == 1);
            AddAssert("only the audio effects tab is shown", () =>
                overlay.ChildrenOfType<AXPlayerSettingsTabBar.Button>().Count() == 1);

            AddStep("search for an unknown shortcut", () => search.Current.Value = "this shortcut does not exist");

            AddUntilStep("no shortcuts are shown", () => visibleHotkeyCount() == 0);
            AddAssert("no category headers are shown", () =>
                overlay.ChildrenOfType<SettingsSectionHeader>().All(header => !header.IsPresent));

            ProjectYomiSpriteText noResults = null!;
            AddStep("find the no-results message", () =>
                noResults = overlay.ChildrenOfType<ProjectYomiSpriteText>().Single(text => text.Name == "No matching shortcuts"));
            AddUntilStep("no-results message is shown", () => noResults.Alpha > 0.9f);
            AddAssert("category tabs are hidden", () => overlay.ChildrenOfType<AXPlayerSettingsTabBar>().Single().Alpha == 0);

            AddStep("clear the shortcut search", () => clearButton.TriggerClick());
            AddUntilStep("all shortcuts are shown again", () => visibleHotkeyCount() == Enum.GetValues<GlobalAction>().Length);
            AddAssert("all category tabs are restored", () =>
                overlay.ChildrenOfType<AXPlayerSettingsTabBar.Button>().Count() == Enum.GetValues<GlobalShortcutCategory>().Length);

            AddStep("close the shortcut search", () => searchButton.TriggerClick());
            AddAssert("shortcut search is hidden and cleared", () => !search.IsPresent && string.IsNullOrEmpty(search.Current.Value));
            AddAssert("all shortcuts are shown after closing search", () => visibleHotkeyCount() == Enum.GetValues<GlobalAction>().Length);
        }

        private int visibleHotkeyCount()
            => overlay.ChildrenOfType<HotkeyDisplay>().Count(display => isEffectivelyPresent(display));

        private static bool isEffectivelyPresent(Drawable drawable)
        {
            for (Drawable? current = drawable; current != null; current = current.Parent)
            {
                if (!current.IsPresent)
                    return false;
            }

            return true;
        }
    }
}
