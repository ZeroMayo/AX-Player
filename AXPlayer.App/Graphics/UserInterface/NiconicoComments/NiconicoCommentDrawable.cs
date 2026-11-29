// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using AXPlayer.App.Graphics.Sprites;
using AXPlayer.App.Graphics.UserInterface.LiveChat;
using AXPlayer.App.Online;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osuTK;
using osuTK.Graphics;

namespace AXPlayer.App.Graphics.UserInterface.NiconicoComments
{
    /// <summary>
    /// A single comment which scrolls across the video, drawn with a dark outline so it stays
    /// readable over any frame.
    /// </summary>
    public partial class NiconicoCommentDrawable : CompositeDrawable
    {
        private const float horizontal_padding = 5;
        private const float vertical_padding = 3;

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

        private readonly float fontSize;
        private readonly FontUsage font;

        public NiconicoCommentDrawable(LiveChatReplayMessage message, float fontSize, float opacity = 1, FontUsage? font = null)
        {
            Message = message;
            this.fontSize = fontSize;
            this.font = (font ?? AXPlayerApp.DefaultFont.With(weight: "Bold")).With(size: fontSize);

            Anchor = Anchor.TopLeft;
            Origin = Anchor.TopLeft;
            AutoSizeAxes = Axes.Both;
            Alpha = opacity;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            float outlineThickness = Math.Max(1, fontSize * 0.055f);

            var textHost = new Container
            {
                AutoSizeAxes = Axes.Both,
            };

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
                    Color4.Black,
                    offset * outlineThickness,
                    outlineThickness,
                    false));
            }

            textHost.Add(createLayer(getTextColour(), Vector2.Zero, outlineThickness, true));

            InternalChild = new Container
            {
                AutoSizeAxes = Axes.Both,
                Padding = new MarginPadding
                {
                    Horizontal = horizontal_padding,
                    Vertical = vertical_padding,
                },
                Child = textHost,
            };
        }

        private bool hasBackground => Message.Kind is LiveChatReplayMessageKind.Paid or LiveChatReplayMessageKind.Sticker;

        private Color4 getTextColour() => Message.Kind == LiveChatReplayMessageKind.Membership
            ? new Color4(0.36f, 0.86f, 0.45f, 1f)
            : Color4.White;

        /// <summary>
        /// Builds one copy of the comment. The outline copies replace picture emoji with an
        /// invisible placeholder of the same size, so every copy has exactly the same width.
        /// </summary>
        private Container createLayer(Color4 colour, Vector2 offset, float padding, bool includeEmoji)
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

        private FillFlowContainer createLine(Color4 colour, bool includeEmoji)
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

        private ProjectYomiSpriteText createText(string text, Color4 colour) => new ProjectYomiSpriteText(false)
        {
            Text = text,
            Font = font,
            Colour = colour,
        };
    }
}
