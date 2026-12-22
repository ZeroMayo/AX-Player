// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using System;
using PrismPlayer.App.Audio.CustomMix;
using PrismPlayer.App.Graphics.Sprites;
using PrismPlayer.App.Localisation;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osuTK;

namespace PrismPlayer.App.Graphics.UserInterfaceV2
{
    /// <summary>
    /// A single effect of a track of a custom mix transition, with the curve that shapes it.
    /// </summary>
    public partial class CustomMixEffectPanel : Container
    {
        private readonly CustomMixEffectType effect;
        private readonly CustomMixCurve curve;

        private CustomMixCurveDisplay curveDisplay;

        private readonly Bindable<bool> enabled = new Bindable<bool>();

        private Box background;

        /// <summary>
        /// Invoked when the curve or the toggle of the effect changed, so the preview redraws its curves.
        /// </summary>
        public Action CurveChanged;

        public CustomMixEffectPanel(CustomMixEffectType effect, CustomMixCurve curve, bool removable, Action removeAction)
        {
            this.effect = effect;
            this.curve = curve;

            RelativeSizeAxes = Axes.X;
            AutoSizeAxes = Axes.Y;

            FillFlowContainer content = new FillFlowContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Spacing = new Vector2(0, 4),
                Padding = new MarginPadding { Bottom = 6 },
                Children = new Drawable[]
                {
                    createHeader(),
                    new Container
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Padding = new MarginPadding { Horizontal = 22 },
                        Child = curveDisplay = new CustomMixCurveDisplay
                        {
                            Curve = curve,
                        },
                    },
                    new Container
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Padding = new MarginPadding { Horizontal = 22 },
                        Child = new ProjectYomiSpriteText
                        {
                            Text = AXPlayerStrings.CustomMixCurveHint,
                            Font = PrismPlayerApp.DefaultFont.With(size: 12),
                            Alpha = 0.7f,
                        },
                    },
                },
            };

            if (removable)
            {
                content.Add(new Container
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Padding = new MarginPadding { Horizontal = 22, Top = 4 },
                    Child = new RoundedButton
                    {
                        RelativeSizeAxes = Axes.X,
                        Height = 36,
                        Text = AXPlayerStrings.CustomMixRemoveEffect,
                        Action = removeAction,
                    },
                });
            }

            Child = new Container
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Masking = true,
                CornerRadius = 6,
                Children = new Drawable[]
                {
                    background = new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                    },
                    content,
                },
            };

            enabled.Value = curve.Enabled;
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colourProvider)
        {
            background.Colour = colourProvider.Background5;
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            if (curveDisplay != null)
                curveDisplay.ValueChanged = () => CurveChanged?.Invoke();

            if (effect == CustomMixEffectType.Volume)
                return;

            enabled.BindValueChanged(value =>
            {
                curve.Enabled = value.NewValue;
                CurveChanged?.Invoke();
            });
        }

        private Drawable createHeader()
        {
            if (effect == CustomMixEffectType.Volume)
            {
                // The volume curve of a track is the one effect that can never be removed, so it carries no toggle.
                curve.Enabled = true;

                return new Container
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Padding = new MarginPadding { Horizontal = 30, Top = 12, Bottom = 4 },
                    Child = new ProjectYomiSpriteText
                    {
                        Text = GetEffectName(effect),
                        Font = PrismPlayerApp.DefaultFont.With(size: 16, weight: "Bold"),
                    },
                };
            }

            return new SettingsItemV2(new FormCheckBox
            {
                Caption = GetEffectName(effect),
                Icon = GetEffectIcon(effect),
                Current = enabled,
                CornerType = FormControlCornerType.None,
            });
        }

        /// <summary>
        /// The name of the given effect.
        /// </summary>
        public static LocalisableString GetEffectName(CustomMixEffectType effect) => effect switch
        {
            CustomMixEffectType.Volume => AXPlayerStrings.CustomMixEffectVolume,
            CustomMixEffectType.LowPass => AXPlayerStrings.CustomMixEffectLowPass,
            CustomMixEffectType.HighPass => AXPlayerStrings.CustomMixEffectHighPass,
            CustomMixEffectType.Reverb => AXPlayerStrings.CustomMixEffectReverb,
            CustomMixEffectType.BassCutoff => AXPlayerStrings.CustomMixEffectBassCutoff,
            _ => AXPlayerStrings.CustomMixEffects,
        };

        private static IconUsage GetEffectIcon(CustomMixEffectType effect) => effect switch
        {
            CustomMixEffectType.Volume => MaterialSymbols.Filled.VolumeUp,
            CustomMixEffectType.LowPass => MaterialSymbols.Filled.Wind,
            CustomMixEffectType.HighPass => MaterialSymbols.Filled.Bolt,
            CustomMixEffectType.Reverb => MaterialSymbols.Filled.Sync,
            CustomMixEffectType.BassCutoff => MaterialSymbols.Filled.RulerHorizontal,
            _ => MaterialSymbols.Filled.SlidersH,
        };
    }
}
