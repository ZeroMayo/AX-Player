// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using System;
using AXPlayer.App.Audio;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Lines;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Input.Events;
using osuTK;
using osuTK.Graphics;
using AXPlayer.App.Graphics.Sprites;
using Path = osu.Framework.Graphics.Lines.Path;

namespace AXPlayer.App.Graphics.UserInterfaceV2
{
    /// <summary>
    /// Draws the frequency response of a Smart Mix profile. The combined response is drawn on top of the
    /// individual volume, equalizer and filter contributions so it is obvious which axis is doing what.
    /// The three handles on the graph are draggable, which edits the axes directly without going through
    /// the sliders below.
    /// </summary>
    public partial class SmartMixGraph : CompositeDrawable
    {
        private const int point_count = 96;

        private static readonly Color4 volume_colour = Color4Extensions.FromHex("66ccff");
        private static readonly Color4 equalizer_colour = Color4Extensions.FromHex("ffcc22");
        private static readonly Color4 filter_colour = Color4Extensions.FromHex("05ffa2");
        private static readonly Color4 combined_colour = Color4Extensions.FromHex("eeeeff");

        private readonly Container plot;
        private readonly Path volumePath;
        private readonly Path equalizerPath;
        private readonly Path filterPath;
        private readonly Path combinedGlow;
        private readonly Path combinedPath;
        private readonly Container volumeHandle;
        private readonly Container equalizerHandle;
        private readonly Container filterHandle;

        private SmartMixSettingsState state = SmartMixSettingsState.Neutral;
        private SmartMixProfile profile = SmartMixProfile.Neutral;
        private Vector2 plotSize;

        private BindableNumber<float> volumeAxis;
        private BindableNumber<float> equalizerAxis;
        private BindableNumber<float> filterAxis;

        private SmartMixCurveComponent? draggingAxis;

        /// <summary>
        /// The profile the currently drawn response belongs to.
        /// </summary>
        public SmartMixProfile Profile => profile;

        public override bool HandlePositionalInput => true;

        public SmartMixGraph()
        {
            RelativeSizeAxes = Axes.X;
            Height = 176;
            Masking = true;
            CornerRadius = new CornersInfo(12);

            InternalChildren = new Drawable[]
            {
                new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    Colour = Color4.Black.Opacity(0.25f),
                },
                new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Padding = new MarginPadding { Top = 14, Bottom = 22, Horizontal = 10 },
                    Child = plot = new Container
                    {
                        RelativeSizeAxes = Axes.Both,
                        Children = new Drawable[]
                        {
                            createGrid(),
                            volumePath = createPath(volume_colour, 0.5f),
                            equalizerPath = createPath(equalizer_colour, 0.5f),
                            filterPath = createPath(filter_colour, 0.5f),
                            combinedGlow = createPath(combined_colour, 0.16f),
                            combinedPath = createPath(combined_colour, 0.95f),
                            new Container
                            {
                                RelativeSizeAxes = Axes.Both,
                                Children = new Drawable[]
                                {
                                    volumeHandle = createHandle(volume_colour),
                                    equalizerHandle = createHandle(equalizer_colour),
                                    filterHandle = createHandle(filter_colour),
                                },
                            },
                        },
                    },
                },
                createAxisLabels(),
            };

            combinedGlow.PathRadius = 7;
        }

        /// <summary>
        /// Binds the sliders of the editor to the handles of the graph so dragging either keeps the other in sync.
        /// </summary>
        public void BindAxes(BindableNumber<float> volume, BindableNumber<float> equalizer, BindableNumber<float> filter)
        {
            volumeAxis = volume;
            equalizerAxis = equalizer;
            filterAxis = filter;

            updateHandlePositions();
        }

        /// <summary>
        /// Updates the graph to show the response of the given parameters.
        /// </summary>
        public void ShowState(SmartMixSettingsState newState)
        {
            state = newState;
            updateVertices();
        }

        /// <summary>
        /// Updates the graph to show the response of the given profile.
        /// </summary>
        public void ShowProfile(SmartMixProfile newProfile)
        {
            profile = newProfile.Normalised;
            ShowState(profile.ToState());
            updateHandlePositions();
        }

        /// <summary>
        /// Applies a pointer position inside the plot to the closest axis. This is also used by tests to
        /// exercise the drag mapping without going through the input system.
        /// </summary>
        public bool ApplyPointer(Vector2 plotLocalPosition)
        {
            if (plotSize.X <= 0 || plotSize.Y <= 0)
                return false;

            SmartMixCurveComponent axis = SmartMixGraphInteraction.AxisAt(plotLocalPosition, plotSize, profile.Volume, profile.Equalizer, profile.Filter);
            applyPointer(axis, plotLocalPosition);

            return true;
        }

        protected override void Update()
        {
            base.Update();

            if (plot.Size != plotSize)
                updateVertices();
        }

        protected override bool OnMouseDown(MouseDownEvent e)
        {
            if (!tryGetPlotPosition(e.ScreenSpaceMousePosition, out Vector2 position))
                return false;

            draggingAxis = SmartMixGraphInteraction.AxisAt(position, plotSize, profile.Volume, profile.Equalizer, profile.Filter);
            applyPointer(draggingAxis.Value, position);

            return true;
        }

        protected override bool OnDragStart(DragStartEvent e)
        {
            if (draggingAxis == null)
                return false;

            updateHandleScale();
            return true;
        }

        protected override void OnDrag(DragEvent e)
        {
            if (draggingAxis == null)
                return;

            if (!tryGetPlotPosition(e.ScreenSpaceMousePosition, out Vector2 position))
                return;

            applyPointer(draggingAxis.Value, position);
        }

        protected override void OnDragEnd(DragEndEvent e)
        {
            draggingAxis = null;
            updateHandleScale();
        }

        private bool tryGetPlotPosition(Vector2 screenSpacePosition, out Vector2 plotLocalPosition)
        {
            plotLocalPosition = plot.ToLocalSpace(screenSpacePosition);

            return plotLocalPosition.X >= 0 && plotLocalPosition.X <= plotSize.X
                                            && plotLocalPosition.Y >= 0 && plotLocalPosition.Y <= plotSize.Y;
        }

        private void applyPointer(SmartMixCurveComponent axis, Vector2 plotLocalPosition)
        {
            float value = SmartMixGraphInteraction.ValueAt(axis, plotLocalPosition, plotSize);

            BindableNumber<float> bindable = axis switch
            {
                SmartMixCurveComponent.Volume => volumeAxis,
                SmartMixCurveComponent.Equalizer => equalizerAxis,
                SmartMixCurveComponent.Filter => filterAxis,
                _ => null,
            };

            if (bindable != null)
                bindable.Value = value;
            else
            {
                profile = (axis switch
                {
                    SmartMixCurveComponent.Volume => profile with { Volume = value },
                    SmartMixCurveComponent.Equalizer => profile with { Equalizer = value },
                    SmartMixCurveComponent.Filter => profile with { Filter = value },
                    _ => profile,
                }).Normalised;

                updateHandlePositions();
            }
        }

        private void updateHandlePositions()
        {
            if (plotSize.X <= 0 || plotSize.Y <= 0)
                return;

            volumeHandle.Position = SmartMixGraphInteraction.HandlePosition(SmartMixCurveComponent.Volume, profile.Volume, plotSize);
            equalizerHandle.Position = SmartMixGraphInteraction.HandlePosition(SmartMixCurveComponent.Equalizer, profile.Equalizer, plotSize);
            filterHandle.Position = SmartMixGraphInteraction.HandlePosition(SmartMixCurveComponent.Filter, profile.Filter, plotSize);
        }

        private void updateHandleScale()
        {
            volumeHandle.Scale = draggingAxis == SmartMixCurveComponent.Volume ? new Vector2(1.35f) : Vector2.One;
            equalizerHandle.Scale = draggingAxis == SmartMixCurveComponent.Equalizer ? new Vector2(1.35f) : Vector2.One;
            filterHandle.Scale = draggingAxis == SmartMixCurveComponent.Filter ? new Vector2(1.35f) : Vector2.One;
        }

        private void updateVertices()
        {
            plotSize = plot.Size;

            float width = plot.DrawSize.X;
            float height = plot.DrawSize.Y;

            if (width <= 0 || height <= 0)
                return;

            drawCurve(volumePath, SmartMixCurveComponent.Volume, width, height);
            drawCurve(equalizerPath, SmartMixCurveComponent.Equalizer, width, height);
            drawCurve(filterPath, SmartMixCurveComponent.Filter, width, height);
            drawCurve(combinedPath, SmartMixCurveComponent.Combined, width, height);
            drawCurve(combinedGlow, SmartMixCurveComponent.Combined, width, height);

            updateHandlePositions();
        }

        private void drawCurve(Path path, SmartMixCurveComponent component, float width, float height)
        {
            path.ClearVertices();

            for (int i = 0; i < point_count; i++)
            {
                double frequency = SmartMixCurve.FrequencyAt(i, point_count);
                double gainDb = SmartMixCurve.MagnitudeDb(state, component, frequency);

                float x = (float)(Math.Log(frequency / SmartMixCurve.MIN_FREQUENCY) / Math.Log(SmartMixCurve.MAX_FREQUENCY / SmartMixCurve.MIN_FREQUENCY)) * width;
                float y = (float)((SmartMixCurve.MAX_GAIN_DB - Math.Clamp(gainDb, SmartMixCurve.MIN_GAIN_DB, SmartMixCurve.MAX_GAIN_DB))
                                  / (SmartMixCurve.MAX_GAIN_DB - SmartMixCurve.MIN_GAIN_DB)) * height;

                path.AddVertex(new Vector2(x, y));
            }
        }

        private static Path createPath(Color4 colour, float alpha)
        {
            return new Path
            {
                RelativeSizeAxes = Axes.None,
                Colour = colour.Opacity(alpha),
                PathRadius = 1.75f,
            };
        }

        private static Container createHandle(Color4 colour)
        {
            return new Container
            {
                Size = new Vector2(14),
                Origin = Anchor.Centre,
                Anchor = Anchor.TopLeft,
                CornerRadius = new CornersInfo(7),
                Masking = true,
                BorderThickness = 1.5f,
                BorderColour = Color4.White.Opacity(0.85f),
                Child = new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    Colour = colour,
                },
            };
        }

        private static Container createGrid()
        {
            var grid = new Container
            {
                RelativeSizeAxes = Axes.Both,
            };

            // Horizontal lines at every fourth decibel, with a brighter line at 0 dB.
            for (double db = 6; db >= SmartMixCurve.MIN_GAIN_DB; db -= 6)
            {
                double gainDb = db;

                grid.Add(new Box
                {
                    RelativeSizeAxes = Axes.X,
                    Height = Math.Abs(gainDb) < 0.01 ? 1.5f : 1,
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    RelativePositionAxes = Axes.Y,
                    Y = (float)((SmartMixCurve.MAX_GAIN_DB - gainDb) / (SmartMixCurve.MAX_GAIN_DB - SmartMixCurve.MIN_GAIN_DB)),
                    Colour = Color4.White.Opacity(Math.Abs(gainDb) < 0.01 ? 0.22f : 0.08f),
                });
            }

            // Vertical lines at each decade of the frequency axis.
            foreach (double frequency in new[] { 100, 1000, 10000 })
            {
                grid.Add(new Box
                {
                    RelativeSizeAxes = Axes.Y,
                    Width = 1,
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    RelativePositionAxes = Axes.X,
                    X = (float)(Math.Log(frequency / SmartMixCurve.MIN_FREQUENCY) / Math.Log(SmartMixCurve.MAX_FREQUENCY / SmartMixCurve.MIN_FREQUENCY)),
                    Colour = Color4.White.Opacity(0.08f),
                });
            }

            return grid;
        }

        private static Container createAxisLabels()
        {
            var labels = new Container
            {
                RelativeSizeAxes = Axes.Both,
            };

            (double frequency, string label)[] frequencies =
            {
                (20, "20"),
                (100, "100"),
                (1000, "1k"),
                (10000, "10k"),
                (20000, "20k"),
            };

            foreach ((double frequency, string label) in frequencies)
            {
                double x = Math.Log(frequency / SmartMixCurve.MIN_FREQUENCY) / Math.Log(SmartMixCurve.MAX_FREQUENCY / SmartMixCurve.MIN_FREQUENCY);

                labels.Add(new ProjectYomiSpriteText
                {
                    Text = label,
                    Font = AXPlayerApp.DefaultFont.With(size: 11),
                    Colour = Color4.White.Opacity(0.45f),
                    Anchor = Anchor.BottomLeft,
                    Origin = Anchor.BottomCentre,
                    RelativePositionAxes = Axes.X,
                    X = (float)Math.Clamp(x, 0.03, 0.97),
                });
            }

            return labels;
        }
    }
}
