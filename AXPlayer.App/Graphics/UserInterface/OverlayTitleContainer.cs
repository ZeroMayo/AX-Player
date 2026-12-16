// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Text;
using AXPlayer.App.Graphics.Sprites;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;

namespace AXPlayer.App.Graphics.UserInterface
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
                titleText?.Font = AXPlayerApp.DefaultFont.With(size: value, weight: "ExtraBold");
                Invalidate(Invalidation.DrawNode);
            }
        } = 18;

        private ProjectYomiSpriteText titleText;

        private SpriteIcon icon;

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
                            Font = AXPlayerApp.DefaultFont.With(size: TextSize, weight: "ExtraBold"),
                            Colour = overlayColourProvider.Content2,
                        }
                    }
                }
            };
        }
    }
}
