// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using PrismPlayer.App.Graphics.Sprites;
using PrismPlayer.App.Graphics.UserInterface.LiveChat;
using PrismPlayer.App.Online;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Utils;
using osuTK;
using osuTK.Graphics;

namespace PrismPlayer.App.Graphics.UserInterface.NiconicoComments
{
    /// <summary>
    /// A single comment which scrolls across the video, drawn with an outline so it stays
    /// readable over any frame. The text colour, the outline colour and the text size can be
    /// changed at any time; the drawn layers are rebuilt whenever one of them changes. The
    /// comment is only shown while at least one pixel of it is inside the visible area. A
    /// comment which is not fully opaque is additionally blurred by the amount it has faded
    /// out, so it dissolves into the frame with a soft blurred fade instead of only becoming
    /// see-through.
    /// </summary>
    public partial class NiconicoCommentDrawable : CompositeDrawable
    {
        private const float horizontal_padding = 5;
        private const float vertical_padding = 3;

        /// <summary>
        /// How strongly a fully faded comment is blurred, relative to its text size.
        /// </summary>
        private const float blurred_fade_blur_ratio = 0.12f;

        /// <summary>
        /// The text size used when no other size is given.
        /// </summary>
        public const float DEFAULT_FONT_SIZE = 28;

        /// <summary>
        /// The colour of regular comment text.
        /// </summary>
        public static readonly Colour4 DEFAULT_TEXT_COLOUR = Color4.White;

        /// <summary>
        /// The colour of the outline drawn around every comment.
        /// </summary>
        public static readonly Colour4 DEFAULT_OUTLINE_COLOUR = Color4.Black;

        /// <summary>
        /// The colour used for highlighted comments, such as membership messages.
        /// </summary>
        public static readonly Colour4 DEFAULT_HIGHLIGHT_TEXT_COLOUR = new Color4(0.36f, 0.86f, 0.45f, 1f);

        private static readonly Vector2[] outline_offsets =
        {
            new Vector2(-1, -1),
            new Vector2(0, -1),
            new Vector2(1, -1),
            new Vector2(-1, 0),
            new Vector2(1, 0),
            new Vector2(-1, 1),
            new Vector2(0, 1),
            new Vector2(1, 1),
        };

        public LiveChatReplayMessage Message { get; }

        /// <summary>
        /// Whether at least one pixel of the comment is inside the visible area of its parent.
        /// The comment is shown while this is <see langword="true"/> and hidden otherwise.
        /// </summary>
        public bool IsOnScreen { get; private set; } = true;

        /// <summary>
        /// The text size of the comment, in pixels. The outline is scaled with it.
        /// </summary>
        public float FontSize
        {
            get => fontSize;
            set
            {
                if (value <= 0 || value == fontSize)
                    return;

                fontSize = value;
                font = baseFont.With(size: fontSize);
                rebuildLayers();
            }
        }

        /// <summary>
        /// The colour of regular comment text.
        /// </summary>
        public Colour4 TextColour
        {
            get => textColour;
            set => setColour(ref textColour, value);
        }

        /// <summary>
        /// The colour of the outline drawn around the comment.
        /// </summary>
        public Colour4 OutlineColour
        {
            get => outlineColour;
            set => setColour(ref outlineColour, value);
        }

        /// <summary>
        /// The colour used for highlighted comments, such as membership messages.
        /// </summary>
        public Colour4 HighlightTextColour
        {
            get => highlightTextColour;
            set => setColour(ref highlightTextColour, value);
        }

        /// <summary>
        /// Whether a comment which is not fully opaque is also blurred by the amount it has faded
        /// out, so it fades in and out of the frame softly instead of only becoming see-through.
        /// </summary>
        public bool BlurredFade { get; set; } = true;

        /// <summary>
        /// The blur currently applied to the comment by the blurred fade, in pixels. Zero while
        /// the comment is fully visible or while <see cref="BlurredFade"/> is disabled.
        /// </summary>
        public float BlurSigma => blurHost?.BlurSigma.X ?? 0;

        private readonly FontUsage baseFont;
        private readonly float fullOpacity;

        private float fontSize;
        private FontUsage font;
        private Colour4 textColour = DEFAULT_TEXT_COLOUR;
        private Colour4 outlineColour = DEFAULT_OUTLINE_COLOUR;
        private Colour4 highlightTextColour = DEFAULT_HIGHLIGHT_TEXT_COLOUR;

        private BufferedContainer blurHost = null!;
        private Container textHost = null!;

        private float appliedBlurSigma;

        public NiconicoCommentDrawable(LiveChatReplayMessage message, float fontSize = DEFAULT_FONT_SIZE, float opacity = 1, FontUsage? font = null)
        {
            Message = message;
            this.fontSize = fontSize > 0 ? fontSize : DEFAULT_FONT_SIZE;

            baseFont = font ?? PrismPlayerApp.DefaultFont.With(weight: "Bold");
            this.font = baseFont.With(size: this.fontSize);

            fullOpacity = Math.Clamp(opacity, 0, 1);

            Anchor = Anchor.TopLeft;
            Origin = Anchor.TopLeft;
            AutoSizeAxes = Axes.Both;
            Alpha = fullOpacity;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            InternalChild = new Container
            {
                AutoSizeAxes = Axes.Both,
                Padding = new MarginPadding
                {
                    Horizontal = horizontal_padding,
                    Vertical = vertical_padding,
                },
                Child = blurHost = new BufferedContainer(pixelSnapping: false)
                {
                    AutoSizeAxes = Axes.Both,
                    Child = textHost = new Container
                    {
                        AutoSizeAxes = Axes.Both,
                    },
                },
            };

            updateBlurPadding();
            buildLayers();
        }

        protected override void Update()
        {
            base.Update();

            if (textHost == null)
                return;

            updateBlur();

            bool onScreen = isAnyPixelOnScreen();

            if (onScreen == IsOnScreen)
                return;

            IsOnScreen = onScreen;

            if (onScreen)
                blurHost.Show();
            else
                blurHost.Hide();
        }

        /// <summary>
        /// Checks whether at least one pixel of the comment lies inside the visible area of its
        /// parent, so comments which completely scrolled out of the view are hidden instead of
        /// being kept on screen.
        /// </summary>
        private bool isAnyPixelOnScreen()
        {
            if (Parent == null)
                return true;

            Vector2 visibleArea = Parent.DrawSize;

            if (visibleArea.X <= 0 || visibleArea.Y <= 0)
                return true;

            Vector2 topLeft = ToSpaceOfOtherDrawable(Vector2.Zero, Parent);
            Vector2 size = DrawSize;

            float visibleWidth = Math.Min(topLeft.X + size.X, visibleArea.X) - Math.Max(topLeft.X, 0);
            float visibleHeight = Math.Min(topLeft.Y + size.Y, visibleArea.Y) - Math.Max(topLeft.Y, 0);

            return visibleWidth >= 1 && visibleHeight >= 1;
        }

        private bool hasBackground => Message.Kind is LiveChatReplayMessageKind.Paid or LiveChatReplayMessageKind.Sticker;

        private Colour4 getTextColour() => Message.Kind == LiveChatReplayMessageKind.Membership
            ? highlightTextColour
            : textColour;

        private void setColour(ref Colour4 target, Colour4 value)
        {
            if (target == value)
                return;

            target = value;
            rebuildLayers();
        }

        /// <summary>
        /// Rebuilds the drawn layers so a changed colour or size is applied immediately. The
        /// rebuild is deferred to the update thread when it is not already running there.
        /// </summary>
        private void rebuildLayers()
        {
            if (textHost == null || !IsLoaded)
                return;

            Schedule(() =>
            {
                if (textHost == null || !IsLoaded)
                    return;

                updateBlurPadding();
                textHost.Clear();
                buildLayers();
            });
        }

        /// <summary>
        /// Reserves room for the blur around the comment so the blurred pixels are not clipped at
        /// the edge of the buffered host.
        /// </summary>
        private void updateBlurPadding()
        {
            if (blurHost == null)
                return;

            blurHost.Padding = new MarginPadding(Blur.KernelSize(getMaximumBlurSigma()));
        }

        /// <summary>
        /// Blurs the drawn layers by the amount the comment has faded out, so the fade does not
        /// just make the comment see-through but also softens it.
        /// </summary>
        private void updateBlur()
        {
            float sigma = 0;

            if (blurHost != null && BlurredFade && fullOpacity > 0)
            {
                float fadeProgress = Math.Clamp(Alpha / fullOpacity, 0, 1);
                sigma = (1 - fadeProgress) * getMaximumBlurSigma();
            }

            if (MathF.Abs(sigma - appliedBlurSigma) < 0.01f)
                return;

            appliedBlurSigma = sigma;
            blurHost.BlurSigma = new Vector2(sigma);
        }

        /// <summary>
        /// The blur applied to a fully faded comment. It scales with the text size so the fade
        /// looks the same at every font size.
        /// </summary>
        private float getMaximumBlurSigma() => Math.Max(1, fontSize * blurred_fade_blur_ratio);

        private void buildLayers()
        {
            float outlineThickness = Math.Max(1, fontSize * 0.055f);

            if (hasBackground)
            {
                textHost.Add(new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Masking = true,
                    CornerRadius = 5,
                    Child = new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                        Colour = new Color4(0.95f, 0.72f, 0.18f, 0.55f),
                    },
                });
            }

            foreach (Vector2 offset in outline_offsets)
            {
                textHost.Add(createLayer(
                    outlineColour,
                    offset * outlineThickness,
                    outlineThickness,
                    false));
            }

            textHost.Add(createLayer(getTextColour(), Vector2.Zero, outlineThickness, true));
        }

        /// <summary>
        /// Builds one copy of the comment. The outline copies replace picture emoji with an
        /// invisible placeholder of the same size, so every copy has exactly the same width.
        /// </summary>
        private Container createLayer(Colour4 colour, Vector2 offset, float padding, bool includeEmoji)
        {
            return new Container
            {
                AutoSizeAxes = Axes.Both,
                Padding = new MarginPadding
                {
                    Left = padding + offset.X,
                    Top = padding + offset.Y,
                    Right = padding - offset.X,
                    Bottom = padding - offset.Y,
                },
                Child = createLine(colour, includeEmoji),
            };
        }

        private FillFlowContainer createLine(Colour4 colour, bool includeEmoji)
        {
            var line = new FillFlowContainer
            {
                AutoSizeAxes = Axes.Both,
                Direction = FillDirection.Horizontal,
            };

            if (Message.Segments.Count == 0)
            {
                if (!string.IsNullOrEmpty(Message.Text))
                    line.Add(createText(Message.Text, colour));

                return line;
            }

            foreach (LiveChatReplayTextSegment segment in Message.Segments)
            {
                if (segment.HasImage)
                {
                    if (includeEmoji)
                    {
                        line.Add(new LiveChatEmojiSprite(segment)
                        {
                            Size = new Vector2(fontSize),
                        });
                    }
                    else
                    {
                        line.Add(new Container
                        {
                            Size = new Vector2(fontSize),
                            Alpha = 0,
                        });
                    }

                    continue;
                }

                if (!string.IsNullOrEmpty(segment.Text))
                    line.Add(createText(segment.Text, colour));
            }

            return line;
        }

        private ProjectYomiSpriteText createText(string text, Colour4 colour) => new ProjectYomiSpriteText(false)
        {
            Text = text,
            Font = font,
            Colour = colour,
        };
    }
}
