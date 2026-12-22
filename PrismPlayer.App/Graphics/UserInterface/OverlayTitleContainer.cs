// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Text;
using PrismPlayer.App.Graphics.Sprites;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Input;
using osu.Framework.Input.Events;
using osu.Framework.Localisation;

namespace PrismPlayer.App.Graphics.UserInterface
{
    public partial class OverlayTitleContainer : CircularContainer
    {
        public LocalisableString Text
        {
            get;
            set
            {
                if (field == value) return;
                field = value;
                titleText?.Text = value;
                Invalidate(Invalidation.DrawNode);
            }
        }

        public IconUsage Icon
        {
            get;
            set
            {
                field = value;
                icon?.Icon = value;
                Invalidate(Invalidation.DrawNode);
            }
        }

        public int TextSize
        {
            get;
            set
            {
                field = value;
                icon?.Size = new osuTK.Vector2(value);
                titleText?.Font = PrismPlayerApp.DefaultFont.With(size: value, weight: "ExtraBold");
                Invalidate(Invalidation.DrawNode);
            }
        } = 18;

        private ProjectYomiSpriteText titleText;

        private SpriteIcon icon;

        /// <summary>
        /// Whether we should block any positional input from interacting with things behind us.
        /// </summary>
        protected virtual bool BlockPositionalInput => true;

        /// <summary>
        /// Scroll events are sometimes required to be handled differently to general positional input.
        /// This covers whether scroll events that occur within this overlay's bounds are blocked or not.
        /// Defaults to the same value as <see cref="BlockPositionalInput"/>
        /// </summary>
        protected virtual bool BlockScrollInput => BlockPositionalInput;

        /// <summary>
        /// Whether we should block any non-positional input from interacting with things behind us.
        /// </summary>
        protected virtual bool BlockNonPositionalInput => false;

        public override bool BuildNonPositionalInputQueue(List<Drawable> queue, bool allowBlocking = true)
        {
            if (PropagateNonPositionalInputSubTree && HandleNonPositionalInput && BlockNonPositionalInput)
            {
                // when blocking non-positional input behind us, we still want to make sure the global handlers receive events
                // but we don't want other drawables behind us handling them.
                queue.RemoveAll(d => !(d is IHandleGlobalKeyboardInput));
            }

            return base.BuildNonPositionalInputQueue(queue, allowBlocking);
        }

        public override bool DragBlocksClick => true;
        protected override bool OnHover(HoverEvent e) => BlockPositionalInput;
        protected override bool OnMouseDown(MouseDownEvent e) => BlockPositionalInput;
        protected override bool OnMouseMove(MouseMoveEvent e) => BlockPositionalInput;
        protected override bool OnScroll(ScrollEvent e) => BlockScrollInput && base.ReceivePositionalInputAt(e.ScreenSpaceMousePosition);

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider overlayColourProvider)
        {
            Masking = true;
            AutoSizeAxes = Axes.Both;

            InternalChildren = new Drawable[]
            {
                new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    Colour = overlayColourProvider.Background4,
                },
                new FillFlowContainer
                {
                    AutoSizeAxes = Axes.Both,
                    Anchor = Anchor.CentreLeft,
                    Origin = Anchor.CentreLeft,
                    Padding = new MarginPadding()
                    {
                        Horizontal = 14,
                        Vertical = 8,
                    },
                    Spacing = new osuTK.Vector2(4, 0),
                    Children = new Drawable[]
                    {
                        icon = new SpriteIcon
                        {
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            Size = new osuTK.Vector2(TextSize),
                            Colour = overlayColourProvider.Content2,
                            Icon = Icon,
                        },
                        titleText = new ProjectYomiSpriteText
                        {
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            Text = Text,
                            Font = PrismPlayerApp.DefaultFont.With(size: TextSize, weight: "ExtraBold"),
                            Colour = overlayColourProvider.Content2,
                        }
                    }
                }
            };
        }
    }
}
