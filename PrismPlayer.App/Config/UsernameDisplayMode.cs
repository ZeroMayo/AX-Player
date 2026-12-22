// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Localisation;
using PrismPlayer.App.Localisation;

namespace PrismPlayer.App.Config
{
    public enum UsernameDisplayMode
    {
        [LocalisableDescription(typeof(AXPlayerStrings), nameof(AXPlayerStrings.UsernameDisplayMode_DisplayName))]
        DisplayName,

        [LocalisableDescription(typeof(AXPlayerStrings), nameof(AXPlayerStrings.UsernameDisplayMode_Handle))]
        Handle,
    }
}
