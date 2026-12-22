// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using PrismPlayer.App.Config;
using PrismPlayer.App.Graphics.Containers;
using PrismPlayer.App.Online;
using PrismPlayer.App.Utils;
using Google.Apis.YouTube.v3.Data;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Lines;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Input.Events;
using osu.Framework.Localisation;
using osuTK.Graphics;
using PaletteNet;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Vector2 = osuTK.Vector2;

namespace PrismPlayer.App.Graphics.UserInterface
{
    public partial class WavySeekBar<T> : ProjectYomiSliderBar<T>
        where T : struct, INumber<T>, IMinMaxValue<T>
    {
        protected readonly SliderNub Nub;
        protected readonly SmoothPath LeftBox;
        protected readonly SmoothPath LeftBoxGlow, LeftBoxHighlight;
        protected readonly Box RightBox, RightBoxGradient, RightBoxHighlight;
        protected readonly Container LeftBoxContainer;
        protected readonly AXPlayerBackdropBlurContainer RightBoxContainer;
        private readonly Container nubContainer;
        private readonly Container mainContent;

        private readonly Container markerContainer = null!;
        private readonly Container chapterContainer = null!;

        /// <summary>
        /// Cuts <see cref="markerContainer"/> off at the playback position, using the <c>TrackMarkers</c> shader, so that
        /// the played half of the track never has markers bleeding through it.
        /// </summary>
        private TrackMarkerMask theMask = null!;

        /// <summary>
        /// Thickness of the unplayed portion of the track.
        /// </summary>
        private const float track_height = 7f;

        /// <summary>
        /// Thickness (radius) of the wave drawn over the played portion of the track.
        /// </summary>
        private const float wave_radius = 3.5f;

        /// <summary>
        /// Radius of the soft glow which is rendered underneath the wave.
        /// </summary>
        private const float wave_glow_radius = 10f;

        /// <summary>
        /// Radius of the bright core which runs along the centre of the wave.
        /// </summary>
        private const float wave_highlight_radius = 1f;

        /// <summary>
        /// Thickness of the SponsorBlock segment markers drawn over the track.
        /// </summary>
        private const float marker_height = 4f;

        private const float marker_min_width = 3f;

        /// <summary>
        /// Diameter of a chapter dot, and the size of the area that reacts to the mouse. The dot itself is small so that
        /// it does not cover the track, while the area that is grabbable is large enough to be clicked comfortably.
        /// </summary>
        private const float chapter_dot_size = 5f;

        private const float chapter_dot_hit_size = 12f;

        /// <summary>
        /// The length of the track in seconds, used to place the SponsorBlock markers. The slider itself only knows
        /// the normalised position, so the length is supplied by whoever knows the video duration.
        /// </summary>
        private double markerLength;

        /// <summary>
        /// The length of the video in seconds, used to place the SponsorBlock markers. When not set, the range of
        /// <see cref="SliderBar{T}"/> is used (which is only meaningful where the slider works with seconds).
        /// </summary>
        public Bindable<double> MarkerLength { get; } = new BindableDouble();

        private const float wave_glow_alpha = 0.2f;
        private const float nub_overlap = 0f;
        private const float wave_frequency = 0.085f;
        private const float wave_point_spacing = 2.5f;

        private bool isWavy;
        private bool isDragging;
        private bool isBarHovered;
        private float lastWaveWidth = float.NaN;
        private float lastRangePadding = float.NaN;
        private int paletteRequestVersion;

        private Color4 accentColour;

        public Color4 AccentColour
        {
            get => accentColour;
            set
            {
                accentColour = value;
                updateColours();
            }
        }

        private IReadOnlyList<ISponsorBlockSegment>? sponsorBlockSegments;

        /// <summary>
        /// Segments to mark on the track, as reported by SponsorBlock. Positions are mapped with <see cref="MarkerLength"/>.
        /// </summary>
        public IReadOnlyList<ISponsorBlockSegment>? SponsorBlockSegments
        {
            get => sponsorBlockSegments;
            set
            {
                if (ReferenceEquals(sponsorBlockSegments, value))
                    return;

                sponsorBlockSegments = value;
                rebuildMarkers();
            }
        }

        /// <summary>
        /// Colour of the SponsorBlock segment markers. Category colours of the SponsorBlock extension are used when unset.
        /// </summary>
        public Color4? MarkerColour { get; set; }

        private IReadOnlyList<VideoChapter>? chapters;

        /// <summary>
        /// Chapters to mark on the track as dots. Positions are mapped with <see cref="MarkerLength"/>.
        /// </summary>
        public IReadOnlyList<VideoChapter>? Chapters
        {
            get => chapters;
            set
            {
                if (ReferenceEquals(chapters, value))
                    return;

                chapters = value;
                rebuildChapterMarkers();
            }
        }

        /// <summary>
        /// Invoked when a chapter dot is clicked, with the chapter the viewer wants to jump to.
        /// </summary>
        public Action<VideoChapter>? ChapterSelected;

        /// <summary>
        /// Colour of the chapter dots. White is used when unset, since the dots are drawn over both halves of the track.
        /// </summary>
        public Color4? ChapterColour { get; set; }

        private Color4 backgroundColour;

        public Color4 BackgroundColour
        {
            get => backgroundColour;
            set
            {
                backgroundColour = value;
                updateColours();
            }
        }

        public Bindable<double> PlaybackSpeed { get; } = new Bindable<double>(1);

        public Bindable<bool> IsPlaying { get; } = new Bindable<bool>();

        /// <summary>
        /// The action to use to reset the value of <see cref="SliderBar{T}.Current"/> to the default.
        /// Triggered on double click.
        /// </summary>
        public Action ResetToDefault { get; internal set; }

        public WavySeekBar()
        {
            Height = SliderNub.HEIGHT;
            //RangePadding = SliderNub.DEFAULT_EXPANDED_SIZE / 2;
            ResetToDefault = () =>
            {
                if (!Current.Disabled)
                    Current.SetDefault();
            };
            Children = new Drawable[]
            {
                new Container
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Anchor = Anchor.CentreLeft,
                    Origin = Anchor.CentreLeft,
                    Padding = new MarginPadding { Horizontal = 2 },
                    Child = mainContent = new Container
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Anchor = Anchor.CentreLeft,
                        Origin = Anchor.CentreLeft,
                        Children = new Drawable[]
                        {
                            RightBoxContainer = new AXPlayerBackdropBlurContainer
                            {
                                Height = track_height,
                                Anchor = Anchor.CentreRight,
                                Origin = Anchor.CentreRight,
                                Masking = true,
                                CornerRadius = new CornersInfo(track_height / 2),
                                BlurAmount = new Vector2(5),
                                Children = new Drawable[] {
                                    RightBox = new Box
                                    {
                                        Height = track_height,
                                        Colour = backgroundColour,
                                        RelativeSizeAxes = Axes.X,
                                        Alpha = 0.6f,
                                    },
                                    // A very soft sheen gives the remaining track a slight glass-like curvature.
                                    RightBoxHighlight = new Box
                                    {
                                        Height = track_height,
                                        RelativeSizeAxes = Axes.X,
                                        Colour = ColourInfo.GradientVertical(Color4.White.Opacity(0.07f), Color4.White.Opacity(0)),
                                    },
                                    // The accent bleeds out of the nub into the remaining track, like a light trail.
                                    RightBoxGradient = new Box
                                    {
                                        Width = 56,
                                        Height = track_height,
                                        Blending = BlendingParameters.Additive,
                                        Colour = ColourInfo.GradientHorizontal(accentColour.Opacity(0.55f), accentColour.Opacity(0)),
                                        Alpha = 0.3f,
                                    },
                                },
                            },
                            // The markers only belong on the part of the track that is still to come. Drawing them under the
                            // played half is not enough, because the wave is translucent, so the shader of theMask cuts them
                            // off at the playback position instead.
                            theMask = new TrackMarkerMask
                            {
                                RelativeSizeAxes = Axes.X,
                                Height = track_height,
                                Anchor = Anchor.CentreLeft,
                                Origin = Anchor.CentreLeft,
                                Child = markerContainer = new Container
                                {
                                    RelativeSizeAxes = Axes.X,
                                    Height = track_height,
                                    Anchor = Anchor.CentreLeft,
                                    Origin = Anchor.CentreLeft,
                                },
                            },
                            LeftBoxContainer = new Container
                            {
                                Height = track_height,
                                Anchor = Anchor.CentreLeft,
                                Origin = Anchor.CentreLeft,
                                Masking = false,
                                Children = new Drawable[] {
                                    LeftBoxGlow = createWave(wave_glow_radius, accentColour.Opacity(wave_glow_alpha), additive: true),
                                    LeftBox = createWave(wave_radius, accentColour),
                                    LeftBoxHighlight = createWave(wave_highlight_radius, Color4.White.Opacity(0.22f), additive: true),
                                },
                            },
                        },
                    },
                },
                nubContainer = new NubHoverContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    HoverChanged = hovered =>
                    {
                        isBarHovered = hovered;
                        updateNubHighlight();
                    },
                    Child = Nub = new SliderNub
                    {
                        Anchor = Anchor.CentreLeft,
                        Origin = Anchor.Centre,
                        RelativePositionAxes = Axes.X,
                        OnDoubleClicked = () => ResetToDefault.Invoke(),
                    },
                },
                // The chapter dots are drawn above everything, including the nub, so that they stay readable on the bright
                // played half and can be clicked anywhere along the track.
                chapterContainer = new Container
                {
                    RelativeSizeAxes = Axes.X,
                    Height = track_height,
                    Anchor = Anchor.CentreLeft,
                    Origin = Anchor.CentreLeft,
                },
            };
        }

        private static SmoothPath createWave(float radius, ColourInfo colour, bool additive = false) => new SmoothPath
        {
            AlwaysPresent = true,
            PathRadius = radius,
            Colour = colour,
            Blending = additive ? BlendingParameters.Additive : BlendingParameters.Mixture,
            // Path sizes itself to the vertices padded by PathRadius on every side, so shift it back by that
            // amount to keep the start of the played portion flush with the left edge of the track.
            Position = new Vector2(-radius, 0),
            Anchor = Anchor.CentreLeft,
            Origin = Anchor.CentreLeft,
        };

        [BackgroundDependencyLoader(true)]
        private void load(OverlayColourProvider overlayColourProvider)
        {
            AccentColour = overlayColourProvider.Content2;
            BackgroundColour = overlayColourProvider.Content2.Darken(1);
            WavyToggle = configManager.GetBindable<bool>(AXPlayerSetting.WavySeekBar);

            PlaybackSpeed.BindValueChanged(speed =>
            {
                this.TransformBindableTo(speedRolling, speed.NewValue, 2400, Easing.OutQuint);
            }, true);

            IsPlaying.BindValueChanged(what =>
            {
                this.TransformBindableTo(amplitudeAnimated, what.NewValue && WavyToggle.Value ? 3.5f : 0f, 400, Easing.OutQuint);
            }, true);

            WavyToggle.BindValueChanged(what =>
            {
                this.TransformBindableTo(amplitudeAnimated, what.NewValue && IsPlaying.Value ? 3.5f : 0f, 400, Easing.OutQuint);
            }, true);
        }

        private void updateColours()
        {
            LeftBox.FadeColour(accentColour, 500, Easing.OutQuint);
            LeftBoxGlow.FadeColour(accentColour.Opacity(wave_glow_alpha), 500, Easing.OutQuint);
            Nub.AccentColour = accentColour;
            RightBox.FadeColour(backgroundColour, 500, Easing.OutQuint);

            RightBoxGradient.FadeColour(ColourInfo.GradientHorizontal(accentColour.Opacity(0.55f), accentColour.Opacity(0)), 500, Easing.OutQuint);
        }

        [Resolved]
        private AXPlayerConfigManager configManager { get; set; } = null!;

        private Bindable<bool> WavyToggle = new Bindable<bool>();

        [Resolved]
        private OverlayColourProvider overlayColourProvider { get; set; } = null!;

        [Resolved]
        private PrismPlayerAppBase app { get; set; } = null!;

        [Resolved]
        private YouTubeAPI api { get; set; } = null!;

        public void GetPalette(Video video)
        {
            ArgumentNullException.ThrowIfNull(video);

            int requestVersion = Interlocked.Increment(ref paletteRequestVersion);
            _ = updatePaletteAsync(video, requestVersion);
        }

        private async Task updatePaletteAsync(Video video, int requestVersion)
        {
            try
            {
                string? thumbnailUrl = video.Snippet?.Thumbnails?.High?.Url;

                string? originalThumbnailUrl = video.Snippet?.Thumbnails?.High?.Url;

                if (string.IsNullOrWhiteSpace(thumbnailUrl))
                    throw new InvalidOperationException("The video does not have a high-resolution thumbnail.");

                // The DeArrow thumbnail is generated on demand and may not be there yet, so YouTube's own
                // thumbnail is used when the frame cannot be loaded.
                byte[]? imageBytes = await DeArrow.GetThumbnailBytesAsync(thumbnailUrl, originalThumbnailUrl, url => loadThumbnailBytes(video.Id, url)).ConfigureAwait(false);

                if (imageBytes == null)
                    throw new InvalidOperationException("Neither the DeArrow nor the original thumbnail could be loaded.");

                using Image<Rgba32> bitmap = SixLabors.ImageSharp.Image.Load<Rgba32>(imageBytes);

                Palette palette = new PaletteBuilder().Generate(new BitmapHelper(bitmap));
                int? accentRgb = palette.LightMutedSwatch?.Rgb;
                int? backgroundRgb = palette.DarkMutedSwatch?.Rgb;

                if (accentRgb is null || backgroundRgb is null)
                    throw new InvalidOperationException("The thumbnail palette does not contain suitable muted colours.");

                applyPalette(requestVersion, System.Drawing.Color.FromArgb(accentRgb.Value), System.Drawing.Color.FromArgb(backgroundRgb.Value));
            }
            catch (Exception)
            {
                applyPalette(requestVersion, overlayColourProvider.Content2, overlayColourProvider.Content2.Darken(1));
            }
        }

        /// <summary>
        /// Loads the bytes of a thumbnail. A community thumbnail is downloaded on its own: the entries of the
        /// cache are keyed by video id only, so a cached community thumbnail would outlive the DeArrow setting.
        /// </summary>
        private Task<byte[]> loadThumbnailBytes(string videoId, string url)
            => api.IsCommunityThumbnail(url)
                ? MediaThumbnailCache.DownloadThumbnailAsync(MediaCacheKind.VideoThumbnail, url)
                : MediaThumbnailCache.GetThumbnailAsync(MediaCacheKind.VideoThumbnail, $"{videoId}-wavy", url);

        private void applyPalette(int requestVersion, Color4 accent, Color4 background)
        {
            Schedule(() =>
            {
                if (requestVersion != Volatile.Read(ref paletteRequestVersion))
                    return;

                AccentColour = accent;
                BackgroundColour = background;
            });
        }

        protected override void Update()
        {
            base.Update();

            if (lastRangePadding != RangePadding)
            {
                nubContainer.Padding = new MarginPadding { Horizontal = RangePadding };
                lastRangePadding = RangePadding;
            }

            updateWaveState();

            updateWavePath();
        }

        private readonly Bindable<double> speedRolling = new Bindable<double>(1);
        private readonly Bindable<float> amplitudeAnimated = new Bindable<float>(0);
        private readonly Bindable<float> amplitudeAnimated2 = new Bindable<float>(0);

        private void updateWaveState()
        {
            if (isWavy)
                return;

            isWavy = true;
            this.TransformBindableTo(amplitudeAnimated2, 1f, 1250, Easing.OutQuint);
        }

        private void updateWavePath()
        {
            float amplitude = amplitudeAnimated.Value * amplitudeAnimated2.Value;
            float width = Math.Max(0, LeftBoxContainer.Width - nub_overlap);
            bool isFlat = amplitude <= 0.001f;

            // A flat wave only needs to be rebuilt when the track is resized, a wavy one scrolls every frame.
            if (isFlat && width == lastWaveWidth)
                return;

            lastWaveWidth = width;

            int pointCount = Math.Max(2, (int)MathF.Ceiling(width / wave_point_spacing) + 1);
            var vertices = new Vector2[pointCount];

            float phase = (float)(Time.Current * -0.05 * speedRolling.Value);

            for (int i = 0; i < pointCount; i++)
            {
                float x = Math.Min(i * wave_point_spacing, width);
                float angle = (x - phase) * wave_frequency;
                // A restrained second harmonic gives the playback line a less mechanical, more fluid shape.
                float y = isFlat ? 0 : (MathF.Sin(angle) + (MathF.Sin((angle * 1.8f) + 0.7f) * 0.18f)) * amplitude;
                vertices[i] = new Vector2(x, y);
            }

            LeftBox.Vertices = vertices;
            LeftBoxGlow.Vertices = vertices;
            LeftBoxHighlight.Vertices = vertices;
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            Current.BindDisabledChanged(disabled =>
            {
                Alpha = disabled ? 0.3f : 1;

                if (disabled)
                    Nub.Highlighted = false;
            }, true);

            Current.BindValueChanged(_ => updateMarkerPositions(), true);
        }

        /// <summary>
        /// Builds one marker per SponsorBlock segment. Called whenever the segments change.
        /// </summary>
        private void rebuildMarkers()
        {
            if (markerContainer == null)
                return;

            markerContainer.Clear();

            if (sponsorBlockSegments == null)
                return;

            foreach (ISponsorBlockSegment segment in sponsorBlockSegments)
            {
                if (!segment.ShouldSkip || segment.Duration <= 0)
                    continue;

                markerContainer.Add(new CircularContainer
                {
                    Masking = true,
                    RelativeSizeAxes = Axes.X,
                    RelativePositionAxes = Axes.X,
                    Height = marker_height,
                    Anchor = Anchor.CentreLeft,
                    Origin = Anchor.CentreLeft,
                    Child = new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                        Colour = MarkerColour ?? getCategoryColour(segment.Category),
                    }
                });
            }

            updateMarkerPositions();
        }

        /// <summary>
        /// Positions the markers along the track. Cheap enough to run every frame, since the marker layout depends on the
        /// current layout width and on the video length.
        /// </summary>
        private void updateMarkerPositions()
        {
            if (markerContainer.Count == 0)
                return;

            if (MarkerLength.Value > 0)
                markerLength = MarkerLength.Value;
            else
                markerLength = Current is BindableNumber<double> number ? Math.Max(0, number.MaxValue) : 0;

            // Without a length (the video metadata has not arrived yet) the segments cannot be placed, so they are hidden
            // rather than drawn at guessed positions.
            if (markerLength <= 0)
            {
                markerContainer.Alpha = 0;
                return;
            }

            markerContainer.Alpha = 1;

            int markerIndex = 0;

            foreach (ISponsorBlockSegment segment in sponsorBlockSegments ?? Array.Empty<ISponsorBlockSegment>())
            {
                if (!segment.ShouldSkip || segment.Duration <= 0)
                    continue;

                if (markerIndex >= markerContainer.Count)
                    break;

                Drawable marker = markerContainer[markerIndex++];

                // The segment bounds are in seconds, so dividing by the length gives the normalised position.
                double start = Math.Clamp(segment.Start / markerLength, 0, 1);
                double end = Math.Clamp(segment.End / markerLength, 0, 1);

                // X and Width are relative to the track, matching how the nub is positioned. Very short segments still
                // get a visible width, without pushing the marker past the end of the track.
                float trackWidth = Math.Max(0, markerContainer.DrawWidth);
                float markerStart = (float)start;
                float markerEnd = Math.Max((float)end, Math.Min(markerStart + (marker_min_width / Math.Max(1, trackWidth)), 1));

                marker.X = markerStart;
                marker.Width = Math.Max(0, markerEnd - markerStart);
            }
        }

        /// <summary>
        /// Builds one dot per chapter. Called whenever the chapters change.
        /// </summary>
        private void rebuildChapterMarkers()
        {
            if (chapterContainer == null)
                return;

            chapterContainer.Clear();

            if (chapters == null)
                return;

            foreach (VideoChapter chapter in chapters)
            {
                VideoChapter selected = chapter;

                chapterContainer.Add(new ChapterDot
                {
                    Anchor = Anchor.CentreLeft,
                    Origin = Anchor.Centre,
                    RelativePositionAxes = Axes.X,
                    Size = new Vector2(chapter_dot_hit_size),
                    DotSize = chapter_dot_size,
                    DotColour = ChapterColour ?? Color4.White,
                    //Y = (track_height / 2) * -1,
                    TooltipText = selected.Title,
                    Selected = () => ChapterSelected?.Invoke(selected),
                });
            }

            updateChapterPositions();
        }

        /// <summary>
        /// Positions the chapter dots along the track. Cheap enough to run every frame, since the dots depend on the
        /// current layout width and on the video length.
        /// </summary>
        private void updateChapterPositions()
        {
            if (chapterContainer.Count == 0)
                return;

            updateMarkerLength();

            // Without a length (the video metadata has not arrived yet) the chapters cannot be placed, so they are hidden
            // rather than drawn at guessed positions.
            if (markerLength <= 0)
            {
                chapterContainer.Alpha = 0;
                return;
            }

            chapterContainer.Alpha = 1;

            int chapterIndex = 0;

            foreach (VideoChapter chapter in chapters ?? Array.Empty<VideoChapter>())
            {
                if (chapterIndex >= chapterContainer.Count)
                    break;

                // The chapter start is in seconds, so dividing by the length gives the normalised position.
                chapterContainer[chapterIndex++].X = (float)Math.Clamp(chapter.Start / markerLength, 0, 1);
            }
        }

        private void updateMarkerLength()
        {
            if (MarkerLength.Value > 0)
                markerLength = MarkerLength.Value;
            else
                markerLength = Current is BindableNumber<double> number ? Math.Max(0, number.MaxValue) : 0;
        }

        /// <summary>
        /// A chapter dot. Clicking it jumps to the chapter, and hovering it shows the chapter name.
        /// </summary>
        public partial class ChapterDot : Container, IHasTooltip
        {
            public Action? Selected;

            public float DotSize { get; set; }

            public Color4 DotColour { get; set; }

            public LocalisableString TooltipText { get; set; }

            protected override void LoadComplete()
            {
                base.LoadComplete();

                // The dots are drawn over both halves of the track, so a dark rim keeps them readable on the bright
                // played half as well.
                Add(new Circle
                {
                    Size = new Vector2(DotSize + 2),
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Colour = Color4.Black.Opacity(0.35f),
                    Depth = 1,
                });

                Add(new Circle
                {
                    Size = new Vector2(DotSize),
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Colour = DotColour,
                });
            }

            protected override bool OnHover(HoverEvent e)
            {
                this.ScaleTo(1.5f, 120, Easing.OutQuint);
                return base.OnHover(e);
            }

            protected override void OnHoverLost(HoverLostEvent e)
            {
                this.ScaleTo(1f, 120, Easing.OutQuint);
                base.OnHoverLost(e);
            }

            protected override bool OnClick(ClickEvent e)
            {
                Select();
                return true;
            }

            /// <summary>
            /// Jumps to the chapter of this dot. This is what clicking the dot does, and it is also how the seek can be
            /// triggered from elsewhere (for example from a keyboard shortcut).
            /// </summary>
            public void Select() => Selected?.Invoke();
        }

        /// <summary>
        /// The colours the SponsorBlock browser extension uses for each category.
        /// </summary>
        private static Color4 getCategoryColour(SponsorBlockCategory category) => category switch
        {
            SponsorBlockCategory.Sponsor => Color4Extensions.FromHex(@"00c800"),
            SponsorBlockCategory.SelfPromo => Color4Extensions.FromHex(@"ffff00"),
            SponsorBlockCategory.Interaction => Color4Extensions.FromHex(@"cc00ff"),
            SponsorBlockCategory.Intro => Color4Extensions.FromHex(@"00ffff"),
            SponsorBlockCategory.Outro => Color4Extensions.FromHex(@"0202ed"),
            SponsorBlockCategory.Preview => Color4Extensions.FromHex(@"008fd6"),
            SponsorBlockCategory.Filler => Color4Extensions.FromHex(@"7300FF"),
            SponsorBlockCategory.MusicOfftopic => Color4Extensions.FromHex(@"ff9900"),
            SponsorBlockCategory.PoiHighlight => Color4Extensions.FromHex(@"ff1684"),
            _ => Color4Extensions.FromHex(@"00c800"),
        };

        protected override bool OnDragStart(DragStartEvent e)
        {
            bool handled = base.OnDragStart(e);

            if (handled)
            {
                isDragging = true;
                updateNubHighlight();
            }

            return handled;
        }

        protected override void OnDragEnd(DragEndEvent e)
        {
            isDragging = false;
            updateNubHighlight();
            base.OnDragEnd(e);
        }

        private void updateNubHighlight()
            => Nub.Highlighted = !Current.Disabled && (isBarHovered || isDragging);

        protected override bool ShouldHandleAsRelativeDrag(MouseDownEvent e)
            => Nub.ReceivePositionalInputAt(e.ScreenSpaceMouseDownPosition);

        protected override void UpdateAfterChildren()
        {
            base.UpdateAfterChildren();

            float trackWidth = mainContent.DrawWidth;
            float nubCentre = Nub.ToSpaceOfOtherDrawable(Vector2.Zero, mainContent).X;

            LeftBoxContainer.Width = Math.Clamp(RangePadding + nubCentre - nub_overlap, 0, trackWidth);
            RightBoxContainer.Width = Math.Clamp(trackWidth - nubCentre - nub_overlap - RangePadding, 0, trackWidth);

            // The markers are only visible from the playback position onwards, mirroring how the played half grows.
            theMask.MaskStart = LeftBoxContainer.Width;

            updateMarkerPositions();
            updateChapterPositions();
        }

        protected override void UpdateValue(float value)
        {
            Nub.MoveToX(value, 250, Easing.OutQuint);
        }

        /// <summary>
        /// A full-size input surface spanning the bar, so that hovering anywhere over the seek bar can highlight the nub.
        /// </summary>
        private partial class NubHoverContainer : Container
        {
            public Action<bool>? HoverChanged;

            protected override bool OnHover(HoverEvent e)
            {
                HoverChanged?.Invoke(true);
                return base.OnHover(e);
            }

            protected override void OnHoverLost(HoverLostEvent e)
            {
                HoverChanged?.Invoke(false);
                base.OnHoverLost(e);
            }
        }
    }
}
