// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using PrismPlayer.App.Overlays.Containers;
using NUnit.Framework;
using osu.Framework.Testing;

namespace PrismPlayer.App.Tests.Visual.UserInterface
{
    [TestFixture]
    public partial class TestSceneSettingsSectionNavigation : AXPlayerTestScene
    {
        [Test]
        public void TestRequestBeforeLoadDoesNotThrow()
        {
            SettingsContainer settings = null!;

            AddStep("create settings", () => settings = new SettingsContainer());
            AddStep("request a section before load", () => Assert.DoesNotThrow(() => settings.ShowSettingsOverlayAtName("Audio Settings")));
        }
    }
}
