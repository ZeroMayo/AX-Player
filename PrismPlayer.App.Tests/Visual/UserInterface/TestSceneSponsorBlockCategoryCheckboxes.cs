// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using PrismPlayer.App.Config;
using PrismPlayer.App.Graphics;
using PrismPlayer.App.Graphics.UserInterfaceV2;
using PrismPlayer.App.Localisation;
using PrismPlayer.App.Online;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Testing;
using osuTK;

namespace PrismPlayer.App.Tests.Visual.UserInterface
{
    [TestFixture]
    public partial class TestSceneSponsorBlockCategoryCheckboxes : AXPlayerTestScene
    {
        private SponsorBlockCategoryCheckboxes checkboxes = null!;

        [Cached]
        private readonly AXPlayerConfigManager config = new AXPlayerConfigManager(new TemporaryNativeStorage(@"sponsorblock-settings-test"));

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("clear selection", () => config.GetBindable<string>(AXPlayerSetting.SponsorBlockCategories).Value = string.Empty);

            AddStep("create settings section", () =>
            {
                Child = new FillFlowContainer
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Width = 400,
                    AutoSizeAxes = Axes.Y,
                    Direction = FillDirection.Vertical,
                    Spacing = new Vector2(0, 4),
                    Children = new Drawable[]
                    {
                        new SettingsSectionHeader
                        {
                            Title = AXPlayerStrings.SponsorBlock,
                            Icon = MaterialSymbols.Filled.FastForward,
                        },
                        new SettingsItemV2(new FormCheckBox
                        {
                            Caption = AXPlayerStrings.SponsorBlockEnabled,
                            HintText = AXPlayerStrings.SponsorBlockEnabledDescription,
                            Icon = MaterialSymbols.Filled.FastForward,
                            CornerType = FormControlCornerType.Top,
                        }),
                        new SettingsItemV2(new FormCheckBox
                        {
                            Caption = AXPlayerStrings.SponsorBlockNotifyOnSkip,
                            HintText = AXPlayerStrings.SponsorBlockNotifyOnSkipDescription,
                            Icon = MaterialSymbols.Filled.InfoCircle,
                            CornerType = FormControlCornerType.Center,
                        }),
                        new SettingsItemV2(new FormCheckBox
                        {
                            Caption = AXPlayerStrings.SponsorBlockUnMuteMutedSegments,
                            Icon = MaterialSymbols.Filled.VolumeMute,
                            CornerType = FormControlCornerType.Center,
                        }),
                        new SettingsItemV2(checkboxes = new SponsorBlockCategoryCheckboxes
                        {
                            Caption = AXPlayerStrings.SponsorBlockCategories,
                            Icon = MaterialSymbols.Filled.List,
                            CornerType = FormControlCornerType.Bottom,
                        }),
                    },
                };
            });
        }

        [Test]
        public void TestSwitches()
        {
            AddAssert("starts with nothing selected", () => selectedCategories().Length == 0);

            AddStep("toggle sponsor and intro switches", () =>
            {
                var buttons = checkboxes.ChildrenOfType<SwitchButton>().ToArray();
                buttons[0].Current.Value = true;
                buttons[3].Current.Value = true;
            });

            AddAssert("selection stored", () => checkboxes.SelectedCategories, () => Is.EqualTo(@"sponsor,intro"));
            AddAssert("two categories selected", () => selectedCategories(), () => Is.EqualTo(new[] { SponsorBlockCategory.Sponsor, SponsorBlockCategory.Intro }));

            AddStep("toggle sponsor off", () => checkboxes.ChildrenOfType<SwitchButton>().First().Current.Value = false);
            AddAssert("only intro stored", () => checkboxes.SelectedCategories, () => Is.EqualTo(@"intro"));

            AddStep("reset to default", () => checkboxes.SetDefault());
            AddAssert("nothing selected again", () => selectedCategories().Length == 0);
        }

        [Test]
        public void TestExternalChanges()
        {
            AddStep("select categories from the configuration", () => config.GetBindable<string>(AXPlayerSetting.SponsorBlockCategories).Value = @"outro,music_offtopic");
            AddAssert("switches follow", () => checkboxes.ChildrenOfType<SwitchButton>().Count(b => b.Current.Value), () => Is.EqualTo(2));
        }

        private SponsorBlockCategory[] selectedCategories() => SponsorBlockCategoryExtensions.ParseCategories(checkboxes.SelectedCategories);
    }
}
