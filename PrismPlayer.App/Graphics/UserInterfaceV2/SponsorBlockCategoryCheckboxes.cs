// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using PrismPlayer.App.Config;
using PrismPlayer.App.Online;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;

namespace PrismPlayer.App.Graphics.UserInterfaceV2
{
    /// <summary>
    /// The categories SponsorBlock skips, as one switch per category. The selection is stored in the configuration as a
    /// comma separated list of API names, so that categories added by SponsorBlock later do not break the configuration.
    /// </summary>
    public partial class SponsorBlockCategoryCheckboxes : CompositeDrawable, IFormControl
    {
        private static readonly (SponsorBlockCategory category, IconUsage icon)[] categories = new[]
        {
            (SponsorBlockCategory.Sponsor, MaterialSymbols.Filled.Star),
            (SponsorBlockCategory.SelfPromo, MaterialSymbols.Filled.Bookmark),
            (SponsorBlockCategory.Interaction, MaterialSymbols.Filled.CommentAlt),
            (SponsorBlockCategory.Intro, MaterialSymbols.Filled.FastForward),
            (SponsorBlockCategory.Outro, MaterialSymbols.Filled.Flag),
            (SponsorBlockCategory.Preview, MaterialSymbols.Filled.History),
            (SponsorBlockCategory.Filler, MaterialSymbols.Filled.Times),
            (SponsorBlockCategory.MusicOfftopic, MaterialSymbols.Filled.VolumeMute),
        };

        /// <summary>
        /// Caption describing this control, displayed on top of the captions of the categories.
        /// </summary>
        public LocalisableString Caption { get; init; }

        /// <summary>
        /// Hint text containing an extended description of this control, displayed in a tooltip when hovering the caption.
        /// </summary>
        public LocalisableString HintText { get; init; }

        public FormControlCornerType CornerType { get; set; } = FormControlCornerType.None;

        public IconUsage Icon { get; set; }

        private Bindable<string> selection = null!;

        /// <summary>
        /// The categories that are currently selected, as they are stored in the configuration.
        /// </summary>
        public string SelectedCategories => selection.Value;

        /// <summary>
        /// The switches, keyed by the category they toggle.
        /// </summary>
        private readonly Dictionary<SponsorBlockCategory, SwitchButton> switches = new Dictionary<SponsorBlockCategory, SwitchButton>();

        private FillFlowContainer switchesContainer = null!;

        /// <summary>
        /// Whether the switches are being updated from the configuration, so that their changes are not written back.
        /// </summary>
        private bool updatingFromConfig;

        [Resolved]
        private AXPlayerConfigManager config { get; set; } = null!;

        public SponsorBlockCategoryCheckboxes()
        {
            RelativeSizeAxes = Axes.X;
            AutoSizeAxes = Axes.Y;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            selection = config.GetBindable<string>(AXPlayerSetting.SponsorBlockCategories);

            InternalChild = new Container
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Masking = true,
                CornerRadius = PrismPlayerApp.UI_CORNER_RADIUS,
                Children = new Drawable[]
                {
                    new FormControlBackground(CornerType),
                    new FillFlowContainer
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Padding = new MarginPadding { Vertical = 9, Left = 9, Right = 13 },
                        Direction = FillDirection.Vertical,
                        Spacing = new osuTK.Vector2(0, 2),
                        Children = new Drawable[]
                        {
                            new Container
                            {
                                RelativeSizeAxes = Axes.X,
                                AutoSizeAxes = Axes.Y,
                                Padding = new MarginPadding { Left = 4, Right = 56 + 5, Bottom = 4 },
                                Child = new FormFieldCaption
                                {
                                    Caption = Caption,
                                    TooltipText = HintText,
                                    Icon = Icon,
                                },
                            },
                            switchesContainer = new FillFlowContainer
                            {
                                RelativeSizeAxes = Axes.X,
                                AutoSizeAxes = Axes.Y,
                                Direction = FillDirection.Vertical,
                                Spacing = new osuTK.Vector2(0, 2),
                            },
                        },
                    },
                },
            };

            foreach (var (category, icon) in categories)
            {
                var button = new SwitchButton
                {
                    Anchor = Anchor.CentreRight,
                    Origin = Anchor.CentreRight,
                };

                switches[category] = button;

                // The switches are collected before the handlers run, so a switch added later cannot fire during construction.
                button.Current.BindValueChanged(e =>
                {
                    if (updatingFromConfig)
                        return;

                    setSelected(category, e.NewValue);
                    ValueChanged?.Invoke();
                });

                switchesContainer.Add(new Container
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Children = new Drawable[]
                    {
                        new Container
                        {
                            RelativeSizeAxes = Axes.X,
                            AutoSizeAxes = Axes.Y,
                            Padding = new MarginPadding { Left = 4, Right = 56 + 5, Top = 4 },
                            Child = new FormFieldCaption
                            {
                                Caption = category.GetLocalisableName(),
                                Icon = icon,
                            },
                        },
                        button,
                    },
                });
            }
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            // The configuration can change outside of this control (for example when everything is reset to its defaults).
            selection.BindValueChanged(_ => updateSwitches());
            updateSwitches();
        }

        private void setSelected(SponsorBlockCategory category, bool selected)
        {
            SponsorBlockCategory[] current = SponsorBlockCategoryExtensions.ParseCategories(selection.Value);

            SponsorBlockCategory[] updated = selected
                ? SponsorBlockCategoryExtensions.ALL.Where(c => current.Contains(c) || c == category).ToArray()
                : current.Where(c => c != category).ToArray();

            selection.Value = SponsorBlockCategoryExtensions.FormatCategories(updated);
        }

        /// <summary>
        /// Mirrors the stored selection in the switches. The switches are updated inside a suppression window so that
        /// writing the values back does not rewrite the configuration.
        /// </summary>
        private void updateSwitches()
        {
            SponsorBlockCategory[] current = SponsorBlockCategoryExtensions.ParseCategories(selection.Value);

            updatingFromConfig = true;

            try
            {
                foreach (var (category, button) in switches)
                    button.Current.Value = current.Contains(category);
            }
            finally
            {
                updatingFromConfig = false;
            }
        }

        public IEnumerable<LocalisableString> FilterTerms
        {
            get
            {
                var terms = new List<LocalisableString> { Caption, HintText };
                terms.AddRange(categories.Select(c => c.category.GetLocalisableName()));
                return terms;
            }
        }

        public event Action? ValueChanged;

        public bool IsDefault => selection.IsDefault;

        public void SetDefault() => selection.SetDefault();

        public bool IsDisabled => selection.Disabled;
    }
}
