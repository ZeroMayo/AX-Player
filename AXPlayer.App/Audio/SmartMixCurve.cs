// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;

namespace AXPlayer.App.Audio
{
    /// <summary>
    /// Which part of a Smart Mix profile a frequency response belongs to.
    /// </summary>
    public enum SmartMixCurveComponent
    {
        /// <summary>
        /// The sum of every axis.
        /// </summary>
        Combined,

        /// <summary>
        /// The volume axis only.
        /// </summary>
        Volume,

        /// <summary>
        /// The equalizer axis only.
        /// </summary>
        Equalizer,

        /// <summary>
        /// The filter axis only.
        /// </summary>
        Filter,
    }

    /// <summary>
    /// A second order biquad filter in normalised form, as used by the Smart Mix mixer and its graph.
    /// </summary>
    public readonly record struct SmartMixBiquad(double B0, double B1, double B2, double A0, double A1, double A2)
    {
        /// <summary>
        /// Whether this filter is exactly an identity filter.
        /// </summary>
        public bool IsIdentity => A0 != 0
                                   && Math.Abs(B0 - A0) < 1e-12
                                   && Math.Abs(B1 - A1) < 1e-12
                                   && Math.Abs(B2 - A2) < 1e-12;

        /// <summary>
        /// Returns the magnitude of the frequency response at the given frequency, in decibels.
        /// </summary>
        public double MagnitudeDb(double frequency, double sampleRate)
        {
            if (A0 == 0 || sampleRate <= 0 || frequency <= 0)
                return 0;

            double w = 2 * Math.PI * Math.Clamp(frequency, 1, sampleRate * 0.499) / sampleRate;
            double cosW = Math.Cos(w);
            double cos2W = Math.Cos(2 * w);
            double sinW = Math.Sin(w);
            double sin2W = Math.Sin(2 * w);

            double numeratorReal = B0 + B1 * cosW + B2 * cos2W;
            double numeratorImaginary = -(B1 * sinW + B2 * sin2W);
            double denominatorReal = A0 + A1 * cosW + A2 * cos2W;
            double denominatorImaginary = -(A1 * sinW + A2 * sin2W);

            double numeratorPower = numeratorReal * numeratorReal + numeratorImaginary * numeratorImaginary;
            double denominatorPower = denominatorReal * denominatorReal + denominatorImaginary * denominatorImaginary;

            if (denominatorPower <= 0)
                return 0;

            return 10 * Math.Log10(numeratorPower / denominatorPower);
        }
    }

    /// <summary>
    /// Builds the filters used by Smart Mix and computes their combined frequency response.
    /// </summary>
    public static class SmartMixCurve
    {
        /// <summary>
        /// The lowest frequency the graph displays, in hertz.
        /// </summary>
        public const double MIN_FREQUENCY = 20;

        /// <summary>
        /// The highest frequency the graph displays, in hertz.
        /// </summary>
        public const double MAX_FREQUENCY = 20000;

        /// <summary>
        /// The lowest gain the graph displays, in decibels.
        /// </summary>
        public const double MIN_GAIN_DB = -24;

        /// <summary>
        /// The highest gain the graph displays, in decibels.
        /// </summary>
        public const double MAX_GAIN_DB = 6;

        /// <summary>
        /// The sample rate assumed when no real one is available.
        /// </summary>
        public const double DEFAULT_SAMPLE_RATE = 44100;

        /// <summary>
        /// Returns the center frequency of a graph point.
        /// </summary>
        /// <param name="index">The zero-based index of the point.</param>
        /// <param name="count">The number of points.</param>
        public static double FrequencyAt(int index, int count)
        {
            if (count <= 1)
                return MIN_FREQUENCY;

            double ratio = Math.Clamp(index, 0, count - 1) / (double)(count - 1);

            return MIN_FREQUENCY * Math.Pow(MAX_FREQUENCY / MIN_FREQUENCY, ratio);
        }

        /// <summary>
        /// Returns the frequency response of one component of the profile, in decibels.
        /// </summary>
        public static double MagnitudeDb(SmartMixSettingsState state, SmartMixCurveComponent component, double frequency, double sampleRate = DEFAULT_SAMPLE_RATE)
        {
            switch (component)
            {
                case SmartMixCurveComponent.Volume:
                    return 20 * Math.Log10(state.VolumeGain);

                case SmartMixCurveComponent.Equalizer:
                    return shelvesDb(state, frequency, sampleRate);

                case SmartMixCurveComponent.Filter:
                    return filtersDb(state, frequency, sampleRate);

                default:
                    return 20 * Math.Log10(state.VolumeGain) + shelvesDb(state, frequency, sampleRate) + filtersDb(state, frequency, sampleRate);
            }
        }

        /// <summary>
        /// Returns the frequency response of a whole profile, in decibels.
        /// </summary>
        public static double MagnitudeDb(SmartMixProfile profile, double frequency, double sampleRate = DEFAULT_SAMPLE_RATE)
            => MagnitudeDb(profile.ToState(), SmartMixCurveComponent.Combined, frequency, sampleRate);

        /// <summary>
        /// Creates a low shelf filter.
        /// </summary>
        public static SmartMixBiquad LowShelf(double frequency, double gainDb, double q, double sampleRate)
        {
            double a = Math.Pow(10, gainDb / 40);
            double w0 = 2 * Math.PI * clampFrequency(frequency, sampleRate) / sampleRate;
            double cosW0 = Math.Cos(w0);
            double alpha = Math.Sin(w0) / (2 * q);
            double sqrtA = Math.Sqrt(a);
            double twoSqrtAAlpha = 2 * sqrtA * alpha;

            return new SmartMixBiquad(
                a * ((a + 1) - (a - 1) * cosW0 + twoSqrtAAlpha),
                2 * a * ((a - 1) - (a + 1) * cosW0),
                a * ((a + 1) - (a - 1) * cosW0 - twoSqrtAAlpha),
                (a + 1) + (a - 1) * cosW0 + twoSqrtAAlpha,
                -2 * ((a - 1) + (a + 1) * cosW0),
                (a + 1) + (a - 1) * cosW0 - twoSqrtAAlpha);
        }

        /// <summary>
        /// Creates a high shelf filter.
        /// </summary>
        public static SmartMixBiquad HighShelf(double frequency, double gainDb, double q, double sampleRate)
        {
            double a = Math.Pow(10, gainDb / 40);
            double w0 = 2 * Math.PI * clampFrequency(frequency, sampleRate) / sampleRate;
            double cosW0 = Math.Cos(w0);
            double alpha = Math.Sin(w0) / (2 * q);
            double sqrtA = Math.Sqrt(a);
            double twoSqrtAAlpha = 2 * sqrtA * alpha;

            return new SmartMixBiquad(
                a * ((a + 1) + (a - 1) * cosW0 + twoSqrtAAlpha),
                -2 * a * ((a - 1) + (a + 1) * cosW0),
                a * ((a + 1) + (a - 1) * cosW0 - twoSqrtAAlpha),
                (a + 1) - (a - 1) * cosW0 + twoSqrtAAlpha,
                2 * ((a - 1) - (a + 1) * cosW0),
                (a + 1) - (a - 1) * cosW0 - twoSqrtAAlpha);
        }

        /// <summary>
        /// Creates a high-pass filter.
        /// </summary>
        public static SmartMixBiquad HighPass(double frequency, double q, double sampleRate)
        {
            double w0 = 2 * Math.PI * clampFrequency(frequency, sampleRate) / sampleRate;
            double cosW0 = Math.Cos(w0);
            double alpha = Math.Sin(w0) / (2 * q);

            return new SmartMixBiquad(
                (1 + cosW0) / 2,
                -(1 + cosW0),
                (1 + cosW0) / 2,
                1 + alpha,
                -2 * cosW0,
                1 - alpha);
        }

        /// <summary>
        /// Creates a low-pass filter.
        /// </summary>
        public static SmartMixBiquad LowPass(double frequency, double q, double sampleRate)
        {
            double w0 = 2 * Math.PI * clampFrequency(frequency, sampleRate) / sampleRate;
            double cosW0 = Math.Cos(w0);
            double alpha = Math.Sin(w0) / (2 * q);

            return new SmartMixBiquad(
                (1 - cosW0) / 2,
                1 - cosW0,
                (1 - cosW0) / 2,
                1 + alpha,
                -2 * cosW0,
                1 - alpha);
        }

        private static double shelvesDb(SmartMixSettingsState state, double frequency, double sampleRate)
        {
            double total = 0;

            if (Math.Abs(state.LowShelfGainDb) > 0.0001)
                total += LowShelf(SmartMixProfile.LOW_SHELF_FREQUENCY, state.LowShelfGainDb, SmartMixProfile.SHELF_Q, sampleRate).MagnitudeDb(frequency, sampleRate);

            if (Math.Abs(state.HighShelfGainDb) > 0.0001)
                total += HighShelf(SmartMixProfile.HIGH_SHELF_FREQUENCY, state.HighShelfGainDb, SmartMixProfile.SHELF_Q, sampleRate).MagnitudeDb(frequency, sampleRate);

            return total;
        }

        private static double filtersDb(SmartMixSettingsState state, double frequency, double sampleRate)
        {
            double total = 0;

            if (state.HighPassActive)
                total += HighPass(state.HighPassFrequency, SmartMixProfile.FILTER_Q, sampleRate).MagnitudeDb(frequency, sampleRate);

            if (state.LowPassActive)
                total += LowPass(state.LowPassFrequency, SmartMixProfile.FILTER_Q, sampleRate).MagnitudeDb(frequency, sampleRate);

            return total;
        }

        private static double clampFrequency(double frequency, double sampleRate)
            => Math.Clamp(frequency, 1, Math.Max(1, sampleRate * 0.45));
    }
}
