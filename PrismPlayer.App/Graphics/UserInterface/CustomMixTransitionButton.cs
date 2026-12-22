// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using System;
using PrismPlayer.App.Graphics.UserInterfaceV2;
using PrismPlayer.App.Localisation;
using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osuTK;

namespace PrismPlayer.App.Graphics.UserInterface
{
    /// <summary>
    /// The button that sits between two playlist entries and opens the custom mix editor for their boundary.
    /// </summary>
    public partial class CustomMixTransitionButton : CompositeDrawable
    {
        /// <summary>
        /// The video the transition leads away from.
        /// </summary>
        public string OutgoingVideoId { get; set; }

        /// <summary>
        /// The video the transition leads into.
        /// </summary>
        public string IncomingVideoId { get; set; }

        /// <summary>
        /// Invoked when the button is clicked.
        /// </summary>
        public Action EditAction;

        private readonly Box line;
        private readonly RoundedIconOnlyButton button;

        private OverlayColourProvider colourProvider;
        private bool mixed;

        public CustomMixTransitionButton(string outgoingVideoId, string incomingVideoId)
        {
            OutgoingVideoId = outgoingVideoId;
            IncomingVideoId = incomingVideoId;

            RelativeSizeAxes = Axes.X;
            Height = 26;

            InternalChildren = new Drawable[]
            {
                line = new Box
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    RelativeSizeAxes = Axes.Y,
                    Width = 2,
                    Margin = new MarginPadding { Horizontal = 24 },
                },
                new Container
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    AutoSizeAxes = Axes.Both,
                    Child = button = new RoundedIconOnlyButton(MaterialSymbols.Outlined.Edit)
                    {
                        Size = new Vector2(24),
                        TooltipText = AXPlayerStrings.CustomMixEditTransition,
                        Action = () => EditAction?.Invoke(),
                    },
                },
            };
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider overlayColourProvider)
        {
            colourProvider = overlayColourProvider;
            button.BackgroundColour = overlayColourProvider.Background4;
            line.Colour = overlayColourProvider.Background4;

            updateState();
        }

        /// <summary>
        /// Marks the boundary as mixed, which highlights the button.
        /// </summary>
        public void UpdateState(bool isMixed)
        {
            mixed = isMixed;
            updateState();
        }

        private void updateState()
        {
            if (colourProvider == null)
                return;

            button.BackgroundColour = mixed ? colourProvider.Highlight1 : colourProvider.Background4;
            line.Colour = mixed ? colourProvider.Highlight1.Opacity(0.5f) : colourProvider.Background4;
        }
    }
}
