// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using PrismPlayer.App.Localisation;
using PrismPlayer.App.Graphics;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osuTK;

namespace PrismPlayer.App.Overlays.OSD
{
    public partial class SpeedChangeToast : Toast
    {
        private readonly CircularContainer speedIndicator;
        private readonly SpriteIcon speedIcon;

        public SpeedChangeToast(double newSpeed)
            : base(AXPlayerStrings.PlaybackSpeedWithoutValue, $@"{newSpeed:0.##}x")
        {
            Add(speedIndicator = new CircularContainer
            {
                Anchor = Anchor.TopRight,
                Origin = Anchor.TopRight,
                Margin = new MarginPadding { Top = 12, Right = 12 },
                Size = new Vector2(34),
                Masking = true,
                Children = new Drawable[]
                {
                    new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                    },
                    speedIcon = new SpriteIcon
                    {
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        Size = new Vector2(20),
                        Icon = MaterialSymbols.Filled.TachometerAlt,
                    },
                },
            });
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colourProvider)
        {
            speedIndicator.Colour = colourProvider.Content2;
            speedIcon.Colour = colourProvider.Background5;
        }
    }
}
