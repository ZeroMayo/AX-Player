// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Threading;
using System.Threading.Tasks;
using PrismPlayer.App;
using PrismPlayer.App.Graphics;
using PrismPlayer.App.Graphics.Containers;
using PrismPlayer.App.Localisation;
using PrismPlayer.App.Overlays;
using PrismPlayer.App.Updater;
using osu.Framework.Allocation;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Logging;
using osu.Framework.Threading;
using osuTK.Graphics;
using Velopack;
using Velopack.Sources;
using UpdateManager = PrismPlayer.App.Updater.UpdateManager;

namespace PrismPlayer.Desktop.Windows.Updater
{
    public partial class VelopackUpdateManager : UpdateManager
    {
        [Resolved]
        private PrismPlayerAppBase game { get; set; } = null!;

        [Resolved]
        private PushNotificationOverlay pushNotificationOverlay { get; set; } = null!;

#nullable enable
        private ScheduledDelegate? scheduledBackgroundCheck;
#nullable disable

        private void scheduleNextUpdateCheck()
        {
            scheduledBackgroundCheck?.Cancel();
            scheduledBackgroundCheck = Scheduler.AddDelayed(() =>
            {
                log("Running scheduled background update check...");
                CheckForUpdate();
            }, 60000 * 30);
        }

#nullable enable
        protected override async Task<bool> PerformUpdateCheck(CancellationToken cancellationToken)
        {
            scheduledBackgroundCheck?.Cancel();

            try
            {
                IUpdateSource updateSource = new GithubSource(@"https://github.com/ZeroMayo/Prism-Player", null, ReleaseStream.Value == App.Config.ReleaseStream.Beta);
                Velopack.UpdateManager updateManager = new Velopack.UpdateManager(updateSource, new UpdateOptions
                {
                    AllowVersionDowngrade = true,
                });

                UpdateInfo? update = await updateManager.CheckForUpdatesAsync().ConfigureAwait(false);

                if (cancellationToken.IsCancellationRequested)
                {
                    log("Update check cancelled");
                    scheduleNextUpdateCheck();
                    game.UpdateStatus.Value = UpdaterStatus.NoUpdates;
                    return true;
                }

                if (update == null)
                {
                    // No update is available.
                    log("No update found");
                    scheduleNextUpdateCheck();
                    game.UpdateStatus.Value = UpdaterStatus.NoUpdates;
                    return false;
                }

                // Download update in the background while notifying awaiters of the update being available.
                log($"New update available: {update.TargetFullRelease.Version}");
                downloadUpdate(updateManager, update, cancellationToken);
                return true;
            }
            catch (Exception e)
            {
                log($"Update check failed with error ({e.Message})");

                // we shouldn't crash on a web failure. or any failure for the matter.
                scheduleNextUpdateCheck();
                return true;
            }
        }
#nullable disable

        private void downloadUpdate(Velopack.UpdateManager updateManager, UpdateInfo update, CancellationToken cancellationToken) => Task.Run(async () =>
        {
            log($"Beginning download of update {update.TargetFullRelease.Version}...");
            game.UpdateButtonEnabled.Value = false;
            game.UpdateStatus.Value = UpdaterStatus.Updating;

            game.UpdateInfo.Value = new AXPlayerUpdateInfo()
            {
                Version = update.TargetFullRelease.Version.ToNormalizedString(),
                UpdateFileSize = update.TargetFullRelease.Size,
                IsBetaVersion = update.TargetFullRelease.Version.IsPrerelease,
            };

            try
            {
                await updateManager.DownloadUpdatesAsync(update, p =>
                {
                    game.UpdateManagerVersionText.Value = AXPlayerStrings.DownloadingUpdate($"{p}");
                    game.UpdateButtonEnabled.Value = false;
                }, cancellationToken).ConfigureAwait(false);
                game.UpdateStatus.Value = UpdaterStatus.RestartRequired;
                game.UpdateManagerVersionText.Value = AXPlayerStrings.RestartRequired;
                Schedule(() =>
                {
                    pushNotificationOverlay.Push(new PushNotificationContainer(MaterialSymbols.Filled.Sync, Color4.Green, AXPlayerStrings.RestartRequired, AXPlayerStrings.Updates)
                    {
                        Action = () => restartToApplyUpdate(updateManager, update),
                    });
                });
                game.AfterExitAction = () =>
                {
                    updateManager.WaitExitThenApplyUpdates(update.TargetFullRelease, restart: false);
                };
                game.RestartRequired.Value = true;
                game.RestartAction = () => restartToApplyUpdate(updateManager, update);
                game.UpdateButtonEnabled.Value = true;
            }
            catch (Exception e)
            {
                // In the case of an error, a separate notification will be displayed.
                game.UpdateManagerVersionText.Value = AXPlayerStrings.UpdateFailed;
                game.UpdateStatus.Value = UpdaterStatus.Error;
                Schedule(() =>
                {
                    pushNotificationOverlay.Push(new PushNotificationContainer(MaterialSymbols.Filled.Sync, Color4.Red, AXPlayerStrings.UpdateFailed, AXPlayerStrings.Updates));
                });
                game.UpdateButtonEnabled.Value = true;
                Logger.Error(e, @"Update failed!");
            }

            return true;
        }, cancellationToken);

        private void restartToApplyUpdate(Velopack.UpdateManager updateManager, UpdateInfo update) => Task.Run(() =>
        {
            updateManager.WaitExitThenApplyUpdates(update.TargetFullRelease);
            Schedule(() => game.AttemptExit());
        });

        private static void log(string text) => Logger.Log($"VelopackUpdateManager: {text}");
    }
}
