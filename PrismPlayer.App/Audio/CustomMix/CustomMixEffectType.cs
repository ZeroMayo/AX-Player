// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;

namespace PrismPlayer.App.Audio.CustomMix
{
    /// <summary>
    /// The audio effects that can be added to a track of a custom mix transition.
    /// </summary>
    /// <remarks>
    /// A custom mix transition holds two tracks (the outgoing and the incoming video) and each of them
    /// may use every effect of this list exactly once.
    /// </remarks>
    public enum CustomMixEffectType
    {
        /// <summary>
        /// The gain of the track, from silence (<c>0</c>) to its full volume (<c>1</c>).
        /// </summary>
        Volume,

        /// <summary>
        /// A low-pass filter. The value is the cutoff frequency in hertz.
        /// </summary>
        LowPass,

        /// <summary>
        /// A high-pass filter. The value is the cutoff frequency in hertz.
        /// </summary>
        HighPass,

        /// <summary>
        /// A reverb effect. The value is the wet mix, from fully dry (<c>0</c>) to fully wet (<c>1</c>).
        /// </summary>
        Reverb,

        /// <summary>
        /// A low shelf filter that cuts or boosts the bass. The value is the gain in decibels.
        /// </summary>
        BassCutoff,
    }

    /// <summary>
    /// Value ranges and neutral values of every <see cref="CustomMixEffectType"/>.
    /// </summary>
    public static class CustomMixEffectRanges
    {
        /// <summary>
        /// The lowest frequency a low-pass or high-pass filter can be set to.
        /// </summary>
        public const double MIN_FREQUENCY = 20;

        /// <summary>
        /// The highest frequency a low-pass or high-pass filter can be set to.
        /// </summary>
        /// <remarks>
        /// This matches the upper bound of the equalizer filters of the audio editor and stays below nyquist.
        /// </remarks>
        public const double MAX_FREQUENCY = Effects.AudioFilter.MAX_LOWPASS_CUTOFF;

        /// <summary>
        /// The centre frequency of the shelf filter used for <see cref="CustomMixEffectType.BassCutoff"/>.
        /// </summary>
        public const double BASS_SHELF_FREQUENCY = 120;

        /// <summary>
        /// The strongest bass cut the shelf filter can apply, in decibels.
        /// </summary>
        public const double MIN_BASS_GAIN = -24;

        /// <summary>
        /// The strongest bass boost the shelf filter can apply, in decibels.
        /// </summary>
        public const double MAX_BASS_GAIN = 24;

        /// <summary>
        /// The smallest step a value can be edited with.
        /// </summary>
        public static double GetPrecision(CustomMixEffectType type) => type switch
        {
            CustomMixEffectType.Volume => 0.01,
            CustomMixEffectType.Reverb => 0.01,
            CustomMixEffectType.BassCutoff => 0.1,
            _ => 1,
        };

        /// <summary>
        /// The value of the effect that does not change the audio at all.
        /// </summary>
        public static double GetNeutralValue(CustomMixEffectType type) => type switch
        {
            CustomMixEffectType.Volume => 1,
            CustomMixEffectType.LowPass => MAX_FREQUENCY,
            CustomMixEffectType.HighPass => MIN_FREQUENCY,
            CustomMixEffectType.Reverb => 0,
            CustomMixEffectType.BassCutoff => 0,
            _ => throw new ArgumentOutOfRangeException(nameof(type)),
        };

        /// <summary>
        /// The lowest value a control point of the effect can hold.
        /// </summary>
        public static double GetMinValue(CustomMixEffectType type) => type switch
        {
            CustomMixEffectType.Volume => 0,
            CustomMixEffectType.LowPass => MIN_FREQUENCY,
            CustomMixEffectType.HighPass => MIN_FREQUENCY,
            CustomMixEffectType.Reverb => 0,
            CustomMixEffectType.BassCutoff => MIN_BASS_GAIN,
            _ => throw new ArgumentOutOfRangeException(nameof(type)),
        };

        /// <summary>
        /// The highest value a control point of the effect can hold.
        /// </summary>
        public static double GetMaxValue(CustomMixEffectType type) => type switch
        {
            CustomMixEffectType.Volume => 1,
            CustomMixEffectType.LowPass => MAX_FREQUENCY,
            CustomMixEffectType.HighPass => MAX_FREQUENCY,
            CustomMixEffectType.Reverb => 1,
            CustomMixEffectType.BassCutoff => MAX_BASS_GAIN,
            _ => throw new ArgumentOutOfRangeException(nameof(type)),
        };

        /// <summary>
        /// Clamps a value to the range of the given effect and rounds it to the precision of the effect.
        /// </summary>
        public static double Clamp(CustomMixEffectType type, double value)
        {
            if (double.IsNaN(value))
                return GetNeutralValue(type);

            double min = GetMinValue(type);
            double max = GetMaxValue(type);
            double precision = GetPrecision(type);

            value = Math.Clamp(value, min, max);

            if (precision > 0)
                value = Math.Round(value / precision, MidpointRounding.AwayFromZero) * precision;

            return Math.Clamp(value, min, max);
        }

        /// <summary>
        /// Whether the effect is heard when its value is set to the given value.
        /// </summary>
        public static bool IsNeutral(CustomMixEffectType type, double value) => Math.Abs(value - GetNeutralValue(type)) <= GetPrecision(type) / 2;

        /// <summary>
        /// Maps a value of the effect onto the vertical axis of a curve display, from <c>0</c> (bottom) to
        /// <c>1</c> (top).
        /// </summary>
        /// <remarks>
        /// Frequencies are mapped logarithmically, because that is how they are heard.
        /// </remarks>
        public static double ToUnit(CustomMixEffectType type, double value)
        {
            double min = GetMinValue(type);
            double max = GetMaxValue(type);

            if (max <= min)
                return 0;

            value = Math.Clamp(value, min, max);

            switch (type)
            {
                case CustomMixEffectType.LowPass:
                case CustomMixEffectType.HighPass:
                    return Math.Log(Math.Max(value, min) / min) / Math.Log(max / min);

                default:
                    return (value - min) / (max - min);
            }
        }

        /// <summary>
        /// The inverse of <see cref="ToUnit"/>.
        /// </summary>
        public static double FromUnit(CustomMixEffectType type, double unit)
        {
            double min = GetMinValue(type);
            double max = GetMaxValue(type);

            unit = Math.Clamp(unit, 0, 1);

            switch (type)
            {
                case CustomMixEffectType.LowPass:
                case CustomMixEffectType.HighPass:
                    return Clamp(type, min * Math.Pow(max / min, unit));

                default:
                    return Clamp(type, min + ((max - min) * unit));
            }
        }

        /// <summary>
        /// Converts a value into an activation between <c>0</c> (the effect is not applied at all) and <c>1</c>
        /// (the effect is applied as strongly as the value allows).
        /// </summary>
        /// <remarks>
        /// Activations are the domain in which the values of both tracks of a transition are blended, because
        /// they treat the neutral value of every effect as "nothing happens" instead of an arbitrary number.
        /// </remarks>
        public static double ToActivation(CustomMixEffectType type, double value)
        {
            switch (type)
            {
                case CustomMixEffectType.Volume:
                    return Math.Clamp(value, 0, 1);

                case CustomMixEffectType.LowPass:
                    // The highest cutoff lets everything through, so a filter strength of zero means "no filter".
                    return Math.Clamp(1 - (value / MAX_FREQUENCY), 0, 1);

                case CustomMixEffectType.HighPass:
                    // The lowest cutoff lets everything through, so the strength grows logarithmically with the cutoff.
                    return Math.Clamp(Math.Log10(Math.Max(value, MIN_FREQUENCY)) / Math.Log10(MAX_FREQUENCY), 0, 1);

                case CustomMixEffectType.Reverb:
                    return Math.Clamp(value, 0, 1);

                case CustomMixEffectType.BassCutoff:
                    return Math.Clamp(value / MAX_BASS_GAIN, -1, 1);

                default:
                    throw new ArgumentOutOfRangeException(nameof(type));
            }
        }

        /// <summary>
        /// Converts an activation produced by <see cref="ToActivation"/> back into a value of the effect.
        /// </summary>
        public static double FromActivation(CustomMixEffectType type, double activation)
        {
            switch (type)
            {
                case CustomMixEffectType.Volume:
                    return Clamp(type, Math.Clamp(activation, 0, 1));

                case CustomMixEffectType.LowPass:
                    return Clamp(type, MAX_FREQUENCY * (1 - Math.Clamp(activation, 0, 1)));

                case CustomMixEffectType.HighPass:
                    return Clamp(type, Math.Pow(10, Math.Clamp(activation, 0, 1) * Math.Log10(MAX_FREQUENCY)));

                case CustomMixEffectType.Reverb:
                    return Clamp(type, Math.Clamp(activation, 0, 1));

                case CustomMixEffectType.BassCutoff:
                    return Clamp(type, Math.Clamp(activation, -1, 1) * MAX_BASS_GAIN);

                default:
                    throw new ArgumentOutOfRangeException(nameof(type));
            }
        }
    }
}
