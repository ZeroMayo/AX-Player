// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Provider;
using PrismPlayer.App;
using PrismPlayer.App.Localisation;
using PrismPlayer.App.Online;
using PrismPlayer.App.Updater;
using osu.Framework.Allocation;
using osu.Framework.Logging;
using Uri = Android.Net.Uri;

namespace PrismPlayer.Android.Updater
{
    internal partial class AndroidUpdateManager : UpdateManager
    {
        private static readonly HttpClient httpClient = new HttpClient();

        private readonly MainActivity activity;
        private readonly PackageInfo packageInfo;
        private string? downloadedApkPath;

        public AndroidUpdateManager(MainActivity activity, PackageInfo packageInfo)
        {
            this.activity = activity;
            this.packageInfo = packageInfo;
        }

        [Resolved]
        private PrismPlayerAppBase game { get; set; } = null!;

        protected override async Task<bool> PerformUpdateCheck(CancellationToken cancellationToken)
        {
            try
            {
                AXPlayerJsonWebRequest<GitHubRelease[]> request = new AXPlayerJsonWebRequest<GitHubRelease[]>("https://api.github.com/repos/ZeroMayo/Prism-Player/releases?per_page=20&page=1");
                await request.PerformAsync(cancellationToken).ConfigureAwait(false);

                GitHubRelease? release = request.ResponseObject
                                                 .Where(r => r.Prerelease == (ReleaseStream.Value == PrismPlayer.App.Config.ReleaseStream.Beta))
                                                 .OrderByDescending(r => r.PublishedAt)
                                                 .FirstOrDefault(r => r.Assets?.Any(a => a.Name.EndsWith(".apk", StringComparison.OrdinalIgnoreCase)) == true);

                if (release == null || string.Equals(normalizeVersion(release.TagName), normalizeVersion(packageInfo.VersionName), StringComparison.OrdinalIgnoreCase))
                {
                    game.UpdateStatus.Value = UpdaterStatus.NoUpdates;
                    return false;
                }

                GitHubAsset apk = release.Assets!.First(a => a.Name.EndsWith(".apk", StringComparison.OrdinalIgnoreCase));
                game.UpdateInfo.Value = new AXPlayerUpdateInfo
                {
                    Version = release.TagName,
                    UpdateFileSize = apk.Size,
                    IsBetaVersion = release.Prerelease,
                };
                game.UpdateStatus.Value = UpdaterStatus.Updating;
                game.UpdateButtonEnabled.Value = false;

                downloadedApkPath = await downloadApk(apk, cancellationToken).ConfigureAwait(false);
                game.RestartAction = installDownloadedApk;
                game.UpdateManagerVersionText.Value = AXPlayerStrings.RestartRequired;
                game.UpdateStatus.Value = UpdaterStatus.RestartRequired;
                game.UpdateButtonEnabled.Value = true;
                return true;
            }
            catch (System.OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                game.UpdateStatus.Value = UpdaterStatus.NoUpdates;
                return false;
            }
            catch (Exception e)
            {
                Logger.Error(e, "Android update check failed.");
                game.UpdateManagerVersionText.Value = AXPlayerStrings.UpdateFailed;
                game.UpdateStatus.Value = UpdaterStatus.Error;
                game.UpdateButtonEnabled.Value = true;
                return true;
            }
        }

        private static string normalizeVersion(string? version) => (version ?? string.Empty).Trim().TrimStart('v', 'V');

        private static async Task<string> downloadApk(GitHubAsset apk, CancellationToken cancellationToken)
        {
            string path = Path.Combine(Application.Context.CacheDir!.AbsolutePath, "prismplayer-update.apk");
            using HttpResponseMessage response = await httpClient.GetAsync(apk.BrowserDownloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            await using Stream source = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            await using FileStream destination = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true);
            await source.CopyToAsync(destination, cancellationToken).ConfigureAwait(false);
            return path;
        }

        private void installDownloadedApk()
        {
            string? path = downloadedApkPath;
            if (path == null || !File.Exists(path))
                return;

            if (Build.VERSION.SdkInt >= BuildVersionCodes.O && !activity.PackageManager!.CanRequestPackageInstalls())
            {
                Intent settings = new Intent(Settings.ActionManageUnknownAppSources, Uri.Parse($"package:{activity.PackageName}"));
                settings.AddFlags(ActivityFlags.NewTask);
                activity.StartActivity(settings);
                return;
            }

            try
            {
                game.UpdateButtonEnabled.Value = false;
                PackageInstaller installer = activity.PackageManager!.PackageInstaller!;
                PackageInstaller.SessionParams parameters = new PackageInstaller.SessionParams(PackageInstallMode.FullInstall);
                parameters.SetAppPackageName(activity.PackageName);
                int sessionId = installer.CreateSession(parameters);

                using PackageInstaller.Session session = installer.OpenSession(sessionId)!;
                using (FileStream apk = File.OpenRead(path))
                using (Stream output = session.OpenWrite("prismplayer.apk", 0, apk.Length))
                {
                    apk.CopyTo(output);
                    session.Fsync(output);
                }

                Intent callbackIntent = new Intent(activity, typeof(UpdateInstallReceiver));
                callbackIntent.SetAction(UpdateInstallReceiver.Action);
                PendingIntentFlags callbackFlags = PendingIntentFlags.UpdateCurrent;
                if (Build.VERSION.SdkInt >= BuildVersionCodes.S)
                    callbackFlags |= PendingIntentFlags.Mutable;

                PendingIntent callback = PendingIntent.GetBroadcast(activity, sessionId, callbackIntent, callbackFlags)!;
                session.Commit(callback.IntentSender);
            }
            catch (Exception e)
            {
                Logger.Error(e, "Could not start Android package installation.");
                game.UpdateManagerVersionText.Value = AXPlayerStrings.UpdateFailed;
                game.UpdateStatus.Value = UpdaterStatus.Error;
                game.UpdateButtonEnabled.Value = true;
            }
        }
    }

    [BroadcastReceiver(Enabled = true, Exported = false)]
    internal sealed class UpdateInstallReceiver : BroadcastReceiver
    {
        public const string Action = "io.zeromayo.axplayer.UPDATE_INSTALL";

        public override void OnReceive(Context? context, Intent? intent)
        {
            if (intent?.GetIntExtra(PackageInstaller.ExtraStatus, int.MinValue) != -1)
                return;

            Intent? confirmation = intent.GetParcelableExtra(Intent.ExtraIntent) as Intent;
            if (confirmation == null || context == null)
                return;

            confirmation.AddFlags(ActivityFlags.NewTask);
            context.StartActivity(confirmation);
        }
    }
}
