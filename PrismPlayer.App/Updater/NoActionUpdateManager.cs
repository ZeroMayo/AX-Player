// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PrismPlayer.App.Online;
using osu.Framework;
using osu.Framework.Allocation;

namespace PrismPlayer.App.Updater
{
    /// <summary>
    /// An update manager that shows notifications if a newer release is detected.
    /// This is a case where updates are handled externally by a package manager or other means, so no action is performed on clicking the notification.
    /// </summary>
    public partial class NoActionUpdateManager : UpdateManager
    {
        private string version = string.Empty;

        [BackgroundDependencyLoader]
        private void load(PrismPlayerAppBase game)
        {
            version = game.Version;
        }

        [Resolved]
        private PrismPlayerAppBase game { get; set; } = null!;

        protected override async Task<bool> PerformUpdateCheck(CancellationToken cancellationToken)
        {
            try
            {
                AXPlayerJsonWebRequest<GitHubRelease[]> releasesRequest = new AXPlayerJsonWebRequest<GitHubRelease[]>("https://api.github.com/repos/ZeroMayo/Prism-Player/releases?per_page=10&page=1");
                await releasesRequest.PerformAsync(cancellationToken).ConfigureAwait(false);

                GitHubRelease[] releases = releasesRequest.ResponseObject;
                GitHubRelease? latest = releases.OrderByDescending(r => r.PublishedAt).FirstOrDefault(r => !r.Prerelease);

                if (latest == null)
                    return false;

                string latestTagName = latest.TagName;

                if (latestTagName != version)
                {
                    game.UpdateStatus.Value = UpdaterStatus.Updating;
                    game.UpdateInfo.Value = new AXPlayerUpdateInfo()
                    {
                        Version = latest.TagName,
                        UpdateFileSize = 0,
                        IsBetaVersion = latest.Prerelease,
                    };
                    return true;
                }
            }
            catch
            {
                // we shouldn't crash on a web failure. or any failure for the matter.
                return true;
            }

            return false;
        }
    }
}
