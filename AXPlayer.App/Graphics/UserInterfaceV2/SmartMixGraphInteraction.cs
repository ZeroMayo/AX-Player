// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using AXPlayer.App.Audio;
using osuTK;

namespace AXPlayer.App.Graphics.UserInterfaceV2
{
    /// <summary>
    /// Maps between pointer positions inside the Smart Mix graph and the three editable axes.
    /// The volume axis lives on the left rail, the equalizer axis on the right rail and the filter
    /// axis on the bottom rail, so every axis can be dragged without the others getting in the way.
    /// </summary>
    public static class SmartMixGraphInteraction
    {
        /// <summary>
        /// The distance in pixels between the plot edge and an axis rail.
        /// </summary>
        public const float RAIL_INSET = 8;

        /// <summary>
        /// How close a pointer has to be to a handle for that handle to be picked instead of the
        /// closest rail.
        /// </summary>
        public const float HANDLE_HIT_RADIUS = 22;

        /// <summary>
        /// The position of the handle of the given axis inside a plot of the given size.
        /// </summary>
        public static Vector2 HandlePosition(SmartMixCurveComponent axis, float value, Vector2 size)
        {
            float fraction = toFraction(value);
            float innerWidth = Math.Max(1, size.X - RAIL_INSET * 2);
            float innerHeight = Math.Max(1, size.Y - RAIL_INSET * 2);

            return axis switch
            {
                SmartMixCurveComponent.Volume => new Vector2(RAIL_INSET, RAIL_INSET + (1 - fraction) * innerHeight),
                SmartMixCurveComponent.Equalizer => new Vector2(size.X - RAIL_INSET, RAIL_INSET + (1 - fraction) * innerHeight),
                SmartMixCurveComponent.Filter => new Vector2(RAIL_INSET + fraction * innerWidth, size.Y - RAIL_INSET),
                _ => new Vector2(RAIL_INSET, RAIL_INSET + (1 - fraction) * innerHeight),
            };
        }

        /// <summary>
        /// The axis value represented by a pointer position inside a plot of the given size.
        /// </summary>
        public static float ValueAt(SmartMixCurveComponent axis, Vector2 position, Vector2 size)
        {
            float innerWidth = Math.Max(1, size.X - RAIL_INSET * 2);
            float innerHeight = Math.Max(1, size.Y - RAIL_INSET * 2);

            return axis switch
            {
                SmartMixCurveComponent.Filter => toValue((position.X - RAIL_INSET) / innerWidth),
                _ => toValue(1 - (position.Y - RAIL_INSET) / innerHeight),
            };
        }

        /// <summary>
        /// The axis whose rail is closest to the given pointer position.
        /// </summary>
        public static SmartMixCurveComponent AxisAt(Vector2 position, Vector2 size)
        {
            float left = position.X;
            float right = size.X - position.X;
            float bottom = size.Y - position.Y;

            if (left <= right && left <= bottom)
                return SmartMixCurveComponent.Volume;

            return right <= bottom ? SmartMixCurveComponent.Equalizer : SmartMixCurveComponent.Filter;
        }

        /// <summary>
        /// The axis a pointer gesture belongs to. A handle close to the pointer always wins so the
        /// handles stay reachable even when the pointer sits in the middle of the plot.
        /// </summary>
        public static SmartMixCurveComponent AxisAt(Vector2 position, Vector2 size, float volume, float equalizer, float filter)
        {
            Vector2 volumePosition = HandlePosition(SmartMixCurveComponent.Volume, volume, size);
            Vector2 equalizerPosition = HandlePosition(SmartMixCurveComponent.Equalizer, equalizer, size);
            Vector2 filterPosition = HandlePosition(SmartMixCurveComponent.Filter, filter, size);

            float volumeDistance = (position - volumePosition).LengthSquared;
            float equalizerDistance = (position - equalizerPosition).LengthSquared;
            float filterDistance = (position - filterPosition).LengthSquared;
            float threshold = HANDLE_HIT_RADIUS * HANDLE_HIT_RADIUS;

            if (volumeDistance <= threshold && volumeDistance <= equalizerDistance && volumeDistance <= filterDistance)
                return SmartMixCurveComponent.Volume;

            if (equalizerDistance <= threshold && equalizerDistance <= filterDistance)
                return SmartMixCurveComponent.Equalizer;

            if (filterDistance <= threshold)
                return SmartMixCurveComponent.Filter;

            return AxisAt(position, size);
        }

        private static float toFraction(float value) => (Math.Clamp(value, SmartMixProfile.MIN_VALUE, SmartMixProfile.MAX_VALUE) + 1) / 2;

        private static float toValue(float fraction) => Math.Clamp(fraction * 2 - 1, SmartMixProfile.MIN_VALUE, SmartMixProfile.MAX_VALUE);
    }
}
