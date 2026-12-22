// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using PrismPlayer.App.Updater;
using Newtonsoft.Json;
using NUnit.Framework;

namespace PrismPlayer.App.Tests.Visual.Updater
{
    [TestFixture]
    public class TestGitHubAsset
    {
        [Test]
        public void DeserializesDownloadSize()
        {
            GitHubAsset asset = JsonConvert.DeserializeObject<GitHubAsset>("""
                                {
                                  "name": "AXPlayer.apk",
                                  "browser_download_url": "https://example.com/AXPlayer.apk",
                                  "size": 123456
                                }
                                """)!;

            Assert.That(asset.Size, Is.EqualTo(123456));
            Assert.That(asset.Name, Is.EqualTo("AXPlayer.apk"));
        }
    }
}
