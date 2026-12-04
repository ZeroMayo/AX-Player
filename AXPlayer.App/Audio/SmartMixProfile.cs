// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;

namespace AXPlayer.App.Audio
{
    /// <summary>
    /// A per-video Smart Mix profile. Every axis is normalised to [<see cref="MIN_VALUE"/>, <see cref="MAX_VALUE"/>]
    /// with <c>0</c> meaning "no change", so a neutral profile reproduces the original audio exactly.
    /// </summary>
    /// <param name="Volume">The volume axis. Positive values make the track louder, negative values make it quieter.</param>
    /// <param name="Equalizer">The equalizer axis. Positive values lower the treble, negative values lower the bass.</param>
    /// <param name="Filter">The filter axis. Positive values apply a rising high-pass filter, negative values a falling low-pass filter.</param>
    public readonly record struct SmartMixProfile(float Volume, float Equalizer, float Filter)
    {
        /// <summary>
        /// The lowest value every axis can take.
        /// </summary>
        public const float MIN_VALUE = -1f;

        /// <summary>
        /// The highest value every axis can take.
        /// </summary>
        public const float MAX_VALUE = 1f;

        /// <summary>
        /// The gain applied at the top of the volume axis, in decibels.
        /// </summary>
        public const float MAX_VOLUME_BOOST_DB = 6f;

        /// <summary>
        /// The attenuation applied at the bottom of the volume axis, in decibels.
        /// </summary>
        public const float MAX_VOLUME_CUT_DB = 12f;

        /// <summary>
        /// The maximum shelf gain applied by the equalizer axis, in decibels.
        /// </summary>
        public const float MAX_EQUALIZER_DB = 12f;

        /// <summary>
        /// The corner frequency of the low shelf that the bottom half of the equalizer axis controls, in hertz.
        /// </summary>
        public const float LOW_SHELF_FREQUENCY = 160f;

        /// <summary>
        /// The corner frequency of the high shelf that the top half of the equalizer axis controls, in hertz.
        /// </summary>
        public const float HIGH_SHELF_FREQUENCY = 3200f;

        /// <summary>
        /// The Q used by both equalizer shelves.
        /// </summary>
        public const float SHELF_Q = 0.7f;

        /// <summary>
        /// The cutoff of the high-pass filter before the filter axis starts moving it upwards, in hertz.
        /// </summary>
        public const float HIGH_PASS_MIN_FREQUENCY = 20f;

        /// <summary>
        /// The cutoff of the high-pass filter at the top of the filter axis, in hertz.
        /// </summary>
        public const float HIGH_PASS_MAX_FREQUENCY = 4000f;

        /// <summary>
        /// The cutoff of the low-pass filter at the bottom of the filter axis, in hertz.
        /// </summary>
        public const float LOW_PASS_MIN_FREQUENCY = 500f;

        /// <summary>
        /// The cutoff of the low-pass filter before the filter axis starts moving it downwards, in hertz.
        /// </summary>
        public const float LOW_PASS_MAX_FREQUENCY = 20000f;

        /// <summary>
        /// The Q used by both filters.
        /// </summary>
        public const float FILTER_Q = 0.70710677f;

        /// <summary>
        /// The size of the dead zone around the centre of an axis. Values inside it leave the axis inactive.
        /// </summary>
        public const float DEAD_ZONE = 0.005f;

        /// <summary>
        /// A profile that leaves the audio untouched.
        /// </summary>
        public static SmartMixProfile Neutral => default;

        /// <summary>
        /// Whether this profile leaves the audio untouched.
        /// </summary>
        public bool IsNeutral => Volume == 0 && Equalizer == 0 && Filter == 0;

        /// <summary>
        /// Whether the equalizer axis currently changes anything.
        /// </summary>
        public bool HasEqualizer => Math.Abs(Equalizer) > DEAD_ZONE;

        /// <summary>
        /// Whether the filter axis currently changes anything.
        /// </summary>
        public bool HasFilter => Math.Abs(Filter) > DEAD_ZONE;

        /// <summary>
        /// This profile with every axis clamped into its supported range and rounded to the stored precision.
        /// </summary>
        public SmartMixProfile Normalised => new SmartMixProfile(round(Volume), round(Equalizer), round(Filter));

        /// <summary>
        /// The gain of the volume axis, in decibels.
        /// </summary>
        public double VolumeDb => Volume >= 0 ? Volume * MAX_VOLUME_BOOST_DB : Volume * MAX_VOLUME_CUT_DB;

        /// <summary>
        /// The linear gain produced by the volume axis.
        /// </summary>
        public double VolumeGain => Math.Pow(10, VolumeDb / 20);

        /// <summary>
        /// The gain of the low shelf produced by the equalizer axis, in decibels.
        /// </summary>
        public double LowShelfGainDb => Math.Min(Equalizer, 0) * MAX_EQUALIZER_DB;

        /// <summary>
        /// The gain of the high shelf produced by the equalizer axis, in decibels.
        /// </summary>
        public double HighShelfGainDb => -Math.Max(Equalizer, 0) * MAX_EQUALIZER_DB;

        /// <summary>
        /// The cutoff of the high-pass filter produced by the filter axis, in hertz.
        /// </summary>
        public double HighPassFrequency => HIGH_PASS_MIN_FREQUENCY * Math.Pow(HIGH_PASS_MAX_FREQUENCY / HIGH_PASS_MIN_FREQUENCY, Math.Max(Filter, 0));

        /// <summary>
        /// The cutoff of the low-pass filter produced by the filter axis, in hertz.
        /// </summary>
        public double LowPassFrequency => LOW_PASS_MAX_FREQUENCY * Math.Pow(LOW_PASS_MIN_FREQUENCY / LOW_PASS_MAX_FREQUENCY, Math.Max(-Filter, 0));

        /// <summary>
        /// Converts the profile into the parameters used by the mixer.
        /// </summary>
        public SmartMixSettingsState ToState() => new SmartMixSettingsState(
            VolumeGain,
            LowShelfGainDb,
            HighShelfGainDb,
            HighPassFrequency,
            LowPassFrequency,
            Filter > DEAD_ZONE,
            Filter < -DEAD_ZONE);

        private static float round(float value)
        {
            float clamped = Math.Clamp(value, MIN_VALUE, MAX_VALUE);
            float rounded = MathF.Round(clamped, 2);

            return Math.Abs(rounded) < 0.005f ? 0 : rounded;
        }
    }

    /// <summary>
    /// The mixer parameters derived from a <see cref="SmartMixProfile"/>. Keeping them separate from the profile
    /// makes it possible to hand the processor a blended target while a crossfade is running.
    /// </summary>
    /// <param name="VolumeGain">The linear gain of the volume axis.</param>
    /// <param name="LowShelfGainDb">The gain of the low shelf, in decibels.</param>
    /// <param name="HighShelfGainDb">The gain of the high shelf, in decibels.</param>
    /// <param name="HighPassFrequency">The cutoff of the high-pass filter, in hertz.</param>
    /// <param name="LowPassFrequency">The cutoff of the low-pass filter, in hertz.</param>
    /// <param name="HighPassActive">Whether the high-pass filter is currently applied.</param>
    /// <param name="LowPassActive">Whether the low-pass filter is currently applied.</param>
    public readonly record struct SmartMixSettingsState(
        double VolumeGain,
        double LowShelfGainDb,
        double HighShelfGainDb,
        double HighPassFrequency,
        double LowPassFrequency,
        bool HighPassActive,
        bool LowPassActive)
    {
        /// <summary>
        /// The parameters of a profile that leaves the audio untouched.
        /// </summary>
        public static SmartMixSettingsState Neutral => new SmartMixSettingsState(
            1,
            0,
            0,
            SmartMixProfile.HIGH_PASS_MIN_FREQUENCY,
            SmartMixProfile.LOW_PASS_MAX_FREQUENCY,
            false,
            false);

        /// <summary>
        /// Whether these parameters leave the audio untouched.
        /// </summary>
        public bool IsNeutral => !HighPassActive && !LowPassActive && Math.Abs(VolumeGain - 1) < 0.0001 && Math.Abs(LowShelfGainDb) < 0.0001 && Math.Abs(HighShelfGainDb) < 0.0001;

        /// <summary>
        /// Blends the three axes of two profiles by the given weights. The weights are normalised first,
        /// so only their ratio matters. Blending the axes instead of the derived parameters keeps the
        /// endpoints exact and sweeps filters evenly across the spectrum.
        /// </summary>
        public static SmartMixSettingsState Blend(SmartMixProfile outgoing, double outgoingWeight, SmartMixProfile incoming, double incomingWeight)
        {
            double totalWeight = outgoingWeight + incomingWeight;

            if (totalWeight <= 0)
                return outgoingWeight >= incomingWeight ? outgoing.ToState() : incoming.ToState();

            double outgoingRatio = outgoingWeight / totalWeight;
            double incomingRatio = incomingWeight / totalWeight;

            return new SmartMixProfile(
                (float)(outgoing.Volume * outgoingRatio + incoming.Volume * incomingRatio),
                (float)(outgoing.Equalizer * outgoingRatio + incoming.Equalizer * incomingRatio),
                (float)(outgoing.Filter * outgoingRatio + incoming.Filter * incomingRatio)).ToState();
        }
    }
}
