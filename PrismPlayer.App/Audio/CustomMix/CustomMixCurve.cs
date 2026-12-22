// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;

namespace PrismPlayer.App.Audio.CustomMix
{
    /// <summary>
    /// How the value of a control point changes towards the next control point of the curve.
    /// </summary>
    public enum CustomMixCurveShape
    {
        /// <summary>
        /// The value changes at a constant rate.
        /// </summary>
        Linear,

        /// <summary>
        /// The value starts slowly and speeds up.
        /// </summary>
        EaseIn,

        /// <summary>
        /// The value starts quickly and slows down.
        /// </summary>
        EaseOut,

        /// <summary>
        /// The value starts slowly, speeds up and slows down again.
        /// </summary>
        EaseInOut,

        /// <summary>
        /// The value stays the same until the next control point is reached.
        /// </summary>
        Step,
    }

    /// <summary>
    /// A single control point of an effect curve.
    /// </summary>
    public struct CustomMixCurvePoint
    {
        /// <summary>
        /// The position of the point inside the transition, from the start (<c>0</c>) to its end (<c>1</c>).
        /// </summary>
        public double Position { get; set; }

        /// <summary>
        /// The value of the effect at this position.
        /// </summary>
        public double Value { get; set; }

        /// <summary>
        /// How the value changes towards the next control point.
        /// </summary>
        public CustomMixCurveShape Shape { get; set; }

        public override string ToString() => $"{Position:0.###}:{Value:0.###} ({Shape})";
    }

    /// <summary>
    /// The curve of a single effect of a single track of a custom mix transition.
    /// </summary>
    /// <remarks>
    /// Positions are normalised to the transition, so a curve keeps its shape when the transition duration or its
    /// start time is changed. A curve always holds a point at position <c>0</c> and at position <c>1</c>.
    /// </remarks>
    public sealed class CustomMixCurve
    {
        /// <summary>
        /// The smallest distance between two control points.
        /// </summary>
        public const double MIN_POINT_DISTANCE = 0.001;

        /// <summary>
        /// The effect this curve drives.
        /// </summary>
        public CustomMixEffectType Effect { get; set; }

        /// <summary>
        /// Whether the effect is applied while the transition plays.
        /// </summary>
        public bool Enabled { get; set; }

        /// <summary>
        /// The control points of the curve, ordered by their position.
        /// </summary>
        public List<CustomMixCurvePoint> Points { get; set; } = new List<CustomMixCurvePoint>();

        /// <summary>
        /// Creates the curve of an effect with a single value that never changes.
        /// </summary>
        public static CustomMixCurve CreateConstant(CustomMixEffectType effect, double value, bool enabled = false)
        {
            value = CustomMixEffectRanges.Clamp(effect, value);

            return new CustomMixCurve
            {
                Effect = effect,
                Enabled = enabled,
                Points = new List<CustomMixCurvePoint>
                {
                    new CustomMixCurvePoint { Position = 0, Value = value, Shape = CustomMixCurveShape.Linear },
                    new CustomMixCurvePoint { Position = 1, Value = value, Shape = CustomMixCurveShape.Linear },
                },
            };
        }

        /// <summary>
        /// Creates the curve of an effect that ramps from one value to another.
        /// </summary>
        public static CustomMixCurve CreateRamp(CustomMixEffectType effect, double from, double to, CustomMixCurveShape shape = CustomMixCurveShape.EaseInOut, bool enabled = true)
        {
            return new CustomMixCurve
            {
                Effect = effect,
                Enabled = enabled,
                Points = new List<CustomMixCurvePoint>
                {
                    new CustomMixCurvePoint { Position = 0, Value = CustomMixEffectRanges.Clamp(effect, from), Shape = shape },
                    new CustomMixCurvePoint { Position = 1, Value = CustomMixEffectRanges.Clamp(effect, to), Shape = shape },
                },
            };
        }

        /// <summary>
        /// The value of the curve at the given position. Positions outside of the transition hold the value of the
        /// nearest control point.
        /// </summary>
        public double Evaluate(double position)
        {
            if (Points == null || Points.Count == 0)
                return CustomMixEffectRanges.GetNeutralValue(Effect);

            if (double.IsNaN(position))
                position = 0;

            // The points are expected to be ordered, but a curve loaded from a file may not be.
            CustomMixCurvePoint first = Points[0];

            if (position <= first.Position || Points.Count == 1)
                return CustomMixEffectRanges.Clamp(Effect, first.Value);

            for (int i = 0; i < Points.Count - 1; i++)
            {
                CustomMixCurvePoint start = Points[i];
                CustomMixCurvePoint end = Points[i + 1];

                if (position > end.Position)
                    continue;

                double span = end.Position - start.Position;

                if (span <= 0)
                    return CustomMixEffectRanges.Clamp(Effect, end.Value);

                double progress = applyShape(start.Shape, (position - start.Position) / span);

                return CustomMixEffectRanges.Clamp(Effect, start.Value + ((end.Value - start.Value) * progress));
            }

            return CustomMixEffectRanges.Clamp(Effect, Points[^1].Value);
        }

        /// <summary>
        /// Resets every control point to the neutral value of the effect.
        /// </summary>
        public void ResetToNeutral()
        {
            double neutral = CustomMixEffectRanges.GetNeutralValue(Effect);
            Enabled = false;
            Points = CreateConstant(Effect, neutral).Points;
        }

        /// <summary>
        /// Adds a control point at the given position.
        /// </summary>
        /// <returns>The index of the added point.</returns>
        public int AddPoint(double position, double value, CustomMixCurveShape? shape = null)
        {
            position = Math.Clamp(position, 0, 1);

            int index = 0;

            while (index < Points.Count && Points[index].Position < position)
                index++;

            Points.Insert(index, new CustomMixCurvePoint
            {
                Position = position,
                Value = value,
                Shape = shape ?? (Points.Count > 0 ? Points[Math.Clamp(index - 1, 0, Points.Count - 1)].Shape : CustomMixCurveShape.Linear),
            });

            Normalize();

            // Normalising may have merged the new point with an existing one, so the requested point is looked up again.
            for (int i = 0; i < Points.Count; i++)
            {
                if (Math.Abs(Points[i].Position - position) <= MIN_POINT_DISTANCE / 2)
                    return i;
            }

            return Math.Clamp(index, 0, Points.Count - 1);
        }

        /// <summary>
        /// Removes the control point at the given index. The first and the last point of the curve are kept.
        /// </summary>
        /// <returns><c>true</c> if a point was removed.</returns>
        public bool RemovePointAt(int index)
        {
            if (Points.Count <= 2 || index <= 0 || index >= Points.Count - 1)
                return false;

            Points.RemoveAt(index);
            return true;
        }

        /// <summary>
        /// Moves and values the control point at the given index. The position is kept between the neighbouring
        /// points so the order of the points never changes while a point is dragged.
        /// </summary>
        public void UpdatePoint(int index, double position, double value)
        {
            if (index < 0 || index >= Points.Count)
                return;

            CustomMixCurvePoint point = Points[index];

            if (index > 0)
                position = Math.Max(position, Points[index - 1].Position + MIN_POINT_DISTANCE);

            if (index < Points.Count - 1)
                position = Math.Min(position, Points[index + 1].Position - MIN_POINT_DISTANCE);

            point.Position = Math.Clamp(position, 0, 1);
            point.Value = value;
            Points[index] = point;
        }

        /// <summary>
        /// Sets how the value of the given point changes towards the next point.
        /// </summary>
        public void SetShape(int index, CustomMixCurveShape shape)
        {
            if (index < 0 || index >= Points.Count)
                return;

            CustomMixCurvePoint point = Points[index];
            point.Shape = shape;
            Points[index] = point;
        }

        /// <summary>
        /// Orders the points by their position, clamps every value to the range of the effect, removes points that
        /// share a position and makes sure the curve starts and ends with a point.
        /// </summary>
        public void Normalize()
        {
            if (Points == null)
                Points = new List<CustomMixCurvePoint>();

            double neutral = CustomMixEffectRanges.GetNeutralValue(Effect);

            for (int i = 0; i < Points.Count; i++)
            {
                CustomMixCurvePoint point = Points[i];

                if (double.IsNaN(point.Position))
                    point.Position = 0;

                if (double.IsNaN(point.Value))
                    point.Value = neutral;

                point.Position = Math.Clamp(point.Position, 0, 1);
                point.Value = CustomMixEffectRanges.Clamp(Effect, point.Value);
                Points[i] = point;
            }

            Points.Sort((a, b) => a.Position.CompareTo(b.Position));

            for (int i = Points.Count - 1; i > 0; i--)
            {
                if (Points[i].Position - Points[i - 1].Position < MIN_POINT_DISTANCE)
                    Points.RemoveAt(i);
            }

            if (Points.Count == 0)
            {
                Points.Add(new CustomMixCurvePoint { Position = 0, Value = neutral, Shape = CustomMixCurveShape.Linear });
                Points.Add(new CustomMixCurvePoint { Position = 1, Value = neutral, Shape = CustomMixCurveShape.Linear });
                return;
            }

            if (Points[0].Position > 0)
            {
                CustomMixCurvePoint start = Points[0];
                start.Position = 0;
                Points.Insert(0, start);
            }

            if (Points[^1].Position < 1)
            {
                CustomMixCurvePoint end = Points[^1];
                end.Position = 1;
                Points.Add(end);
            }
        }

        /// <summary>
        /// Creates a copy of this curve that can be edited independently.
        /// </summary>
        public CustomMixCurve Clone()
        {
            List<CustomMixCurvePoint> points = new List<CustomMixCurvePoint>(Points?.Count ?? 0);

            if (Points != null)
            {
                foreach (CustomMixCurvePoint point in Points)
                    points.Add(point);
            }

            return new CustomMixCurve
            {
                Effect = Effect,
                Enabled = Enabled,
                Points = points,
            };
        }

        private static double applyShape(CustomMixCurveShape shape, double progress)
        {
            progress = Math.Clamp(progress, 0, 1);

            switch (shape)
            {
                case CustomMixCurveShape.EaseIn:
                    return progress * progress;

                case CustomMixCurveShape.EaseOut:
                    return 1 - ((1 - progress) * (1 - progress));

                case CustomMixCurveShape.EaseInOut:
                    return progress * progress * (3 - (2 * progress));

                case CustomMixCurveShape.Step:
                    return progress >= 1 ? 1 : 0;

                default:
                    return progress;
            }
        }
    }
}
