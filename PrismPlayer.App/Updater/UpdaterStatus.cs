// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Text;

namespace PrismPlayer.App.Updater
{
    public enum UpdaterStatus
    {
        NoUpdates,
        Checking,
        Updating,
        RestartRequired,
        Error,
    }
}
