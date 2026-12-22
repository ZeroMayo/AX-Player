// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using PrismPlayer.App.Config;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics.Containers;
using osuTK;

namespace PrismPlayer.App.Graphics.Containers
{
    public partial class AXPlayerBackdropBlurContainer : BackdropBlurContainer
    {
        public new Vector2 BlurAmount { get => blurAmount; set => blurAmount = value; }

        private Vector2 blurAmount;

        private Bindable<bool> advancedBlurEnabled;

        public AXPlayerBackdropBlurContainer()
        {
            BlurSigma = blurAmount;
            BackdropTintStrength = 0;
        }

        [BackgroundDependencyLoader]
        private void load(AXPlayerConfigManager config)
        {
            advancedBlurEnabled = config.GetBindable<bool>(AXPlayerSetting.AdvancedBlurEnabled);

            advancedBlurEnabled.BindValueChanged(enabled =>
            {
                if (enabled.NewValue)
                    BlurSigma = blurAmount;
                else
                    BlurSigma = Vector2.Zero;
            }, true);
        }
    }
}
