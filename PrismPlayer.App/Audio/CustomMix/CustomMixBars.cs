// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;

namespace PrismPlayer.App.Audio.CustomMix
{
    /// <summary>
    /// The length of a custom mix transition, counted in bars of a 4/4 measure.
    /// </summary>
    public enum CustomMixBarLength
    {
        /// <summary>
        /// Two bars.
        /// </summary>
        TwoBars = 2,

        /// <summary>
        /// Four bars.
        /// </summary>
        FourBars = 4,

        /// <summary>
        /// Eight bars.
        /// </summary>
        EightBars = 8,

        /// <summary>
        /// Sixteen bars.
        /// </summary>
        SixteenBars = 16,
    }

    /// <summary>
    /// Converts the bar length of a transition into seconds.
    /// </summary>
    /// <remarks>
    /// A transition is measured in musical bars so it lines up with the beat of the music. The player does not
    /// analyse the tempo of a video, so the bars are counted at a fixed 120 BPM and 4/4 time, which makes a bar
    /// two seconds long. The seconds are shown next to the bars, so the resulting length is always visible.
    /// </remarks>
    public static class CustomMixBars
    {
        /// <summary>
        /// The tempo the bars are counted at, in beats per minute.
        /// </summary>
        public const double TEMPO_BPM = 120;

        /// <summary>
        /// The number of beats in a bar.
        /// </summary>
        public const int BEATS_PER_BAR = 4;

        /// <summary>
        /// How long a single bar is, in seconds.
        /// </summary>
        public const double SECONDS_PER_BAR = BEATS_PER_BAR * 60 / TEMPO_BPM;

        /// <summary>
        /// Every bar length a transition can have, shortest first.
        /// </summary>
        public static readonly CustomMixBarLength[] All =
        {
            CustomMixBarLength.TwoBars,
            CustomMixBarLength.FourBars,
            CustomMixBarLength.EightBars,
            CustomMixBarLength.SixteenBars,
        };

        /// <summary>
        /// The length of the given bar count, in seconds.
        /// </summary>
        public static double ToSeconds(CustomMixBarLength bars) => (int)bars * SECONDS_PER_BAR;

        /// <summary>
        /// The bar length closest to the given duration, in seconds.
        /// </summary>
        public static CustomMixBarLength FromSeconds(double seconds)
        {
            CustomMixBarLength closest = All[0];
            double closestDistance = double.MaxValue;

            foreach (CustomMixBarLength bars in All)
            {
                double distance = Math.Abs(ToSeconds(bars) - seconds);

                if (distance >= closestDistance)
                    continue;

                closest = bars;
                closestDistance = distance;
            }

            return closest;
        }

        /// <summary>
        /// Whether the given value is one of the bar lengths a transition can have.
        /// </summary>
        public static bool IsDefined(CustomMixBarLength bars) => Array.IndexOf(All, bars) >= 0;
    }
}
