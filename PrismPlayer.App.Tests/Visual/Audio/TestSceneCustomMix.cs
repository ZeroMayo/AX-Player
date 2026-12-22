// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using PrismPlayer.App.Audio.CustomMix;
using NUnit.Framework;

namespace PrismPlayer.App.Tests.Visual.Audio
{
    /// <summary>
    /// Covers the data model of the custom mix: the effect curves, the transition and its JSON form.
    /// </summary>
    [TestFixture]
    public partial class TestSceneCustomMix : AXPlayerTestScene
    {
        [Test]
        public void TestConstantCurveHoldsItsValue()
        {
            CustomMixCurve curve = CustomMixCurve.CreateConstant(CustomMixEffectType.Volume, 0.25);

            AddAssert("the curve holds its value at the start", () => Math.Abs(curve.Evaluate(0) - 0.25) < 0.0001);
            AddAssert("the curve holds its value in the middle", () => Math.Abs(curve.Evaluate(0.5) - 0.25) < 0.0001);
            AddAssert("the curve holds its value at the end", () => Math.Abs(curve.Evaluate(1) - 0.25) < 0.0001);
            AddAssert("positions outside of the curve hold the nearest value", () => Math.Abs(curve.Evaluate(4) - 0.25) < 0.0001);
        }

        [Test]
        public void TestRampUsesItsShape()
        {
            CustomMixCurve linear = CustomMixCurve.CreateRamp(CustomMixEffectType.Volume, 0, 1, CustomMixCurveShape.Linear);
            CustomMixCurve easeIn = CustomMixCurve.CreateRamp(CustomMixEffectType.Volume, 0, 1, CustomMixCurveShape.EaseIn);
            CustomMixCurve step = CustomMixCurve.CreateRamp(CustomMixEffectType.Volume, 0, 1, CustomMixCurveShape.Step);

            AddAssert("a linear ramp has its midpoint in the middle", () => Math.Abs(linear.Evaluate(0.5) - 0.5) < 0.0001);
            AddAssert("easing in stays below the linear ramp", () => easeIn.Evaluate(0.5) < linear.Evaluate(0.5));
            AddAssert("a stepped curve keeps the first value until the end", () => Math.Abs(step.Evaluate(0.9)) < 0.0001);
        }

        [Test]
        public void TestCurveKeepsItsEndpointsAndOrder()
        {
            CustomMixCurve curve = CustomMixCurve.CreateConstant(CustomMixEffectType.Volume, 1);

            AddStep("add points out of order", () =>
            {
                curve.AddPoint(0.8, 0.2);
                curve.AddPoint(0.2, 0.6);
                curve.AddPoint(0.5, 0.1);
            });

            AddAssert("the curve has five points", () => curve.Points.Count == 5);
            AddAssert("the points are ordered", () => curve.Points.Zip(curve.Points.Skip(1), (a, b) => a.Position <= b.Position).All(ordered => ordered));
            AddAssert("the curve starts at its first point", () => Math.Abs(curve.Points[0].Position) < 0.0001);
            AddAssert("the curve ends at its last point", () => Math.Abs(curve.Points[^1].Position - 1) < 0.0001);

            AddStep("remove the first and the last point", () =>
            {
                curve.RemovePointAt(0);
                curve.RemovePointAt(curve.Points.Count - 1);
            });

            AddAssert("the endpoints cannot be removed", () => curve.Points.Count == 5);
        }

        [Test]
        public void TestTransitionJsonRoundTrip()
        {
            CustomMixTransition transition = CustomMixTransition.CreateDefault(@"outgoing", @"incoming", CustomMixBarLength.EightBars);

            transition.TransitionStart = 10;
            transition.Bars = CustomMixBarLength.FourBars;
            transition.IncomingStartOffset = 12.5;
            transition.Outgoing.AddEffect(CustomMixEffectType.LowPass);
            transition.Outgoing.GetCurve(CustomMixEffectType.LowPass).Points.Clear();
            transition.Outgoing.GetCurve(CustomMixEffectType.LowPass).AddPoint(0, 300);
            transition.Outgoing.GetCurve(CustomMixEffectType.LowPass).AddPoint(1, 8000);

            string json = transition.ToJson();
            CustomMixTransition restored = CustomMixTransition.FromJson(json);

            AddAssert("the transition was restored", () => restored != null);
            AddAssert("the video ids survived", () => restored.OutgoingVideoId == @"outgoing" && restored.IncomingVideoId == @"incoming");
            AddAssert("the timing survived", () => Math.Abs(restored.TransitionStart - 10) < 0.0001 && Math.Abs(restored.TransitionDuration - 8) < 0.0001);
            AddAssert("the bar length survived", () => restored.Bars == CustomMixBarLength.FourBars);
            AddAssert("the incoming offset survived", () => Math.Abs(restored.IncomingStartOffset - 12.5) < 0.0001);
            AddAssert("the effect survived", () => restored.Outgoing.HasEffect(CustomMixEffectType.LowPass));
            AddAssert("the curve survived", () => Math.Abs(restored.Outgoing.GetCurve(CustomMixEffectType.LowPass).Evaluate(0) - 300) < 1);
            AddAssert("broken json is rejected", () => CustomMixTransition.FromJson(@"{ not a transition") == null);
        }

        [Test]
        public void TestBarLengthsAreStepsOfTwoBars()
        {
            AddAssert("there are four lengths", () => CustomMixBars.All.Length == 4);
            AddAssert("two bars are four seconds", () => Math.Abs(CustomMixBars.ToSeconds(CustomMixBarLength.TwoBars) - 4) < 0.0001);
            AddAssert("four bars are eight seconds", () => Math.Abs(CustomMixBars.ToSeconds(CustomMixBarLength.FourBars) - 8) < 0.0001);
            AddAssert("eight bars are sixteen seconds", () => Math.Abs(CustomMixBars.ToSeconds(CustomMixBarLength.EightBars) - 16) < 0.0001);
            AddAssert("sixteen bars are thirty-two seconds", () => Math.Abs(CustomMixBars.ToSeconds(CustomMixBarLength.SixteenBars) - 32) < 0.0001);

            AddAssert("a duration snaps to the closest length", () => CustomMixBars.FromSeconds(9) == CustomMixBarLength.FourBars);
            AddAssert("a short duration snaps to two bars", () => CustomMixBars.FromSeconds(1) == CustomMixBarLength.TwoBars);
            AddAssert("a long duration snaps to sixteen bars", () => CustomMixBars.FromSeconds(40) == CustomMixBarLength.SixteenBars);
        }

        [Test]
        public void TestTransitionKeepsItsStartBehindTheBars()
        {
            CustomMixTransition transition = CustomMixTransition.CreateDefault(@"outgoing", @"incoming", CustomMixBarLength.SixteenBars);

            AddAssert("the default start covers the transition", () => transition.TransitionStart >= transition.TransitionDuration);

            transition.TransitionStart = 4;
            transition.Normalize();

            AddAssert("a too short start is moved back", () => Math.Abs(transition.TransitionStart - 32) < 0.0001);
            AddAssert("the bars are kept", () => transition.Bars == CustomMixBarLength.SixteenBars);
        }

        [Test]
        public void TestLegacyTransitionGetsABarLength()
        {
            const string legacy = @"{
                ""Version"": 1,
                ""OutgoingVideoId"": ""outgoing"",
                ""IncomingVideoId"": ""incoming"",
                ""Enabled"": true,
                ""TransitionStart"": 10,
                ""TransitionDuration"": 4.6,
                ""IncomingStartOffset"": 0
            }";

            CustomMixTransition restored = CustomMixTransition.FromJson(legacy);

            AddAssert("the legacy transition was restored", () => restored != null);
            AddAssert("its duration became the closest bar length", () => restored.Bars == CustomMixBarLength.TwoBars);
            AddAssert("its duration follows the bars", () => Math.Abs(restored.TransitionDuration - 4) < 0.0001);
        }

        [Test]
        public void TestChannelKeepsTheVolumeCurve()
        {
            CustomMixChannelEffects channel = CustomMixChannelEffects.CreateDefault(CustomMixChannel.Outgoing);

            AddAssert("the volume curve exists", () => channel.HasEffect(CustomMixEffectType.Volume));

            AddStep("add and remove the remaining effects", () =>
            {
                channel.AddEffect(CustomMixEffectType.Reverb);
                channel.RemoveEffect(CustomMixEffectType.Reverb);
            });

            AddAssert("the reverb was removed again", () => !channel.HasEffect(CustomMixEffectType.Reverb));

            AddStep("try to remove the volume", () => channel.RemoveEffect(CustomMixEffectType.Volume));

            AddAssert("the volume cannot be removed", () => channel.HasEffect(CustomMixEffectType.Volume));
        }

        [Test]
        public void TestEvaluatorBlendsTheTracks()
        {
            CustomMixTransition transition = CustomMixTransition.CreateDefault(@"outgoing", @"incoming", CustomMixBarLength.TwoBars);

            CustomMixMixState start = CustomMixEvaluator.Evaluate(transition, 0);
            CustomMixMixState middle = CustomMixEvaluator.Evaluate(transition, 0.5);
            CustomMixMixState end = CustomMixEvaluator.Evaluate(transition, 1);

            AddAssert("only the outgoing track is heard at the start", () => start.OutgoingVolume > 0.9 && start.IncomingVolume < 0.1);
            AddAssert("both tracks are heard in the middle", () => middle.OutgoingVolume > 0.1 && middle.IncomingVolume > 0.1);
            AddAssert("only the incoming track is heard at the end", () => end.OutgoingVolume < 0.1 && end.IncomingVolume > 0.9);
            AddAssert("the effects are neutral without any curve", () => start.IsNeutral);
        }

        [Test]
        public void TestPlanStaysInsideTheOutgoingVideo()
        {
            CustomMixTransition transition = CustomMixTransition.CreateDefault(@"outgoing", @"incoming", CustomMixBarLength.SixteenBars);

            transition.TransitionStart = 30;
            transition.Bars = CustomMixBarLength.SixteenBars;

            CustomMixPlan plan = CustomMixPlan.FromTransition(transition, 10, 0, true);

            AddAssert("the transition starts inside the video", () => plan.StartLead <= 10);
            AddAssert("the transition ends inside the video", () => plan.Duration <= plan.StartLead);
            AddAssert("the plan keeps the transition", () => plan.Transition != null);
        }

        [Test]
        public void TestPreviewLengthCoversTheTransition()
        {
            CustomMixTransition transition = CustomMixTransition.CreateDefault(@"outgoing", @"incoming", CustomMixBarLength.TwoBars);
            CustomMixPlan plan = CustomMixPlan.FromTransition(transition, 100, 0, false);

            AddAssert("the preview plays the transition and its tail",
                () => Math.Abs(CustomMixPreview.GetPreviewLength(plan) - (4 + CustomMixPreview.TAIL_SECONDS)) < 0.0001);
            AddAssert("the preview does not end with the overlap", () => CustomMixPreview.GetPreviewLength(plan) > plan.Duration);

            transition.TransitionStart = 30;
            transition.Bars = CustomMixBarLength.TwoBars;

            CustomMixPlan longLead = CustomMixPlan.FromTransition(transition, 100, 0, false);

            AddAssert("a transition that starts long before it fades is not played to the end of the video",
                () => CustomMixPreview.GetPreviewLength(longLead) < longLead.StartLead);
            AddAssert("the preview still plays the whole transition",
                () => CustomMixPreview.GetPreviewLength(longLead) >= longLead.Duration);

            // When the outgoing video ends before the overlap does, the tail still has to be played so the
            // incoming track is heard settling instead of being cut off.
            CustomMixPlan shortVideo = CustomMixPlan.FromTransition(transition, 3, 0, false);

            AddAssert("the tail is kept when the video ends early", () => CustomMixPreview.GetPreviewLength(shortVideo) > shortVideo.Duration);
            AddAssert("the preview never gets shorter than its minimum", () => CustomMixPreview.GetPreviewLength(new CustomMixPlan()) >= CustomMixPreview.MIN_PREVIEW_LENGTH);
        }

        [Test]
        public void TestPreviewFollowsThePlaybackSpeed()
        {
            AddAssert("the normal speed is kept", () => Math.Abs(CustomMixPreview.ClampPlaybackSpeed(1.5) - 1.5) < 0.0001);
            AddAssert("a slow playback speed is kept", () => Math.Abs(CustomMixPreview.ClampPlaybackSpeed(0.25) - 0.25) < 0.0001);
            AddAssert("a fast playback speed is kept", () => Math.Abs(CustomMixPreview.ClampPlaybackSpeed(4) - 4) < 0.0001);

            AddAssert("a speed below the range is raised to the slowest preview",
                () => Math.Abs(CustomMixPreview.ClampPlaybackSpeed(0) - CustomMixPreview.MIN_PLAYBACK_SPEED) < 0.0001);
            AddAssert("a speed above the range is lowered to the fastest preview",
                () => Math.Abs(CustomMixPreview.ClampPlaybackSpeed(64) - CustomMixPreview.MAX_PLAYBACK_SPEED) < 0.0001);

            AddAssert("a speed that is not a number falls back to the normal speed",
                () => Math.Abs(CustomMixPreview.ClampPlaybackSpeed(double.NaN) - 1) < 0.0001);
        }

        [Test]
        public void TestPlanTrimsTheTailSilence()
        {
            CustomMixTransition transition = CustomMixTransition.CreateDefault(@"outgoing", @"incoming", CustomMixBarLength.TwoBars);

            CustomMixPlan trimmed = CustomMixPlan.FromTransition(transition, 100, 95, true);
            CustomMixPlan untrimmed = CustomMixPlan.FromTransition(transition, 100, 95, false);

            AddAssert("the silence at the end of the outgoing video is cut", () => Math.Abs(trimmed.OutgoingTailSilence - 95) < 0.0001);
            AddAssert("the silence is kept when trimming is off", () => Math.Abs(untrimmed.OutgoingTailSilence) < 0.0001);
        }
    }
}
