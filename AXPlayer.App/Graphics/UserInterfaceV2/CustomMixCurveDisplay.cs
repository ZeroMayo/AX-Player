// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using AXPlayer.App.Audio.CustomMix;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Input.Events;
using osuTK;
using osuTK.Graphics;
using osuTK.Input;

namespace AXPlayer.App.Graphics.UserInterfaceV2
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

            int? hit = hitTest(e.MousePosition);

            if (e.Button == MouseButton.Right)
            {
                if (hit == null || !curve.RemovePointAt(hit.Value))
                    return false;

                rebuild();
                ValueChanged?.Invoke();
                return true;
            }

            if (hit != null)
                draggedPoint = hit.Value;
            else
            {
                // Adding a point in the middle of the curve gives it the value that the curve currently has there,
                // so grabbing a curve never changes how it sounds until the new point is dragged.
                double position = positionAt(e.MousePosition.X);
                double value = valueAt(e.MousePosition.Y);

                draggedPoint = curve.AddPoint(position, value);
                rebuild();
                ValueChanged?.Invoke();
            }

            return true;
        }

        protected override void OnDrag(DragEvent e)
        {
            if (draggedPoint == null || curve == null)
                return;

            curve.UpdatePoint(draggedPoint.Value, positionAt(e.MousePosition.X), valueAt(e.MousePosition.Y));
            rebuild();
            ValueChanged?.Invoke();
        }

        protected override void OnDragEnd(DragEndEvent e)
        {
            draggedPoint = null;
            base.OnDragEnd(e);
        }

        protected override void OnMouseUp(MouseUpEvent e)
        {
            draggedPoint = null;
            base.OnMouseUp(e);
        }

        private int? hitTest(Vector2 position)
        {
            if (curve == null)
                return null;

            float tolerance = handle_size;

            for (int i = 0; i < curve.Points.Count; i++)
            {
                Vector2 point = toLocal(curve.Points[i].Position, curve.Points[i].Value);

                if ((point - position).Length <= tolerance)
                    return i;
            }

            return null;
        }

        private double positionAt(float x) => Math.Clamp((x - padding) / Math.Max(1, DrawSize.X - (padding * 2)), 0, 1);

        private double valueAt(float y)
        {
            if (curve == null)
                return 0;

            double unit = 1 - Math.Clamp((y - padding) / Math.Max(1, DrawSize.Y - (padding * 2)), 0, 1);

            return CustomMixEffectRanges.FromUnit(curve.Effect, unit);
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

            curveContainer.Clear();
            handleContainer.Clear();

            if (curve == null)
                return;

            Vector2? previous = null;

            for (int i = 0; i <= segments; i++)
            {
                double position = (double)i / segments;
                Vector2 point = toLocal(position, curve.Evaluate(position));

                if (previous.HasValue)
                    addSegment(previous.Value, point);

                previous = point;
            }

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

        private void addSegment(Vector2 from, Vector2 to)
        {
            Vector2 delta = to - from;
            float length = delta.Length;

            if (length < 0.01f)
                return;

            curveContainer.Add(new Box
            {
                Anchor = Anchor.TopLeft,
                Origin = Anchor.Centre,
                Position = (from + to) / 2,
                Size = new Vector2(length, 2),
                Rotation = (float)(Math.Atan2(delta.Y, delta.X) * 180 / Math.PI),
                Colour = colourProvider.Highlight1,
            });
        }
    }
}
