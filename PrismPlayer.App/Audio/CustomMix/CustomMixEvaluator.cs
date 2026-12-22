// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;

namespace PrismPlayer.App.Audio.CustomMix
{
    /// <summary>
    /// The audio values of a custom mix transition at a single point in time.
    /// </summary>
    /// <param name="OutgoingVolume">The gain of the outgoing player, from <c>0</c> to <c>1</c>.</param>
    /// <param name="IncomingVolume">The gain of the incoming player, from <c>0</c> to <c>1</c>.</param>
    /// <param name="LowPassCutoff">The cutoff of the low-pass filter in hertz.</param>
    /// <param name="HighPassCutoff">The cutoff of the high-pass filter in hertz.</param>
    /// <param name="ReverbWetMix">The wet mix of the reverb, from <c>0</c> to <c>1</c>.</param>
    /// <param name="BassGain">The gain of the bass shelf in decibels.</param>
    public readonly record struct CustomMixMixState(
        double OutgoingVolume,
        double IncomingVolume,
        double LowPassCutoff,
        double HighPassCutoff,
        double ReverbWetMix,
        double BassGain)
    {
        public static CustomMixMixState Neutral => new CustomMixMixState(
            1,
            1,
            CustomMixEffectRanges.GetNeutralValue(CustomMixEffectType.LowPass),
            CustomMixEffectRanges.GetNeutralValue(CustomMixEffectType.HighPass),
            CustomMixEffectRanges.GetNeutralValue(CustomMixEffectType.Reverb),
            CustomMixEffectRanges.GetNeutralValue(CustomMixEffectType.BassCutoff));

        /// <summary>
        /// Whether every effect of the state leaves the audio untouched.
        /// </summary>
        public bool IsNeutral =>
            Math.Abs(LowPassCutoff - CustomMixEffectRanges.GetNeutralValue(CustomMixEffectType.LowPass)) < 0.5
            && Math.Abs(HighPassCutoff - CustomMixEffectRanges.GetNeutralValue(CustomMixEffectType.HighPass)) < 0.5
            && Math.Abs(ReverbWetMix - CustomMixEffectRanges.GetNeutralValue(CustomMixEffectType.Reverb)) < 0.001
            && Math.Abs(BassGain - CustomMixEffectRanges.GetNeutralValue(CustomMixEffectType.BassCutoff)) < 0.01;
    }

    /// <summary>
    /// Turns the curves of a <see cref="CustomMixTransition"/> into the values that are applied to the audio.
    /// </summary>
    /// <remarks>
    /// The volume of each track is applied to its own player, so it is evaluated per track and stays exact.
    /// The remaining effects can only be applied to the mixer both players share, so their strength is blended
    /// between the two tracks: each track contributes its effect in proportion to its own volume, which means an
    /// effect sweeps in while its track fades in and disappears with it.
    /// </remarks>
    public static class CustomMixEvaluator
    {
        /// <summary>
        /// Evaluates the transition at the given progress.
        /// </summary>
        /// <param name="transition">The transition to evaluate.</param>
        /// <param name="progress">The position inside the transition, from its start (<c>0</c>) to its end (<c>1</c>).</param>
        public static CustomMixMixState Evaluate(CustomMixTransition transition, double progress)
        {
            if (transition == null)
                return CustomMixMixState.Neutral;

            progress = double.IsNaN(progress) ? 0 : Math.Clamp(progress, 0, 1);

            double outgoingVolume = evaluateVolume(transition.Outgoing, progress);
            double incomingVolume = evaluateVolume(transition.Incoming, progress);

            double totalVolume = outgoingVolume + incomingVolume;
            double outgoingWeight;
            double incomingWeight;

            if (totalVolume <= 0.0001)
            {
                // Both tracks are silent, so only the position inside the transition decides who dominates.
                outgoingWeight = 1 - progress;
                incomingWeight = progress;
            }
            else
            {
                outgoingWeight = outgoingVolume / totalVolume;
                incomingWeight = incomingVolume / totalVolume;
            }

            return new CustomMixMixState(
                outgoingVolume,
                incomingVolume,
                blend(transition, CustomMixEffectType.LowPass, progress, outgoingWeight, incomingWeight),
                blend(transition, CustomMixEffectType.HighPass, progress, outgoingWeight, incomingWeight),
                blend(transition, CustomMixEffectType.Reverb, progress, outgoingWeight, incomingWeight),
                blend(transition, CustomMixEffectType.BassCutoff, progress, outgoingWeight, incomingWeight));
        }

        private static double evaluateVolume(CustomMixChannelEffects? channel, double progress)
        {
            CustomMixCurve? curve = channel?.GetCurve(CustomMixEffectType.Volume);

            // A track without a volume curve is heard at full volume instead of disappearing.
            double volume = curve == null || !curve.Enabled ? 1 : curve.Evaluate(progress);

            return Math.Clamp(volume, 0, 1);
        }

        private static double blend(CustomMixTransition transition, CustomMixEffectType type, double progress, double outgoingWeight, double incomingWeight)
        {
            double outgoingActivation = activation(transition.Outgoing, type, progress);
            double incomingActivation = activation(transition.Incoming, type, progress);

            double blended = (outgoingActivation * outgoingWeight) + (incomingActivation * incomingWeight);

            return CustomMixEffectRanges.FromActivation(type, blended);
        }

        private static double activation(CustomMixChannelEffects? channel, CustomMixEffectType type, double progress)
        {
            CustomMixCurve? curve = channel?.GetCurve(type);

            if (curve == null || !curve.Enabled)
                return CustomMixEffectRanges.ToActivation(type, CustomMixEffectRanges.GetNeutralValue(type));

            return CustomMixEffectRanges.ToActivation(type, curve.Evaluate(progress));
        }
    }
}
