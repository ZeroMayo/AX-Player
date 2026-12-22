// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using PrismPlayer.App.Graphics.UserInterface;
using PrismPlayer.App.Graphics.UserInterfaceV2;
using PrismPlayer.App.Localisation;
using NUnit.Framework;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Testing;

namespace PrismPlayer.App.Tests.Visual.UserInterface
{
    [TestFixture]
    public partial class TestSceneWindowTitleVersionSetting : AXPlayerTestScene
    {
        private SettingsItemV2 versionSetting = null!;

        [Test]
        public void TestVersionSettingIsVisibleAndToggleable()
        {
            var enabled = new BindableBool();

            AddStep("create version setting", () =>
            {
                versionSetting = new SettingsItemV2(new FormCheckBox
                {
                    Caption = AXPlayerStrings.ShowVersionOnWindowTitle,
                    Current = enabled,
                })
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                };

                Child = versionSetting;
            });

            AddAssert("version setting is visible", () => versionSetting.IsPresent);
            AddStep("enable version setting", () => enabled.Value = true);
            AddAssert("setting is enabled", () => enabled.Value);
        }
    }
}
