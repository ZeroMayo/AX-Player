// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using PrismPlayer.App.Graphics.Containers;
using PrismPlayer.App.Graphics.Sprites;
using PrismPlayer.App.Graphics.UserInterfaceV2;
using PrismPlayer.App.Input.Binding;
using PrismPlayer.App.Localisation;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics.Colour;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osuTK;
using osuTK.Graphics;

namespace PrismPlayer.App.Graphics.UserInterface
{
    public partial class ShortcutHelpOverlay : SideOverlayContainer
    {
        public Action? CloseAction { get; set; }

        [Resolved]
        private GlobalShortcutManager shortcutManager { get; set; } = null!;

        [Resolved(canBeNull: true)]
        private LocalisationManager localisationManager { get; set; }

        private IBindable<string> shortcutBindings = null!;
        private RoundedIconButton resetAllButton = null!;
        private ProjectYomiScrollContainer shortcutScroll = null!;
        private FillFlowContainer shortcutRowFlow = null!;
        private ProjectYomiSearchTextBox shortcutSearch = null!;
        private bool shortcutSearchExpanded;
        private ProjectYomiSpriteText noMatchingShortcutsText = null!;
        private AXPlayerSettingsTabBar categoryTabBar = null!;
        private readonly Dictionary<GlobalShortcutCategory, SettingsSectionHeader> categoryHeaders = new();
        private readonly List<GlobalShortcutCategory> displayedCategories = new();
        private readonly List<GlobalShortcutCategory> visibleCategories = new();

        private IconButton searchButton;

        public ShortcutHelpOverlay()
        {
            Size = new Vector2(1f, 1f);
            Width = 540;
            RelativeSizeAxes = Axes.Y;
            CornerRadius = new CornersInfo(PrismPlayerApp.UI_CORNER_RADIUS, PrismPlayerApp.UI_CORNER_RADIUS, 0, 0);
            Masking = true;
            Origin = Anchor.CentreRight;
            Anchor = Anchor.CentreRight;
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider overlayColourProvider)
        {
            Children = new Drawable[]
            {
                new OverlayBackground
                {
                    RelativeSizeAxes = Axes.Both,
                },
                new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Child = shortcutScroll = new ProjectYomiScrollContainer
                    {
                        RelativeSizeAxes = Axes.Both,
                        ScrollbarVisible = true,
                        ProgressiveBlurTopHeight = 56,
                        Padding = new MarginPadding
                        {
                            Horizontal = 16,
                            Top = 56,
                            Bottom = 128,
                        },
                        Children = new Drawable[]
                        {
                            shortcutRowFlow = new FillFlowContainer
                            {
                                RelativeSizeAxes = Axes.X,
                                AutoSizeAxes = Axes.Y,
                                Direction = FillDirection.Vertical,
                                Spacing = new Vector2(4),
                                Children = createShortcutRows(),
                            },
                        },
                    },
                },
                new Box
                {
                    Name = "masking of overlay",
                    RelativeSizeAxes = Axes.X,
                    Colour = ColourInfo.GradientVertical(overlayColourProvider.Background5, overlayColourProvider.Background5.Opacity(0)),
                    Height = 104,
                },
                new Box
                {
                    Name = "masking of overlay",
                    RelativeSizeAxes = Axes.X,
                    Anchor = Anchor.BottomCentre,
                    Origin = Anchor.BottomCentre,
                    Colour = ColourInfo.GradientVertical(overlayColourProvider.Background5.Opacity(0), overlayColourProvider.Background5),
                    Height = 128,
                },
                new OverlayTitleContainer
                {
                    Origin = Anchor.TopCentre,
                    Anchor = Anchor.TopCentre,
                    Text = AXPlayerStrings.ShortcutHelpTitle,
                    Icon = MaterialSymbols.Filled.Keyboard,
                    Margin = new MarginPadding(16),
                },
                shortcutSearch = new ProjectYomiSearchTextBox
                {
                    Name = "Shortcut search",
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    RelativeSizeAxes = Axes.X,
                    Width = 0.87f,
                    Height = 38,
                    Margin = new MarginPadding { Left = 10, Right = 48, Top = 12 },
                    PlaceholderText = AXPlayerStrings.SearchShortcuts,
                },
                noMatchingShortcutsText = new ProjectYomiSpriteText
                {
                    Name = "No matching shortcuts",
                    Anchor = Anchor.TopCentre,
                    Origin = Anchor.TopCentre,
                    Text = AXPlayerStrings.NoMatchingShortcuts,
                    Margin = new MarginPadding { Top = 116 },
                    Font = PrismPlayerApp.DefaultFont.With(size: 18),
                    Colour = overlayColourProvider.Content2,
                    Alpha = 0,
                },
                resetAllButton = new RoundedIconButton(MaterialSymbols.Filled.Undo)
                {
                    Anchor = Anchor.BottomCentre,
                    Origin = Anchor.BottomCentre,
                    RelativeSizeAxes = Axes.X,
                    Size = new Vector2(0.9f, 50),
                    Text = AXPlayerStrings.ResetAllShortcuts,
                    Margin = new MarginPadding
                    {
                        Horizontal = 16,
                        Bottom = 68,
                    },
                    Action = () => shortcutManager.ResetAllBindings(),
                },
                categoryTabBar = new AXPlayerSettingsTabBar
                {
                    Anchor = Anchor.BottomCentre,
                    Origin = Anchor.BottomCentre,
                    Margin = new MarginPadding
                    {
                        Horizontal = 16,
                        Vertical = 10,
                    },
                },
                searchButton = new IconButton
                {
                    Name = "Search shortcuts",
                    Enabled = { Value = true },
                    Origin = Anchor.TopLeft,
                    Anchor = Anchor.TopLeft,
                    Size = new Vector2(35, 35),
                    IconScale = new Vector2(0.8f),
                    Margin = new MarginPadding(14),
                    Icon = MaterialSymbols.Filled.Search,
                    TooltipText = AXPlayerStrings.Search,
                    BackgroundColour = overlayColourProvider.Background4,
                    Action = toggleShortcutSearch,
                },
                new IconButton
                {
                    Enabled = { Value = true },
                    Origin = Anchor.TopRight,
                    Anchor = Anchor.TopRight,
                    Size = new Vector2(35, 35),
                    IconScale = new Vector2(0.8f),
                    Margin = new MarginPadding(14),
                    Icon = MaterialSymbols.Filled.Times,
                    BackgroundColour = overlayColourProvider.Background4,
                    Action = () => CloseAction?.Invoke(),
                },
            };

            shortcutSearch.Hide();

            categoryTabBar.SetItems(createCategoryTabButtons());
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();
            shortcutBindings = shortcutManager.BindingsChanged.GetBoundCopy();
            shortcutBindings.BindValueChanged(updateResetAllButton);
            updateResetAllButton();

            shortcutSearch.Current.BindValueChanged(term => applyShortcutSearch(term.NewValue));
            applyShortcutSearch(shortcutSearch.Current.Value);
        }

        protected override void Dispose(bool isDisposing)
        {
            if (isDisposing && shortcutBindings != null)
                shortcutBindings.UnbindEvents();

            base.Dispose(isDisposing);
        }

        private Drawable[] createShortcutRows()
        {
            var boundActions = shortcutManager.GetBindings()
                .Select(binding => (GlobalAction)binding.Action)
                .ToHashSet();

            var rows = new List<Drawable>();

            foreach (var (category, actions) in GlobalShortcutCategories.All)
            {
                GlobalAction[] categoryActions = actions.Where(boundActions.Contains).ToArray();

                if (categoryActions.Length == 0)
                    continue;

                var header = new SettingsSectionHeader
                {
                    Name = $"Keyboard Shortcuts - {category}",
                    Icon = getCategoryIcon(category),
                    Title = getCategoryTitle(category),
                    HorizontalPadding = 4,
                };

                categoryHeaders[category] = header;
                displayedCategories.Add(category);
                rows.Add(header);

                foreach (GlobalAction action in categoryActions)
                    rows.Add(new ShortcutRow(action, AXPlayerStrings.ShortcutDescription(action), shortcutManager));
            }

            visibleCategories.Clear();
            visibleCategories.AddRange(displayedCategories);

            return rows.ToArray();
        }

        private void applyShortcutSearch(string? query)
        {
            bool filtering = !string.IsNullOrWhiteSpace(query);
            bool anyMatch = SettingsSearchFilter.Apply(shortcutRowFlow.Children, query, localiseFilterTerm);

            visibleCategories.Clear();

            foreach (GlobalShortcutCategory category in displayedCategories)
            {
                if (categoryHeaders[category].CanBeShown.Value)
                    visibleCategories.Add(category);
            }

            categoryTabBar.SetItems(createCategoryTabButtons());
            categoryTabBar.Alpha = visibleCategories.Count > 0 ? 1 : 0;

            if (filtering && !anyMatch)
                noMatchingShortcutsText.FadeIn(150, Easing.OutQuint);
            else
                noMatchingShortcutsText.FadeOut(150, Easing.OutQuint);

            if (filtering)
                shortcutScroll.ScrollToStart(false);
        }

        private void toggleShortcutSearch()
        {
            shortcutSearchExpanded = !shortcutSearchExpanded;

            if (shortcutSearchExpanded)
            {
                searchButton.Icon = MaterialSymbols.Filled.Undo;
                //shortcutSearch.Show();
                shortcutSearch.FadeIn(150, Easing.OutQuint);
                shortcutSearch.TakeFocus();
                return;
            }

            searchButton.Icon = MaterialSymbols.Filled.Search;
            shortcutSearch.KillFocus();
            shortcutSearch.Current.Value = string.Empty;
            shortcutSearch.Hide();
        }

        private string localiseFilterTerm(LocalisableString term) => localisationManager?.GetLocalisedString(term).ToString() ?? term.ToString();

        private Drawable[] createCategoryTabButtons()
            => visibleCategories.Select(category => (Drawable)new AXPlayerSettingsTabBar.Button
            {
                Name = $"Keyboard Shortcuts Tab - {category}",
                Icon = getCategoryIcon(category),
                TooltipText = getCategoryTitle(category),
                ClickAction = _ => Schedule(() => scrollToCategory(category)),
            }).ToArray();

        private void scrollToCategory(GlobalShortcutCategory category)
        {
            if (visibleCategories.Contains(category) && categoryHeaders.TryGetValue(category, out SettingsSectionHeader? header))
                shortcutScroll.ScrollTo(header);
        }

        private static LocalisableString getCategoryTitle(GlobalShortcutCategory category) => category switch
        {
            GlobalShortcutCategory.General => AXPlayerStrings.General,
            GlobalShortcutCategory.UserInterface => AXPlayerStrings.UserInterface,
            GlobalShortcutCategory.Playback => AXPlayerStrings.ShortcutCategoryPlayback,
            GlobalShortcutCategory.PlaybackSpeed => AXPlayerStrings.PlaybackSpeedWithoutValue,
            GlobalShortcutCategory.SpeedPresets => AXPlayerStrings.PlaybackSpeedPresets,
            GlobalShortcutCategory.Volume => AXPlayerStrings.Volume,
            GlobalShortcutCategory.AudioEffects => AXPlayerStrings.AudioEffects,
            GlobalShortcutCategory.Video => AXPlayerStrings.Video,
            GlobalShortcutCategory.Playlists => AXPlayerStrings.Playlists,
            GlobalShortcutCategory.Application => AXPlayerStrings.ShortcutCategoryApplication,
            GlobalShortcutCategory.SponsorBlock => AXPlayerStrings.SponsorBlock,
            _ => throw new ArgumentOutOfRangeException(nameof(category), category, "No title is defined for the shortcut category."),
        };

        private static IconUsage getCategoryIcon(GlobalShortcutCategory category) => category switch
        {
            GlobalShortcutCategory.General => MaterialSymbols.Filled.Keyboard,
            GlobalShortcutCategory.UserInterface => MaterialSymbols.Filled.WindowMaximize,
            GlobalShortcutCategory.Playback => MaterialSymbols.Filled.Play,
            GlobalShortcutCategory.PlaybackSpeed => MaterialSymbols.Filled.TachometerAlt,
            GlobalShortcutCategory.SpeedPresets => MaterialSymbols.Filled.Star,
            GlobalShortcutCategory.Volume => MaterialSymbols.Filled.VolumeUp,
            GlobalShortcutCategory.AudioEffects => MaterialSymbols.Filled.SlidersH,
            GlobalShortcutCategory.Video => MaterialSymbols.Filled.Video,
            GlobalShortcutCategory.Playlists => MaterialSymbols.Filled.List,
            GlobalShortcutCategory.Application => MaterialSymbols.Filled.Cog,
            GlobalShortcutCategory.SponsorBlock => MaterialSymbols.Filled.FastForward,
            _ => throw new ArgumentOutOfRangeException(nameof(category), category, "No icon is defined for the shortcut category."),
        };

        private void updateResetAllButton() => resetAllButton.Enabled.Value = shortcutManager.HasCustomBindings;

        private void updateResetAllButton(ValueChangedEvent<string> _) => updateResetAllButton();

        private partial class ShortcutRow : CompositeDrawable, IFilterable
        {
            private readonly GlobalAction action;
            private readonly GlobalShortcutManager shortcutManager;
            private readonly IBindable<GlobalAction?> capturingAction;
            private readonly IBindable<bool> captureConflict;
            private readonly IBindable<string> shortcutBindings;
            private ProjectYomiTextFlowContainer captureMessage = null!;
            private RoundedButton changeButton = null!;
            private RoundedIconOnlyButton resetButton = null!;

            private bool matchingFilter = true;

            public IEnumerable<LocalisableString> FilterTerms => new[] { Description };

            public bool MatchingFilter
            {
                get => matchingFilter;
                set
                {
                    bool wasPresent = IsPresent;

                    matchingFilter = value;

                    if (IsPresent != wasPresent)
                        Invalidate(Invalidation.Presence);
                }
            }

            public bool FilteringActive { get; set; }

            public override bool IsPresent => base.IsPresent && MatchingFilter;

            public LocalisableString Description { get; }

            public ShortcutRow(GlobalAction action, LocalisableString description, GlobalShortcutManager shortcutManager)
            {
                this.action = action;
                Description = description;
                this.shortcutManager = shortcutManager;
                capturingAction = shortcutManager.CapturingAction.GetBoundCopy();
                captureConflict = shortcutManager.CaptureConflict.GetBoundCopy();
                shortcutBindings = shortcutManager.BindingsChanged.GetBoundCopy();
                RelativeSizeAxes = Axes.X;
                Height = 40;
                Masking = true;
                CornerRadius = PrismPlayerApp.UI_CORNER_RADIUS;

                InternalChildren = new Drawable[]
                {
                    new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                        Colour = Colour4.White.Opacity(0.04f),
                    },
                    new GridContainer
                    {
                        RelativeSizeAxes = Axes.Both,
                        ColumnDimensions = new[]
                        {
                            new Dimension(),
                            new Dimension(GridSizeMode.AutoSize),
                            new Dimension(GridSizeMode.AutoSize),
                        },
                        Padding = new MarginPadding { Horizontal = 12, Vertical = 5 },
                        Content = new []
                        {
                            new Drawable[]
                            {
                                new FillFlowContainer
                                {
                                    RelativeSizeAxes = Axes.Both,
                                    Anchor = Anchor.CentreLeft,
                                    Origin = Anchor.CentreLeft,
                                    Direction = FillDirection.Vertical,
                                    Children = new Drawable[]
                                    {
                                        new ProjectYomiTextFlowContainer(t => t.Font = PrismPlayerApp.DefaultFont.With(size: 16, weight: "SemiBold"))
                                        {
                                            RelativeSizeAxes = Axes.X,
                                            AutoSizeAxes = Axes.Y,
                                            Anchor = Anchor.CentreLeft,
                                            Origin = Anchor.CentreLeft,
                                            Text = description,
                                            Colour = Colour4.White,
                                            TextAnchor = Anchor.CentreLeft,
                                        },
                                        captureMessage = new ProjectYomiTextFlowContainer(t => t.Font = PrismPlayerApp.DefaultFont.With(size: 12))
                                        {
                                            RelativeSizeAxes = Axes.X,
                                            AutoSizeAxes = Axes.Y,
                                            Anchor = Anchor.CentreLeft,
                                            Origin = Anchor.CentreLeft,
                                            Colour = Colour4.Orange,
                                            TextAnchor = Anchor.CentreLeft,
                                        },
                                    },
                                },
                                new Container
                                {
                                    AutoSizeAxes = Axes.X,
                                    RelativeSizeAxes = Axes.Y,
                                    Margin = new MarginPadding { Right = 12 },
                                    Child = new HotkeyDisplay
                                    {
                                        Anchor = Anchor.Centre,
                                        Origin = Anchor.Centre,
                                        Hotkey = new Hotkey(action),
                                    },
                                },
                                new FillFlowContainer
                                {
                                    AutoSizeAxes = Axes.X,
                                    RelativeSizeAxes = Axes.Y,
                                    Anchor = Anchor.Centre,
                                    Origin = Anchor.Centre,
                                    Direction = FillDirection.Horizontal,
                                    Spacing = new Vector2(4),
                                    Children = new Drawable[]
                                    {
                                        changeButton = new RoundedButton
                                        {
                                            Size = new Vector2(150, 28),
                                            Text = AXPlayerStrings.ChangeShortcut,
                                            Anchor = Anchor.Centre,
                                            Origin = Anchor.Centre,
                                            Action = () => shortcutManager.BeginCapture(action),
                                        },
                                        resetButton = new RoundedIconOnlyButton(MaterialSymbols.Filled.Undo)
                                        {
                                            Size = new Vector2(28, 28),
                                            Anchor = Anchor.Centre,
                                            Origin = Anchor.Centre,
                                            Action = () => shortcutManager.ResetBinding(action),
                                        },
                                    },
                                },
                            },
                        }
                    },
                };
            }

            protected override void LoadComplete()
            {
                base.LoadComplete();
                capturingAction.BindValueChanged(updateState);
                captureConflict.BindValueChanged(updateState);
                shortcutBindings.BindValueChanged(updateState);
                updateState();
            }

            protected override void Dispose(bool isDisposing)
            {
                if (isDisposing)
                {
                    capturingAction.UnbindEvents();
                    captureConflict.UnbindEvents();
                    shortcutBindings.UnbindEvents();
                }

                base.Dispose(isDisposing);
            }

            private void updateState()
            {
                bool isCapturing = shortcutManager.CapturingAction.Value == action;
                changeButton.Text = isCapturing
                    ? AXPlayerStrings.PressShortcut
                    : AXPlayerStrings.ChangeShortcut;
                resetButton.Enabled.Value = shortcutManager.IsCustomized(action);
                captureMessage.Text = isCapturing && shortcutManager.CaptureConflict.Value
                    ? AXPlayerStrings.ShortcutAlreadyAssigned
                    : string.Empty;

                if (isCapturing && shortcutManager.CaptureConflict.Value)
                    captureMessage.Show();
                else
                    captureMessage.Hide();
            }

            private void updateState<T>(ValueChangedEvent<T> _) => updateState();
        }
    }
}
