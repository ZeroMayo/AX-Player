// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using PrismPlayer.App.Graphics.UserInterface;
using PrismPlayer.App.Graphics.UserInterfaceV2;
using PrismPlayer.App.Localisation;
using PrismPlayer.App.Online;
using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osuTK;
using osuTK.Graphics;

namespace PrismPlayer.App.Graphics.Videos
{
    /// <summary>
    /// Shown inside the player for a SponsorBlock segment. It either reports that a segment was skipped and offers to
    /// undo it, or asks whether the segment that is playing right now should be skipped.
    /// </summary>
    public partial class SponsorBlockSkipToast : Container
    {
        public const double DEFAULT_DISPLAY_DURATION = 5000;
        public const double FADE_DURATION = 250;

        private const float BUTTON_SIZE = 28;

        private readonly Action? undoAction;
        private readonly Action? skipAction;

        private Container content = null!;
        private SpriteIcon icon = null!;
        private ProjectYomiTextFlowContainer text = null!;
        private RoundedIconOnlyButton undoButton = null!;
        private RoundedIconOnlyButton skipButton = null!;

        /// <param name="undoAction">Invoked when the viewer asks to undo a skip that was just made.</param>
        /// <param name="skipAction">Invoked when the viewer asks to skip the segment that is playing.</param>
        public SponsorBlockSkipToast(Action? undoAction = null, Action? skipAction = null)
        {
            this.undoAction = undoAction;
            this.skipAction = skipAction;

            AutoSizeAxes = Axes.Both;
            Alpha = 0;
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider overlayColourProvider)
        {
            Child = content = new Container
            {
                AutoSizeAxes = Axes.Both,
                Masking = true,
                CornerRadius = 10,
                Children = new Drawable[]
                {
                    new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                        Colour = ColourInfo.GradientVertical(overlayColourProvider.Background5.Opacity(0.95f), overlayColourProvider.Background4.Opacity(0.95f)),
                    },
                    new FillFlowContainer
                    {
                        AutoSizeAxes = Axes.Both,
                        Direction = FillDirection.Horizontal,
                        Spacing = new Vector2(8, 0),
                        Padding = new MarginPadding { Left = 28, Right = 28, Vertical = 12 },
                        Children = new Drawable[]
                        {
                            icon = new SpriteIcon
                            {
                                Anchor = Anchor.CentreLeft,
                                Origin = Anchor.CentreLeft,
                                Size = new Vector2(18),
                                Icon = MaterialSymbols.Filled.FastForward,
                                Colour = Color4.White,
                            },
                            text = new ProjectYomiTextFlowContainer(f => f.Font = PrismPlayerApp.DefaultFont.With(size: 15, weight: "SemiBold"))
                            {
                                AutoSizeAxes = Axes.Both,
                                Anchor = Anchor.CentreLeft,
                                Origin = Anchor.CentreLeft,
                                Colour = overlayColourProvider.Content2,
                            },
                            // Only one of the two buttons is shown at a time: the prompt offers to skip, and the
                            // notification that follows it offers to undo that skip. They share one slot so that the
                            // toast does not change width when it switches between the two.
                            new Container
                            {
                                Size = new Vector2(28),
                                Anchor = Anchor.CentreLeft,
                                Origin = Anchor.CentreLeft,
                                Children = new Drawable[]
                                {
                                    skipButton = new RoundedIconOnlyButton(MaterialSymbols.Filled.FastForward)
                                    {
                                        Anchor = Anchor.Centre,
                                        Origin = Anchor.Centre,
                                        Size = Vector2.Zero,
                                        TooltipText = AXPlayerStrings.SponsorBlockSkipNow,
                                        Action = skip,
                                        Alpha = 0,
                                        Enabled = { Value = false },
                                    },
                                    undoButton = new RoundedIconOnlyButton(MaterialSymbols.Filled.Undo)
                                    {
                                        Anchor = Anchor.Centre,
                                        Origin = Anchor.Centre,
                                        Size = new Vector2(28),
                                        TooltipText = AXPlayerStrings.SponsorBlockUndoSkip,
                                        Action = undo,
                                    },
                                },
                            },
                        },
                    },
                },
            };
        }

        /// <summary>
        /// Shows which segment was skipped, and offers to undo it. The toast goes away on its own after a while.
        /// </summary>
        public void Show(SponsorBlockCategory category)
        {
            text.Text = AXPlayerStrings.SponsorBlockSkipped(category.GetLocalisableName());

            showButton(undoButton, skipButton);

            present();

            this.Delay(DEFAULT_DISPLAY_DURATION).FadeOut(FADE_DURATION, Easing.OutQuint);
        }

        /// <summary>
        /// Asks whether the segment that is playing should be skipped. Unlike <see cref="Show"/>, the prompt stays until
        /// it is either answered or <see cref="Dismiss"/>ed when the viewer leaves the segment.
        /// </summary>
        public void ShowSkipPrompt(SponsorBlockCategory category)
        {
            text.Text = AXPlayerStrings.SponsorBlockSegmentFound(category.GetLocalisableName());

            showButton(skipButton, undoButton);

            present();
        }

        /// <summary>
        /// Shows one of the two buttons and hides the other. The two share the same slot, so the hidden one is also
        /// collapsed and disabled: otherwise it would still sit on top and take the clicks meant for the visible one.
        /// </summary>
        private static void showButton(RoundedIconOnlyButton visible, RoundedIconOnlyButton hidden)
        {
            visible.Size = new Vector2(BUTTON_SIZE);
            visible.Alpha = 1;
            visible.Enabled.Value = true;

            hidden.Size = Vector2.Zero;
            hidden.Alpha = 0;
            hidden.Enabled.Value = false;
        }

        private void present()
        {
            FinishTransforms();

            // The toast itself is the slide, the content fades in separately so the movement stays subtle.
            content.MoveToX(-6).Then().MoveToX(0, FADE_DURATION, Easing.OutQuint);
            content.FadeIn(FADE_DURATION, Easing.OutQuint);
            this.FadeIn(FADE_DURATION, Easing.OutQuint);
        }

        /// <summary>
        /// Hides the toast immediately, for example when the viewer seeks somewhere else.
        /// </summary>
        public void Dismiss()
        {
            FinishTransforms();
            Alpha = 0;
        }

        public override void Hide()
        {
            FinishTransforms();
            this.FadeOut(FADE_DURATION, Easing.OutQuint);
        }

        private void undo()
        {
            FinishTransforms();
            this.FadeOut(FADE_DURATION, Easing.OutQuint);
            undoAction?.Invoke();
        }

        private void skip()
        {
            FinishTransforms();
            this.FadeOut(FADE_DURATION, Easing.OutQuint);
            skipAction?.Invoke();
        }
    }
}
