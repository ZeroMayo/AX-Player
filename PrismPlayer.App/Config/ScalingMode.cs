// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using osu.Framework.Localisation;
using PrismPlayer.App.Localisation;

namespace PrismPlayer.App.Config
{
    public enum ScalingMode
    {
        [LocalisableDescription(typeof(AXPlayerStrings), nameof(AXPlayerStrings.ScalingOff))]
        Off,

        [LocalisableDescription(typeof(AXPlayerStrings), nameof(AXPlayerStrings.ScaleEverything))]
        Everything,

        [LocalisableDescription(typeof(AXPlayerStrings), nameof(AXPlayerStrings.ScaleVideo))]
        Video,
    }
}
