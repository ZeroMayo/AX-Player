// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using PrismPlayer.App.Graphics;
using PrismPlayer.App.Localisation;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osuTK;
using osuTK.Graphics;

namespace PrismPlayer.App.Graphics.UserInterface
{
    /// <summary>
    /// A search text box with a button which clears the current search or filter query.
    /// </summary>
    public partial class ProjectYomiSearchTextBox : SearchTextBox
    {
        private readonly ClearButton clearButton;

        protected override float LeftRightPadding => 40;

        public ProjectYomiSearchTextBox()
        {
            AddInternal(clearButton = new ClearButton
            {
                Anchor = Anchor.CentreRight,
                Origin = Anchor.CentreRight,
                Margin = new MarginPadding { Right = 4 },
                Alpha = 0,
                Action = () =>
                {
                    Current.Value = string.Empty;
                    Schedule(TakeFocus);
                },
            });
        }

        [BackgroundDependencyLoader(true)]
        private void load(OverlayColourProvider? colourProvider)
        {
            // Cover any text scrolling underneath the button while it is visible.
            clearButton.BackgroundColour = colourProvider?.Background3 ?? Color4.Black;
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();
            Current.BindValueChanged(_ => updateClearButton(), true);
        }

        private void updateClearButton()
        {
            bool hasText = !string.IsNullOrEmpty(Current.Value);
            clearButton.Enabled.Value = hasText;
            clearButton.TooltipText = hasText ? AXPlayerStrings.ClearSearch : string.Empty;
            clearButton.FadeTo(hasText ? 1 : 0, 100, Easing.OutQuint);
        }

        private partial class ClearButton : IconButton
        {
            public ClearButton()
                : base(HoverSampleSet.ButtonSidebar)
            {
                Name = "Clear search";
                TooltipText = AXPlayerStrings.ClearSearch;
                Icon = MaterialSymbols.Filled.Times;
                IconScale = new Vector2(0.75f);
                Size = new Vector2(30);
                BackgroundColour = Color4.Transparent;
            }
        }
    }
}
