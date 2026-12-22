// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using PrismPlayer.App.Graphics.UserInterface;
using NUnit.Framework;

namespace PrismPlayer.App.Tests.Visual.UserInterface
{
    [TestFixture]
    public partial class TestSceneAXPlayerSettingsTabBar : AXPlayerTestScene
    {
        // Add visual tests to ensure correct behaviour of your game: https://github.com/ppy/osu-framework/wiki/Development-and-Testing
        // You can make changes to classes associated with the tests and they will recompile and update immediately.

        public TestSceneAXPlayerSettingsTabBar()
        {
            Add(new AXPlayerSettingsTabBar()
            {
                Anchor = osu.Framework.Graphics.Anchor.Centre,
                Origin = osu.Framework.Graphics.Anchor.Centre,
            });
        }
    }
}
