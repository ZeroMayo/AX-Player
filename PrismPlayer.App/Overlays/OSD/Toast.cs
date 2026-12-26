// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using PrismPlayer.App.Graphics;
using PrismPlayer.App.Graphics.UserInterface;
using osu.Framework.Allocation;
using osu.Framework.Extensions.LocalisationExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Localisation;
using System.Linq;

namespace PrismPlayer.App.Overlays.OSD
{
    public partial class Toast : ToastBase
    {
        /// <summary>
        /// Extra text to be shown at the bottom of the toast. Usually a key binding if available.
        /// </summary>
        public LocalisableString ExtraText {
            get;
            set
            {
                field = value;
                ExtraSpriteText.Text = value.ToUpper();
            }
        }

        private const int toast_minimum_height = 66;

        private readonly Box background;

        protected readonly ProjectYomiTextFlowContainer ExtraSpriteText;
        protected readonly ProjectYomiTextFlowContainer ValueSpriteText, DescriptionText;

        protected FillFlowContainer ValueSpriteTextContainer;

        [Resolved]
        private OverlayColourProvider overlayColourProvider { get; set; } = null!;

        public Toast(LocalisableString description, LocalisableString value)
        {
            Anchor = Anchor.Centre;
            Origin = Anchor.Centre;

            // A toast's height is decided (and transformed) by the containing OnScreenDisplay.
            AutoSizeAxes = Axes.Both;

            Children = new Drawable[]
            {
                new Container // this container exists just to set a minimum width for the toast
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Height = toast_minimum_height,
                    Width = 450,
                },
                background = new Box
                {
                    RelativeSizeAxes = Axes.Both,
                },
                new FillFlowContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    Anchor = Anchor.CentreLeft,
                    Origin = Anchor.CentreLeft,
                    Direction = FillDirection.Vertical,
                    Spacing = new osuTK.Vector2(0, 2),
                    Padding = new MarginPadding() { Left = 16 },
                    Children = new Drawable[]
                    {
                        DescriptionText = new ProjectYomiTextFlowContainer(font => font.Font = PrismPlayerApp.DefaultFont.With(size: 20, weight: "ExtraBold"))
                        {
                            AutoSizeAxes = Axes.Both,
                            Name = "Description",
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            Text = description
                        },
                        ExtraSpriteText = new ProjectYomiTextFlowContainer(font => font.Font = PrismPlayerApp.DefaultFont.With(size: 12, weight: "Bold"))
                        {
                            AutoSizeAxes = Axes.Both,
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            Name = "Extra Text",
                            Text = ExtraText,
                        },
                    }
                },
                ValueSpriteTextContainer = new FillFlowContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    Anchor = Anchor.CentreRight,
                    Origin = Anchor.CentreRight,
                    Direction = FillDirection.Vertical,
                    Spacing = new osuTK.Vector2(0, 2),
                    Padding = new MarginPadding() { Right = 16 },
                    Children = new Drawable[]
                    {
                        ValueSpriteText = new ProjectYomiTextFlowContainer(font => font.Font = PrismPlayerApp.DefaultFont.With(size: 24, weight: "Light"))
                        {
                            AutoSizeAxes = Axes.Both,
                            Name = "Value",
                            Anchor = Anchor.CentreRight,
                            Origin = Anchor.CentreRight,
                            Text = value
                        },
                    },
                }
            };
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            //descriptionText.Origin = descriptionText.Anchor = (string.IsNullOrEmpty(extraText.Text.ToString())) ? Anchor.CentreLeft : Anchor.TopLeft;
            DescriptionText.Colour = ValueSpriteText.Colour = overlayColourProvider.Content2;
            background.Colour = overlayColourProvider.Background5;
            ExtraSpriteText.Colour = overlayColourProvider.Background1;

            if (string.IsNullOrEmpty(ExtraText.ToString()))
                ExtraSpriteText.Hide();
        }
    }
}
