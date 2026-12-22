// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using PrismPlayer.App.Graphics.UserInterface;
using PrismPlayer.App.Online;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Logging;
using osuTK.Graphics;
using Vortice.Direct3D11;

namespace PrismPlayer.App.Graphics.UserInterfaceV2
{
    public partial class FormControlBackgroundWithProfileImage : CompositeDrawable
    {
        public const float CORNER_EXPONENT = 2.5f;
        public const float BORDER_THICKNESS = 2.5f;

        private VisualStyle visualStyle;

        public VisualStyle VisualStyle
        {
            get => visualStyle;
            set
            {
                visualStyle = value;
                updateStyle();
            }
        }

        private bool enabled;

        public bool Enabled
        {
            get => enabled;
            set
            {
                enabled = value;
                updateStyle();
            }
        }

        public bool IsCheckbox;

        [Resolved]
        private OverlayColourProvider colourProvider { get; set; } = null!;

        private readonly Box box, box2;
        private readonly Box flashLayer;

        private readonly HoverSounds sounds;

        private readonly ProfileImageWithoutMasking profileImage;

        public FormControlBackgroundWithProfileImage(FormControlCornerType cornerType)
        {
            RelativeSizeAxes = Axes.Both;

            Masking = true;

            switch (cornerType)
            {
                case FormControlCornerType.Top:
                    CornerRadius = new CornersInfo(PrismPlayerApp.UI_CORNER_RADIUS, 8, PrismPlayerApp.UI_CORNER_RADIUS, 8);
                    break;
                case FormControlCornerType.Center:
                    CornerRadius = new CornersInfo(8, 8, 8, 8);
                    break;
                case FormControlCornerType.Bottom:
                    CornerRadius = new CornersInfo(8, PrismPlayerApp.UI_CORNER_RADIUS, 8, PrismPlayerApp.UI_CORNER_RADIUS);
                    break;
                case FormControlCornerType.None:
                default:
                    CornerRadius = new CornersInfo(PrismPlayerApp.UI_CORNER_RADIUS);
                    break;
            }

            BorderThickness = BORDER_THICKNESS;

            InternalChildren = new Drawable[]
            {
                box = new Box
                {
                    Colour = Color4.White,
                    RelativeSizeAxes = Axes.Both,
                },
                profileImage = new ProfileImageWithoutMasking(150)
                {
                    Anchor = Anchor.CentreLeft,
                    Origin = Anchor.CentreLeft,
                },
                flashLayer = new Box
                {
                    Colour = Colour4.Transparent,
                    RelativeSizeAxes = Axes.Both,
                    //Blending = BlendingParameters.Additive,
                },
                sounds = new HoverSounds(),
            };
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            updateStyle();
            UpdateLoginState();
            FinishTransforms(true);
        }

        public void UpdateLoginState()
        {
            Schedule(() =>
            {
                if (!googleOAuth2.SignedIn.Value)
                {
                    profileImage.FadeOut(250);
                    return;
                }

                profileImage.FadeIn(250);

                try
                {
                    // The channel request can fail (offline, revoked session), and the avatar is only decoration.
                    string channelId = yt_api.GetMineChannel()?.Id;

                    if (!string.IsNullOrEmpty(channelId))
                        profileImage.UpdateProfileImage(channelId);
                }
                catch (Exception e)
                {
                    Logger.Error(e, "Failed to load the profile image of the signed in user.");
                }
            });
        }

        [Resolved]
        private GoogleOAuth2 googleOAuth2 { get; set; }

        [Resolved]
        private YouTubeAPI yt_api { get; set; }

        private void flash(Colour4 flashColour, double duration)
        {
            flashLayer.Colour = flashColour;
            flashLayer.FadeOutFromOne(duration, Easing.OutQuint);
        }

        /// <summary>
        /// Use when indicating that a change in value or a definitive action has occurred.
        /// </summary>
        public void FlashOnCommit() => flash(colourProvider.Dark2, 800);

        /// <summary>
        /// Use when rejecting the user's input as incorrect.
        /// </summary>
        public void FlashOnInputError() => flash(Colour4.Red, 200);

        private void updateStyle()
        {
            sounds.Enabled.Value = visualStyle != VisualStyle.Disabled;

            ColourInfo colour;

            switch (visualStyle)
            {
                case VisualStyle.Normal:
                    colour = colourProvider.Background4.Darken(0.1f);
                    break;

                case VisualStyle.Disabled:
                    colour = colourProvider.Background4;
                    break;

                case VisualStyle.Hovered:
                    colour = colourProvider.Background3.Darken(0.1f);
                    break;

                case VisualStyle.Focused:
                    colour = colourProvider.Background3.Darken(0.1f);
                    break;

                default:
                    throw new ArgumentOutOfRangeException();
            }

            this.TransformTo(nameof(BorderColour), colour, 250, Easing.OutQuint);

            /*
            if (IsCheckbox)
                this.TransformTo(nameof(CornerRadius), enabled ? new CornersInfo(PrismPlayerApp.UI_CORNER_RADIUS / 1.5f) : new CornersInfo(DrawHeight / 2), 250, Easing.OutQuint);
            */

            box.FadeColour(colour, 250, Easing.OutQuint);
        }
    }
}
