// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Threading.Tasks;
using PrismPlayer.App;
using PrismPlayer.App.Extensions;
using PrismPlayer.App.Updater;
using PrismPlayer.App.Utils;
using PrismPlayer.Desktop.Updater;
using osu.Framework;

namespace PrismPlayer.Desktop
{
    internal partial class PrismPlayerAppDesktop : PrismPlayerApp
    {
        protected override UpdateManager CreateUpdateManager() => new VelopackUpdateManager();

        private TrayIconManager trayIconManager;

        public override bool RestartAppWhenExited()
        {
            Task.Run(() => Velopack.UpdateExe.Start(waitPid: (uint)Environment.ProcessId)).FireAndForget();
            return true;
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();
            LoadComponentAsync(trayIconManager = new TrayIconManager(), Add);
        }

        public override void RequestHideToTrayIcon()
        {
            base.RequestHideToTrayIcon();
            trayIconManager.HideToTrayIcon();
        }

        public override MediaSession CreateMediaSession()
        {
            if (RuntimeInfo.OS == RuntimeInfo.Platform.Linux)
                return new LinuxMediaSessionHandler();

            return new MediaSession();
        }
    }
}
