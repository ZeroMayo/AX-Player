// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Threading.Tasks;
using PrismPlayer.App;
using PrismPlayer.App.Extensions;
using PrismPlayer.App.Updater;
using PrismPlayer.App.Utils;
using PrismPlayer.App.Utils.VoiceSearch;
using PrismPlayer.Desktop.Windows.Updater;

namespace PrismPlayer.Desktop.Windows
{
    internal partial class PrismPlayerAppDesktopWindows : PrismPlayerApp
    {
        protected override UpdateManager CreateUpdateManager() => new VelopackUpdateManager();

        protected override IVoiceSearchService CreateVoiceSearchService() => new WindowsVoiceSearchService();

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

        public override MediaSession CreateMediaSession() => new WindowsMediaSessionHandler();
    }
}
