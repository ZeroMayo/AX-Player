// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using PrismPlayer.App.Audio.CustomMix;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Lines;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Input.Events;
using osuTK;
using osuTK.Graphics;
using osuTK.Input;

namespace PrismPlayer.App.Graphics.UserInterfaceV2
{
    /// <summary>
    /// An editor for a single effect curve of a custom mix transition.
    /// </summary>
    /// <remarks>
    /// The horizontal axis is the position inside the transition and the vertical axis is the value of the effect.
    /// The curve is edited through its control points: a click adds a point, dragging moves a point and a right click
    /// removes it.
    /// </remarks>
    public partial class CustomMixCurveDisplay : Container
    {
        private const float padding = 10;
        private const float handle_size = 12;
        private const int segments = 96;
        private const float grid_thickness = 1;
        private const float curve_radius = 2;

        private readonly Box background;
        private readonly Container gridContainer;
        private readonly Container curveContainer;
        private readonly Container handleContainer;

        private OverlayColourProvider colourProvider = null!;

        private CustomMixCurve? curve;
        private int? draggedPoint;
        private Vector2 lastSize;

        /// <summary>
        /// The curve that is edited.
        /// </summary>
        public CustomMixCurve? Curve
        {
            get => curve;
            set
            {
                curve = value;

                // The dragged index belongs to the previous curve, so it must not be applied to the new one.
                draggedPoint = null;

                if (IsLoaded)
                    rebuild();
            }
        }

        /// <summary>
        /// Invoked whenever the user changed the curve.
        /// </summary>
        public Action? ValueChanged;

        public CustomMixCurveDisplay()
        {
            RelativeSizeAxes = Axes.X;
            Height = 160;
            Masking = true;
            CornerRadius = 6;

            Children = new Drawable[]
            {
                background = new Box
                {
                    RelativeSizeAxes = Axes.Both,
                },
                gridContainer = new Container
                {
                    RelativeSizeAxes = Axes.Both,
                },
                curveContainer = new Container
                {
                    RelativeSizeAxes = Axes.Both,
                },
                handleContainer = new Container
                {
                    RelativeSizeAxes = Axes.Both,
                },
            };
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider overlayColourProvider)
        {
            colourProvider = overlayColourProvider;
            background.Colour = overlayColourProvider.Background4;
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();
            rebuild();
        }

        protected override void Update()
        {
            base.Update();

            // The curve is laid out in pixels, so it has to follow the size of the editor panel.
            if (DrawSize == lastSize)
                return;

            lastSize = DrawSize;
            rebuild();
        }

        protected override bool OnMouseDown(MouseDownEvent e)
        {
            if (curve == null)
                return false;

            // The mouse position of an event is in the space of the target's parent, which is not this display, so
            // it has to be converted before it can be compared with the pixels of the curve.
            Vector2 position = toLocal(e.ScreenSpaceMousePosition);
            int? hit = hitTest(position);

            if (e.Button == MouseButton.Right)
            {
                if (hit == null || !curve.RemovePointAt(hit.Value))
                    return false;

                draggedPoint = null;
                rebuild();
                ValueChanged?.Invoke();
                return true;
            }

            if (hit != null)
            {
                draggedPoint = hit.Value;

                // The handle is drawn larger while it is dragged.
                rebuild();
            }
            else
            {
                // Adding a point in the middle of the curve gives it the value that the curve currently has there,
                // so grabbing a curve never changes how it sounds until the new point is dragged.
                double pointPosition = positionAt(position.X);
                double pointValue = curve.Evaluate(pointPosition);

                draggedPoint = curve.AddPoint(pointPosition, pointValue);
                rebuild();
                ValueChanged?.Invoke();
            }

            return true;
        }

        protected override void OnDrag(DragEvent e)
        {
            if (draggedPoint == null || curve == null)
                return;

            Vector2 position = toLocal(e.ScreenSpaceMousePosition);

            curve.UpdatePoint(draggedPoint.Value, positionAt(position.X), valueAt(position.Y));
            rebuild();
            ValueChanged?.Invoke();
        }

        protected override void OnDragEnd(DragEndEvent e)
        {
            endDrag();
            base.OnDragEnd(e);
        }

        protected override void OnMouseUp(MouseUpEvent e)
        {
            endDrag();
            base.OnMouseUp(e);
        }

        /// <summary>
        /// Ends the drag of a control point and redraws its handle at its normal size.
        /// </summary>
        private void endDrag()
        {
            if (draggedPoint == null)
                return;

            draggedPoint = null;
            rebuild();
        }

        /// <summary>
        /// Converts a screen space position into the space this display is drawn in.
        /// </summary>
        private Vector2 toLocal(Vector2 screenSpacePosition) => ToLocalSpace(screenSpacePosition);

        private int? hitTest(Vector2 position)
        {
            if (curve == null)
                return null;

            float tolerance = handle_size;
            float closestDistance = float.MaxValue;
            int? closest = null;

            for (int i = 0; i < curve.Points.Count; i++)
            {
                Vector2 point = toLocal(curve.Points[i].Position, curve.Points[i].Value);
                float distance = (point - position).Length;

                // The closest handle wins, so a point that overlaps another one can still be grabbed.
                if (distance > tolerance || distance >= closestDistance)
                    continue;

                closestDistance = distance;
                closest = i;
            }

            return closest;
        }

        /// <summary>
        /// Maps a horizontal position of the display onto the transition, from <c>0</c> to <c>1</c>.
        /// </summary>
        /// <param name="x">The horizontal position inside the display, in pixels.</param>
        /// <param name="width">The width of the display, in pixels.</param>
        public static double PositionAt(float x, float width)
            => Math.Clamp((x - padding) / Math.Max(1, width - (padding * 2)), 0, 1);

        /// <summary>
        /// Maps a vertical position of the display onto the axis of the curve, from <c>0</c> (bottom) to
        /// <c>1</c> (top).
        /// </summary>
        /// <param name="y">The vertical position inside the display, in pixels.</param>
        /// <param name="height">The height of the display, in pixels.</param>
        public static double UnitAt(float y, float height)
            => 1 - Math.Clamp((y - padding) / Math.Max(1, height - (padding * 2)), 0, 1);

        private double positionAt(float x) => PositionAt(x, DrawSize.X);

        private double valueAt(float y)
        {
            if (curve == null)
                return 0;

            return CustomMixEffectRanges.FromUnit(curve.Effect, UnitAt(y, DrawSize.Y));
        }

        private Vector2 toLocal(double position, double value)
        {
            float x = padding + ((float)position * Math.Max(1, DrawSize.X - (padding * 2)));
            float y = padding + ((float)(1 - CustomMixEffectRanges.ToUnit(curve?.Effect ?? CustomMixEffectType.Volume, value)) * Math.Max(1, DrawSize.Y - (padding * 2)));

            return new Vector2(x, y);
        }

        private void rebuild()
        {
            if (!IsLoaded || colourProvider == null)
                return;

            rebuildGrid();

            handleContainer.Clear();

            if (curve == null)
            {
                curveContainer.Clear();
                return;
            }

            var points = new Vector2[segments + 1];

            for (int i = 0; i <= segments; i++)
            {
                double position = (double)i / segments;
                points[i] = toLocal(position, curve.Evaluate(position));
            }

            curveContainer.Clear();
            curveContainer.Add(new SmoothPath
            {
                PathRadius = curve_radius,
                Colour = colourProvider.Highlight1,
                Vertices = points,
            });

            for (int i = 0; i < curve.Points.Count; i++)
            {
                CustomMixCurvePoint point = curve.Points[i];

                handleContainer.Add(new Circle
                {
                    Origin = Anchor.Centre,
                    Anchor = Anchor.TopLeft,
                    Position = toLocal(point.Position, point.Value),
                    Size = new Vector2(i == draggedPoint ? handle_size + 3 : handle_size),
                    Colour = i == draggedPoint ? colourProvider.Highlight1 : colourProvider.Content2,
                });
            }
        }

        private void rebuildGrid()
        {
            gridContainer.Clear();

            for (int i = 0; i <= 4; i++)
            {
                float fraction = i / 4f;

                gridContainer.Add(new Box
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    RelativeSizeAxes = Axes.X,
                    Height = grid_thickness,
                    Position = new Vector2(0, padding + (fraction * Math.Max(1, DrawSize.Y - (padding * 2)))),
                    Colour = colourProvider.Background5,
                });

                gridContainer.Add(new Box
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    RelativeSizeAxes = Axes.Y,
                    Width = grid_thickness,
                    Position = new Vector2(padding + (fraction * Math.Max(1, DrawSize.X - (padding * 2))), 0),
                    Colour = colourProvider.Background5,
                });
            }
        }

    }
}
