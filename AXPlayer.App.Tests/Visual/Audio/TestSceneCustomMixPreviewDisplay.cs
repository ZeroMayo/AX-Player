// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using AXPlayer.App.Audio.CustomMix;
using AXPlayer.App.Graphics.UserInterfaceV2;
using NUnit.Framework;
using osu.Framework.Graphics;
using osu.Framework.Testing;

namespace AXPlayer.App.Tests.Visual.Audio
{
    /// <summary>
    /// Covers the preview area of the custom mix editor: the waveform lanes, the effect curves and the bar selector.
    /// </summary>
    [TestFixture]
    public partial class TestSceneCustomMixPreviewDisplay : AXPlayerTestScene
    {
        private CustomMixPreviewDisplay display;
        private CustomMixTransition transition;

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("create the preview", () =>
            {
                transition = CustomMixTransition.CreateDefault(@"outgoing", @"incoming");

                display = new CustomMixPreviewDisplay
                {
                    Width = 380,
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Transition = transition,
                };

                Add(display);

                display.SetPeaks(AudioWaveform.CreateFallback(@"outgoing", 160), AudioWaveform.CreateFallback(@"incoming", 160));
            });
        }

        [Test]
        public void TestBarsCanBeChanged()
        {
            AddAssert("the default length is four bars", () => Math.Abs(transition.TransitionDuration - 8) < 0.0001);

            AddStep("pick two bars", () =>
            {
                transition.Bars = CustomMixBarLength.TwoBars;
                display.SetBars(CustomMixBarLength.TwoBars);
                display.Refresh();
            });

            AddAssert("the length follows the bars", () => Math.Abs(transition.TransitionDuration - 4) < 0.0001);

            AddStep("pick sixteen bars", () =>
            {
                transition.Bars = CustomMixBarLength.SixteenBars;
                display.SetBars(CustomMixBarLength.SixteenBars);
                display.Refresh();
            });

            AddAssert("the longest length is thirty-two seconds", () => Math.Abs(transition.TransitionDuration - 32) < 0.0001);
        }

        [Test]
        public void TestProgressIsShown()
        {
            AddStep("start the preview", () =>
            {
                display.IsPlaying = true;
                display.Progress = 0.4;
            });

            AddStep("finish the preview", () =>
            {
                display.Progress = 1;
                display.IsPlaying = false;
            });
        }

        [Test]
        public void TestEffectCurvesAreDrawn()
        {
            AddStep("add a filter and a reverb", () =>
            {
                transition.Outgoing.AddEffect(CustomMixEffectType.LowPass);
                transition.Incoming.AddEffect(CustomMixEffectType.Reverb);
                display.Refresh();
            });
        }

        [Test]
        public void TestPreviewWithoutAudio()
        {
            AddStep("drop the waveform", () => display.SetPeaks(null, null));
        }
    }
}
