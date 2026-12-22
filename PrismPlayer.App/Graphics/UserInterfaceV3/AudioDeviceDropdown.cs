// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using PrismPlayer.App.Graphics.UserInterfaceV2;
using PrismPlayer.App.Localisation;
using osu.Framework.Localisation;

namespace PrismPlayer.App.Graphics.UserInterfaceV3
{
    public partial class AudioDeviceDropdown : FormDropdown<string>
    {
        protected override LocalisableString GenerateItemText(string item)
            => string.IsNullOrEmpty(item) ? AXPlayerStrings.Default : base.GenerateItemText(item);
    }
}
