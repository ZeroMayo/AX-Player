// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using PrismPlayer.App.Graphics.Sprites;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;

namespace PrismPlayer.App.Graphics.UserInterfaceV2
{
    /// <summary>
    /// A heading which introduces a section in the settings overlay.
    /// </summary>
    /// <remarks>
    /// The heading removes itself (including the layout space it occupies) while a settings search is active
    /// and none of the settings belonging to its section match the search query.
    /// </remarks>
    public partial class SettingsSectionHeader : Container
    {
        /// <summary>
        /// Whether this heading should be displayed. This is only used to hide headings which don't match an active settings search.
        /// </summary>
        public readonly BindableBool CanBeShown = new BindableBool(true);

        public LocalisableString Title { get; init; }

        public IconUsage Icon { get; init; }

        /// <summary>
        /// The horizontal padding of the heading content. Defaults to 30 to line up with settings items.
        /// </summary>
        public float HorizontalPadding { get; init; } = 30;

        public SettingsSectionHeader()
        {
            CanBeShown.BindValueChanged(_ => Invalidate(Invalidation.Presence));
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider overlayColourProvider)
        {
            RelativeSizeAxes = Axes.X;
            AutoSizeAxes = Axes.Y;
            Masking = true;

            Margin = new MarginPadding()
            {
                Vertical = 4,
            };

            InternalChild = new Container
            {
                Masking = true,
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Padding = new MarginPadding { Horizontal = HorizontalPadding },
                Children = new Drawable[]
                {
                    new FillFlowContainer
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Direction = FillDirection.Horizontal,
                        Colour = overlayColourProvider.Light2,
                        Anchor = Anchor.CentreLeft,
                        Origin = Anchor.CentreLeft,
                        Padding = new MarginPadding(6),
                        Spacing = new osuTK.Vector2(4, 0),
                        Children = new Drawable[]
                        {
                            new SpriteIcon
                            {
                                Width = 12,
                                Height = 12,
                                Icon = Icon,
                                Anchor = Anchor.CentreLeft,
                                Origin = Anchor.CentreLeft,
                            },
                            new TruncatingSpriteText
                            {
                                RelativeSizeAxes = Axes.X,
                                Text = Title,
                                Anchor = Anchor.CentreLeft,
                                Origin = Anchor.CentreLeft,
                                Font = PrismPlayerApp.DefaultFont.With(weight: "Bold"),
                            }
                        }
                    }
                }
            };
        }

        public override bool IsPresent => base.IsPresent && CanBeShown.Value;
    }
}
