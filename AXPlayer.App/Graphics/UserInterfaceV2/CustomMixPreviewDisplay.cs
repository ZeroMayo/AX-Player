// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using AXPlayer.App.Audio.CustomMix;
using AXPlayer.App.Graphics.Sprites;
using AXPlayer.App.Localisation;
using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Input.Events;
using osu.Framework.Localisation;
using osuTK;
using osuTK.Graphics;

namespace AXPlayer.App.Graphics.UserInterfaceV2
{
    /// <summary>
    /// Shows the waveform of both tracks of a custom mix transition together with the curves that shape them.
    /// </summary>
    /// <remarks>
    /// The upper lane is the outgoing video and the lower lane is the incoming one. The volume of a track is drawn
    /// inside its own lane, while the other effects are drawn over both lanes because they shape the whole mix.
    /// The play button in the middle starts and stops the preview of the transition.
    /// </remarks>
    public partial class CustomMixPreviewDisplay : Container
    {
        private const float lane_top = 0.04f;
        private const float lane_bottom = 0.56f;
        private const float lane_height = 0.40f;
        private const int curve_segments = 72;
        private const float curve_thickness = 2;

        private static readonly Color4 waveform_blue = new Color4(62, 110, 208, 255);
        private static readonly Color4 waveform_brown = new Color4(140, 88, 40, 255);
        private static readonly Color4 volume_outgoing_colour = new Color4(70, 186, 236, 255);
        private static readonly Color4 volume_incoming_colour = new Color4(240, 194, 52, 255);
        private static readonly Color4 low_pass_colour = new Color4(228, 228, 228, 255);
        private static readonly Color4 high_pass_colour = new Color4(236, 118, 196, 255);
        private static readonly Color4 reverb_colour = new Color4(150, 132, 240, 255);
        private static readonly Color4 bass_colour = new Color4(232, 150, 58, 255);

        /// <summary>
        /// Invoked when the play button is pressed.
        /// </summary>
        public Action? PlayAction;

        private readonly Box background;
        private readonly Container grid;
        private readonly Container waveLayer;
        private readonly Container curveLayer;
        private readonly Box playhead;
        private readonly PlayButton playButton;
        private readonly Container barsPill;
        private readonly ProjectYomiSpriteText barsText;

        private OverlayColourProvider colourProvider = null!;

        private CustomMixTransition? transition;
        private double[]? outgoingPeaks;
        private double[]? incomingPeaks;
        private CustomMixBarLength bars = CustomMixTransition.DEFAULT_BARS;
        private Vector2 lastSize;
        private bool isPlaying;
        private double progress;

        public CustomMixPreviewDisplay()
        {
            RelativeSizeAxes = Axes.X;
            Height = 218;
            Masking = true;
            CornerRadius = 12;

            Children = new Drawable[]
            {
                background = new Box
                {
                    RelativeSizeAxes = Axes.Both,
                },
                grid = new Container
                {
                    RelativeSizeAxes = Axes.Both,
                },
                waveLayer = new Container
                {
                    RelativeSizeAxes = Axes.Both,
                },
                curveLayer = new Container
                {
                    RelativeSizeAxes = Axes.Both,
                },
                playhead = new Box
                {
                    RelativeSizeAxes = Axes.Y,
                    Width = 2,
                    Alpha = 0,
                },
                playButton = new PlayButton
                {
                    Action = () => PlayAction?.Invoke(),
                },
                barsPill = new Container
                {
                    Anchor = Anchor.BottomCentre,
                    Origin = Anchor.BottomCentre,
                    AutoSizeAxes = Axes.Both,
                    Masking = true,
                    CornerRadius = 11,
                    Y = -10,
                    Padding = new MarginPadding { Horizontal = 14, Vertical = 4 },
                    Children = new Drawable[]
                    {
                        new Box
                        {
                            Name = "background",
                            RelativeSizeAxes = Axes.Both,
                            Colour = Color4.Black.Opacity(0.55f),
                        },
                        barsText = new ProjectYomiSpriteText
                        {
                            Font = AXPlayerApp.DefaultFont.With(size: 13, weight: "Bold"),
                        },
                    },
                },
            };

            SetBars(bars);
        }

        /// <summary>
        /// The transition that is drawn.
        /// </summary>
        public CustomMixTransition? Transition
        {
            get => transition;
            set
            {
                transition = value;
                rebuildCurves();
            }
        }

        /// <summary>
        /// Whether the preview is running, which is shown by the play button and the playhead.
        /// </summary>
        public bool IsPlaying
        {
            get => isPlaying;
            set
            {
                if (isPlaying == value)
                    return;

                isPlaying = value;

                playButton.SetIcon(value ? MaterialSymbols.Filled.Pause : MaterialSymbols.Filled.Play);
                playButton.TooltipText = value ? AXPlayerStrings.CustomMixPreviewStop : AXPlayerStrings.CustomMixPreview;

                if (!value)
                    setPlayheadAlpha(0);
            }
        }

        /// <summary>
        /// How far the preview has played, from <c>0</c> to <c>1</c>.
        /// </summary>
        public double Progress
        {
            get => progress;
            set
            {
                progress = Math.Clamp(value, 0, 1);

                if (isPlaying)
                    setPlayheadAlpha(1);
            }
        }

        /// <summary>
        /// Sets the length the drawn window shows. It is the same length the preview plays.
        /// </summary>
        public void SetBars(CustomMixBarLength value)
        {
            bars = CustomMixBars.IsDefined(value) ? value : CustomMixTransition.DEFAULT_BARS;
            barsText.Text = AXPlayerStrings.CustomMixBars((int)bars);

            rebuildGrid();
        }

        /// <summary>
        /// Sets the waveform of both tracks. A missing waveform is drawn as an empty lane.
        /// </summary>
        public void SetPeaks(double[]? outgoing, double[]? incoming)
        {
            outgoingPeaks = outgoing;
            incomingPeaks = incoming;

            rebuildWaveform();
        }

        /// <summary>
        /// Rebuilds the curves after the transition was edited.
        /// </summary>
        public void Refresh() => rebuildCurves();

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider overlayColourProvider)
        {
            colourProvider = overlayColourProvider;

            background.Colour = overlayColourProvider.Background5.Opacity(0.85f);
            playhead.Colour = Color4.White.Opacity(0.45f);

            rebuildGrid();
            rebuildWaveform();
            rebuildCurves();
        }

        protected override void Update()
        {
            base.Update();

            if (DrawSize == lastSize)
            {
                updatePlayheadPosition();
                return;
            }

            lastSize = DrawSize;

            rebuildGrid();
            rebuildWaveform();
            rebuildCurves();
            updatePlayheadPosition();
        }

        private void setPlayheadAlpha(float alpha) => playhead.Alpha = alpha;

        private void updatePlayheadPosition()
        {
            playhead.X = (float)(progress * DrawSize.X);
        }

        private void rebuildGrid()
        {
            grid.Clear();

            if (colourProvider == null || DrawSize.X < 10 || DrawSize.Y < 10)
                return;

            // A vertical line every bar of the transition, so the waveform reads like a measure grid.
            int divisions = Math.Max(2, (int)bars * 2);

            for (int i = 0; i <= divisions; i++)
            {
                grid.Add(new Box
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    RelativeSizeAxes = Axes.Y,
                    Width = 1,
                    X = DrawSize.X * i / divisions,
                    Colour = colourProvider.Background4.Opacity(i == 0 || i == divisions ? 0.0f : 0.7f),
                });
            }

            // The centre line of both lanes separates the two tracks.
            grid.Add(new Box
            {
                Anchor = Anchor.TopLeft,
                Origin = Anchor.TopLeft,
                RelativeSizeAxes = Axes.X,
                Height = 1,
                Y = (lane_top + (lane_height / 2)) * DrawSize.Y,
                Colour = colourProvider.Background4.Opacity(0.45f),
            });

            grid.Add(new Box
            {
                Anchor = Anchor.TopLeft,
                Origin = Anchor.TopLeft,
                RelativeSizeAxes = Axes.X,
                Height = 1,
                Y = (lane_bottom + (lane_height / 2)) * DrawSize.Y,
                Colour = colourProvider.Background4.Opacity(0.45f),
            });
        }

        private void rebuildWaveform()
        {
            waveLayer.Clear();

            if (!IsLoaded || DrawSize.X < 10 || DrawSize.Y < 10)
                return;

            int barsOnScreen = Math.Clamp((int)(DrawSize.X / 2.6f), 16, AudioWaveform.MAX_BUCKETS);

            addLane(outgoingPeaks, lane_top, barsOnScreen);
            addLane(incomingPeaks, lane_bottom, barsOnScreen);
        }

        private void addLane(IReadOnlyList<double>? peaks, float top, int barsOnScreen)
        {
            double[] data = peaks is { Count: > 0 } ? AudioWaveform.Resample(peaks, barsOnScreen) : new double[barsOnScreen];

            float laneTop = top * DrawSize.Y;
            float height = lane_height * DrawSize.Y;
            float centre = laneTop + (height / 2);
            float step = DrawSize.X / barsOnScreen;
            float width = Math.Max(1, step * 0.72f);

            for (int i = 0; i < barsOnScreen; i++)
            {
                float peak = Math.Max(1.5f, (float)data[i] * height);

                waveLayer.Add(new Box
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    X = i * step,
                    Y = centre - (peak / 2),
                    Size = new Vector2(width, peak),
                    Colour = waveform_blue.Opacity(0.75f),
                });

                float inner = Math.Max(1.5f, peak * 0.66f);

                waveLayer.Add(new Box
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    X = (i * step) + (width * 0.14f),
                    Y = centre - (inner / 2),
                    Size = new Vector2(width * 0.72f, inner),
                    Colour = waveform_brown,
                });
            }
        }

        private void rebuildCurves()
        {
            curveLayer.Clear();

            if (!IsLoaded || transition == null || DrawSize.X < 10 || DrawSize.Y < 10)
                return;

            // The volume of a track is drawn where the track is, so the two lanes read as one fade into the other.
            addCurve(transition.Outgoing?.GetCurve(CustomMixEffectType.Volume), volume_outgoing_colour, lane_top * DrawSize.Y, lane_height * DrawSize.Y);
            addCurve(transition.Incoming?.GetCurve(CustomMixEffectType.Volume), volume_incoming_colour, lane_bottom * DrawSize.Y, lane_height * DrawSize.Y);

            addEffectCurves(transition.Outgoing, 0.55f);
            addEffectCurves(transition.Incoming, 1f);
        }

        private void addEffectCurves(CustomMixChannelEffects? channel, float alpha)
        {
            if (channel?.Curves == null)
                return;

            foreach (CustomMixCurve curve in channel.Curves)
            {
                if (curve == null || curve.Effect == CustomMixEffectType.Volume || !curve.Enabled)
                    continue;

                Color4 colour = curve.Effect switch
                {
                    CustomMixEffectType.LowPass => low_pass_colour,
                    CustomMixEffectType.HighPass => high_pass_colour,
                    CustomMixEffectType.Reverb => reverb_colour,
                    _ => bass_colour,
                };

                addCurve(curve, colour.Opacity(alpha), 0, DrawSize.Y);
            }
        }

        private void addCurve(CustomMixCurve? curve, Color4 colour, float top, float height)
        {
            if (curve == null || !curve.Enabled)
                return;

            Vector2? previous = null;

            for (int i = 0; i <= curve_segments; i++)
            {
                double position = (double)i / curve_segments;
                double value = curve.Evaluate(position);

                var point = new Vector2(
                    (float)(position * DrawSize.X),
                    top + ((float)(1 - CustomMixEffectRanges.ToUnit(curve.Effect, value)) * height));

                if (previous.HasValue)
                    addSegment(previous.Value, point, colour);

                previous = point;
            }
        }

        private void addSegment(Vector2 from, Vector2 to, Color4 colour)
        {
            Vector2 delta = to - from;
            float length = delta.Length;

            if (length < 0.01f)
                return;

            curveLayer.Add(new Box
            {
                Anchor = Anchor.TopLeft,
                Origin = Anchor.Centre,
                Position = (from + to) / 2,
                Size = new Vector2(length, curve_thickness),
                Rotation = (float)(Math.Atan2(delta.Y, delta.X) * 180 / Math.PI),
                Colour = colour,
            });
        }

        /// <summary>
        /// The round play button in the middle of the display.
        /// </summary>
        private partial class PlayButton : Container, IHasTooltip
        {
            public Action? Action;

            public LocalisableString TooltipText { get; set; } = AXPlayerStrings.CustomMixPreview;

            private readonly Box background;
            private readonly SpriteIcon icon;

            private bool hovered;

            public PlayButton()
            {
                Size = new Vector2(58);
                Anchor = Anchor.Centre;
                Origin = Anchor.Centre;
                Masking = true;
                CornerRadius = 29;

                Children = new Drawable[]
                {
                    background = new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                        Colour = Color4.Black.Opacity(0.45f),
                    },
                    icon = new SpriteIcon
                    {
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        Size = new Vector2(24),
                        Icon = MaterialSymbols.Filled.Play,
                    },
                };
            }

            public void SetIcon(IconUsage usage) => icon.Icon = usage;

            protected override void LoadComplete()
            {
                base.LoadComplete();

                icon.Colour = Color4.White;
                updateColour();
            }

            protected override bool OnClick(ClickEvent e)
            {
                Action?.Invoke();
                return true;
            }

            protected override bool OnHover(HoverEvent e)
            {
                hovered = true;
                updateColour();
                return true;
            }

            protected override void OnHoverLost(HoverLostEvent e)
            {
                hovered = false;
                updateColour();
            }

            private void updateColour() => background.FadeColour(Color4.Black.Opacity(hovered ? 0.7f : 0.45f), 150, Easing.OutQuint);
        }
    }
}
