// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System.Linq;
using AXPlayer.App.Config;
using AXPlayer.App.Graphics;
using AXPlayer.App.Graphics.UserInterfaceV2;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Localisation;
using osu.Framework.Testing;
using osuTK;

namespace AXPlayer.App.Tests.Visual.UserInterface
{
    [TestFixture]
    public partial class TestSceneDiscordPresenceSettingsDisplay : AXPlayerTestScene
    {
        private Bindable<bool> enabled = null!;
        private Bindable<DiscordActivityType> activityType = null!;
        private Bindable<string> details = null!;

        private FormCheckBox enabledCheckbox = null!;
        private FormEnumDropdownWithDiscordProfileImage<DiscordActivityType> activityDropdown = null!;
        private FormTextBox detailsTextBox = null!;
        private SettingsItemV2 detailsSetting = null!;

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colours)
        {
            enabled = new BindableBool(true);
            activityType = new Bindable<DiscordActivityType>(DiscordActivityType.YouTube);
            details = new Bindable<string>("{video.name}");

            Children = new Drawable[]
            {
                new Container
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Width = 400,
                    AutoSizeAxes = Axes.Y,
                    Child = new FillFlowContainer
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Direction = FillDirection.Vertical,
                        Spacing = new Vector2(0, 2),
                        Children = new Drawable[]
                        {
                            new SettingsItemV2(enabledCheckbox = new FormCheckBox
                            {
                                Caption = "Discord Rich Presence",
                                Current = enabled,
                                CornerType = FormControlCornerType.Top,
                            }),
                            new SettingsItemV2(new FormCheckBox
                            {
                                Caption = "Show timestamp",
                                Current = new BindableBool(),
                                CornerType = FormControlCornerType.Center,
                            }),
                            new SettingsItemV2(new FormCheckBox
                            {
                                Caption = "Show buttons",
                                Current = new BindableBool(),
                                CornerType = FormControlCornerType.Bottom,
                            }),
                            new SettingsItemV2(activityDropdown = new FormEnumDropdownWithDiscordProfileImage<DiscordActivityType>
                            {
                                Caption = "Activity name",
                                Current = activityType,
                                CornerType = FormControlCornerType.Top,
                            })
                            {
                                Margin = new MarginPadding { Top = 4 },
                            },
                            detailsSetting = new SettingsItemV2(detailsTextBox = new FormTextBox
                            {
                                Caption = "First line",
                                HintText = "Placeholders: {video.name}, {channel.name}, {playbackSpeed}",
                                PlaceholderText = "{video.name}",
                                Current = details,
                                CornerType = FormControlCornerType.Center,
                            }),
                            new SettingsItemV2(new FormTextBox
                            {
                                Caption = "Second line",
                                PlaceholderText = "{channel.name}",
                                Current = new Bindable<string>("{channel.name}"),
                                CornerType = FormControlCornerType.Center,
                            }),
                            new SettingsItemV2(new FormTextBox
                            {
                                Caption = "Button label",
                                PlaceholderText = "Watch on YouTube",
                                Current = new Bindable<string>("Watch on YouTube"),
                                CornerType = FormControlCornerType.Bottom,
                            }),
                        },
                    },
                },
            };
        }

        [Test]
        public void TestValuesAreEditable()
        {
            AddStep("choose the AX Player activity", () => activityType.Value = DiscordActivityType.AXPlayer);
            AddAssert("the activity changed", () => activityType.Value == DiscordActivityType.AXPlayer);

            AddStep("clear the first line", () => details.Value = string.Empty);
            AddAssert("the first line was cleared", () => details.Value == string.Empty);

            AddStep("turn the presence off", () => enabled.Value = false);
            AddAssert("the presence is off", () => !enabled.Value);
        }

        [Test]
        public void TestEveryActivityIsListed()
        {
            AddAssert("both activities are offered", () =>
                activityDropdown.Items.Contains(DiscordActivityType.AXPlayer) && activityDropdown.Items.Contains(DiscordActivityType.YouTube));
        }

        [Test]
        public void TestControlsAreSearchable()
        {
            AddAssert("the activity is searchable by its caption", () => contains(activityDropdown.FilterTerms, "Activity name"));
            AddAssert("the activity lists both names", () => contains(activityDropdown.FilterTerms, "AX Player") && contains(activityDropdown.FilterTerms, "YouTube"));
            AddAssert("the first line is searchable by its caption", () => contains(detailsTextBox.FilterTerms, "First line"));
            AddAssert("the group shows its setting", () => detailsSetting.IsPresent && !detailsSetting.Control.IsDisabled);
        }

        private static bool contains(System.Collections.Generic.IEnumerable<LocalisableString> filterTerms, string term) => filterTerms.Any(t => t.ToString() == term);
    }
}
