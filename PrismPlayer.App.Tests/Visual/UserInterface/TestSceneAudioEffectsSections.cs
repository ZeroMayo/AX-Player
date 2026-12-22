// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using PrismPlayer.App.Graphics;
using PrismPlayer.App.Graphics.UserInterfaceV2;
using PrismPlayer.App.Localisation;
using NUnit.Framework;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Framework.Testing;
using osuTK;

namespace PrismPlayer.App.Tests.Visual.UserInterface
{
    /// <summary>
    /// Renders the audio effects grouped by kind, in the order they appear in the audio effects overlay.
    /// </summary>
    [TestFixture]
    public partial class TestSceneAudioEffectsSections : AXPlayerTestScene
    {
        private readonly List<SettingsSectionHeader> headers = new List<SettingsSectionHeader>();

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("create audio effect sections", () =>
            {
                headers.Clear();

                var content = new FillFlowContainer
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Width = 400,
                    AutoSizeAxes = Axes.Y,
                    Direction = FillDirection.Vertical,
                    Spacing = new Vector2(4),
                };

                addSection(content, AXPlayerStrings.Equalization, MaterialSymbols.Filled.SlidersH, AXPlayerStrings.Equalizer);
                addSection(content, AXPlayerStrings.Spatial, MaterialSymbols.Filled.Globe, AXPlayerStrings.ReverbEffect, AXPlayerStrings.RotateParameters_Enabled);
                addSection(content, AXPlayerStrings.DelayAndModulation, MaterialSymbols.Filled.Stopwatch, AXPlayerStrings.EchoEffect, AXPlayerStrings.ChorusEffect);
                addSection(content, AXPlayerStrings.DistortionAndLoFi, MaterialSymbols.Filled.Bolt, AXPlayerStrings.DistortionEffect, AXPlayerStrings.EightBitEffectEnabled);
                addSection(content, AXPlayerStrings.Vocal, MaterialSymbols.Filled.Microphone, AXPlayerStrings.KaraokeMode);

                Child = content;
            });
        }

        private void addSection(FillFlowContainer content, LocalisableString title, IconUsage icon, params LocalisableString[] effects)
        {
            var header = new SettingsSectionHeader
            {
                Title = title,
                Icon = icon,
            };

            headers.Add(header);
            content.Add(header);

            foreach (LocalisableString effect in effects)
            {
                content.Add(new SettingsItemV2(new FormCheckBox
                {
                    Caption = effect,
                    Current = new BindableBool(),
                }));
            }
        }

        [Test]
        public void TestEverySectionHasATitle()
        {
            AddAssert("all sections are shown", () => headers.Count == 5);
            AddAssert("all section titles are resolved", () => headers.All(header => !string.IsNullOrWhiteSpace(header.Title.ToString())));
            AddAssert("section titles are distinct", () => headers.Select(header => header.Title.ToString()).Distinct().Count() == headers.Count);
        }
    }
}