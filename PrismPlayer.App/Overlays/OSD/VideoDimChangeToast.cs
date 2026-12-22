// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using PrismPlayer.App.Extensions;
using PrismPlayer.App.Localisation;

namespace PrismPlayer.App.Overlays.OSD
{
    public partial class VideoDimChangeToast : Toast
    {
        public VideoDimChangeToast(double newValue)
            : base(AXPlayerStrings.VideoDimLevel, newValue.ToStandardFormattedString(5, true))
        {
        }
    }
}
