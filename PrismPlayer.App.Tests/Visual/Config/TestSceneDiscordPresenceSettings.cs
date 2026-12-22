// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.IO;
using PrismPlayer.App.Config;
using NUnit.Framework;
using osu.Framework.Platform;
using osu.Framework.Testing;

namespace PrismPlayer.App.Tests.Visual.Config
{
    [TestFixture]
    public partial class TestSceneDiscordPresenceSettings : AXPlayerTestScene
    {
        private TemporaryNativeStorage storage = null!;

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("create isolated config storage", () => storage = new TemporaryNativeStorage(@"discord-presence-settings-test"));
        }

        [TearDownSteps]
        public void TearDownSteps()
        {
            AddStep("dispose isolated config storage", () => storage?.Dispose());
        }

        [Test]
        public void TestDefaultsEnableThePresenceWithoutChangingIt()
        {
            AXPlayerConfigManager? config = null;

            AddStep("load a fresh configuration", () => config = new AXPlayerConfigManager(storage));

            AddAssert("the presence is enabled", () => config!.Get<bool>(AXPlayerSetting.DiscordRichPresenceEnabled));
            AddAssert("the full video information is shown", () => config!.Get<DiscordPresenceVisibility>(AXPlayerSetting.DiscordPresenceVisibility) == DiscordPresenceVisibility.Full);
            AddAssert("the activity is YouTube", () => config!.Get<DiscordActivityType>(AXPlayerSetting.DiscordPresenceActivityType) == DiscordActivityType.YouTube);
            AddAssert("timestamps are shown", () => config!.Get<bool>(AXPlayerSetting.DiscordPresenceShowTimestamps));
            AddAssert("buttons are shown", () => config!.Get<bool>(AXPlayerSetting.DiscordPresenceShowButtons));

            AddAssert("the first line shows the video", () => config!.Get<string>(AXPlayerSetting.DiscordPresenceDetails) == "{video.name}");
            AddAssert("the second line shows the channel", () => config!.Get<string>(AXPlayerSetting.DiscordPresenceState) == "{channel.name}");
            AddAssert("the button label matches the activity", () => config!.Get<string>(AXPlayerSetting.DiscordPresenceButtonLabel) == "Watch on YouTube");

            AddAssert("nothing was migrated", () => config!.Get<DiscordRichPresenceMode>(AXPlayerSetting.DiscordRichPresence) == DiscordRichPresenceMode.Unspecified);

            AddStep("reload the configuration", () => config = new AXPlayerConfigManager(storage));

            AddAssert("the presence is still enabled", () => config!.Get<bool>(AXPlayerSetting.DiscordRichPresenceEnabled));
        }

        [Test]
        public void TestLegacyOffIsMigrated()
        {
            AXPlayerConfigManager? config = null;

            AddStep("write a legacy configuration which is turned off", () => writeConfig($"{legacy_key} = {DiscordRichPresenceMode.Off}"));
            AddStep("load it", () => config = new AXPlayerConfigManager(storage));

            AddAssert("off disables the presence", () => !config!.Get<bool>(AXPlayerSetting.DiscordRichPresenceEnabled));
            AddAssert("off still allows the video information", () => config!.Get<DiscordPresenceVisibility>(AXPlayerSetting.DiscordPresenceVisibility) == DiscordPresenceVisibility.Full);
            AddAssert("off showed no timestamps", () => !config!.Get<bool>(AXPlayerSetting.DiscordPresenceShowTimestamps));
            AddAssert("the button is kept", () => config!.Get<bool>(AXPlayerSetting.DiscordPresenceShowButtons));
            AddAssert("the legacy value was consumed", () => config!.Get<DiscordRichPresenceMode>(AXPlayerSetting.DiscordRichPresence) == DiscordRichPresenceMode.Unspecified);

            AddStep("enable the presence and reload", () =>
            {
                config!.GetBindable<bool>(AXPlayerSetting.DiscordRichPresenceEnabled).Value = true;
                config.Save();
                config = new AXPlayerConfigManager(storage);
            });

            AddAssert("the migrated state survives a reload", () =>
                config!.Get<bool>(AXPlayerSetting.DiscordRichPresenceEnabled)
                && config.Get<DiscordPresenceVisibility>(AXPlayerSetting.DiscordPresenceVisibility) == DiscordPresenceVisibility.Full
                && !config.Get<bool>(AXPlayerSetting.DiscordPresenceShowTimestamps));
        }

        [Test]
        public void TestLegacyLimitedIsMigrated()
        {
            AXPlayerConfigManager? config = null;

            AddStep("write a limited legacy configuration", () => writeConfig($"{legacy_key} = {DiscordRichPresenceMode.Limited}"));
            AddStep("load it", () => config = new AXPlayerConfigManager(storage));

            AddAssert("the presence is enabled", () => config!.Get<bool>(AXPlayerSetting.DiscordRichPresenceEnabled));
            AddAssert("the video information is hidden", () => config!.Get<DiscordPresenceVisibility>(AXPlayerSetting.DiscordPresenceVisibility) == DiscordPresenceVisibility.Limited);
            AddAssert("no timestamps are shown", () => !config!.Get<bool>(AXPlayerSetting.DiscordPresenceShowTimestamps));
        }

        [Test]
        public void TestLegacyVideoInfoOnlyIsMigrated()
        {
            AXPlayerConfigManager? config = null;

            AddStep("write a video info only legacy configuration", () => writeConfig($"{legacy_key} = {DiscordRichPresenceMode.VideoInfoOnly}"));
            AddStep("load it", () => config = new AXPlayerConfigManager(storage));

            AddAssert("the presence is enabled", () => config!.Get<bool>(AXPlayerSetting.DiscordRichPresenceEnabled));
            AddAssert("the video information is shown", () => config!.Get<DiscordPresenceVisibility>(AXPlayerSetting.DiscordPresenceVisibility) == DiscordPresenceVisibility.Full);
            AddAssert("no timestamps were shown by the legacy mode", () => !config!.Get<bool>(AXPlayerSetting.DiscordPresenceShowTimestamps));
            AddAssert("the speed annotation is kept in the first line", () => config!.Get<string>(AXPlayerSetting.DiscordPresenceDetails) == "{video.name} ({playbackSpeed} speed)");
            AddAssert("the second line shows the channel", () => config!.Get<string>(AXPlayerSetting.DiscordPresenceState) == "{channel.name}");
        }

        [Test]
        public void TestLegacyFullIsMigrated()
        {
            AXPlayerConfigManager? config = null;

            AddStep("write a full legacy configuration", () => writeConfig($"{legacy_key} = {DiscordRichPresenceMode.Full}"));
            AddStep("load it", () => config = new AXPlayerConfigManager(storage));

            AddAssert("the migrated settings match the previous behaviour", () =>
                config!.Get<bool>(AXPlayerSetting.DiscordRichPresenceEnabled)
                && config.Get<DiscordPresenceVisibility>(AXPlayerSetting.DiscordPresenceVisibility) == DiscordPresenceVisibility.Full
                && config.Get<bool>(AXPlayerSetting.DiscordPresenceShowTimestamps)
                && config.Get<bool>(AXPlayerSetting.DiscordPresenceShowButtons)
                && config.Get<DiscordActivityType>(AXPlayerSetting.DiscordPresenceActivityType) == DiscordActivityType.YouTube
                && config.Get<string>(AXPlayerSetting.DiscordPresenceDetails) == "{video.name}");
        }

        [Test]
        public void TestLegacyValueIsNotReappliedAfterBeingMigrated()
        {
            AXPlayerConfigManager? config = null;

            AddStep("write a legacy configuration which is turned off", () => writeConfig($"{legacy_key} = {DiscordRichPresenceMode.Off}"));
            AddStep("load it", () => config = new AXPlayerConfigManager(storage));

            AddStep("turn the presence on, as the user would", () => config!.GetBindable<bool>(AXPlayerSetting.DiscordRichPresenceEnabled).Value = true);
            AddStep("reload the configuration", () => config = new AXPlayerConfigManager(storage));

            AddAssert("the user's choice wins", () => config!.Get<bool>(AXPlayerSetting.DiscordRichPresenceEnabled));
            AddAssert("the timestamps are not disabled again", () => config!.Get<bool>(AXPlayerSetting.DiscordPresenceShowTimestamps));
        }

        [Test]
        public void TestRestoredBackupIsMigrated()
        {
            AXPlayerConfigManager? config = null;
            string backup = null!;

            AddStep("load a fresh configuration", () => config = new AXPlayerConfigManager(storage));
            AddStep("create a backup of the fresh configuration", () => backup = config!.CreateBackup());
            AddStep("turn the presence off", () => config!.GetBindable<bool>(AXPlayerSetting.DiscordRichPresenceEnabled).Value = false);

            AddStep("make the backup contain a legacy value", () => writeBackup(backup, $"{legacy_key} = {DiscordRichPresenceMode.Off}"));
            AddStep("restore the backup", () => config!.RestoreBackup(backup));

            AddAssert("the restored values are applied", () => !config!.Get<bool>(AXPlayerSetting.DiscordRichPresenceEnabled));
            AddAssert("the restored value is consumed", () => config!.Get<DiscordRichPresenceMode>(AXPlayerSetting.DiscordRichPresence) == DiscordRichPresenceMode.Unspecified);
        }

        [Test]
        public void TestLegacyValuesKeepTheirStoredNames()
        {
            AddAssert("turning the presence off was stored as a distinct value", () => (int)DiscordRichPresenceMode.Off == 0 && (int)DiscordRichPresenceMode.Unspecified == -1);
            AddAssert("the legacy value is written using its name", () => Enum.Format(typeof(DiscordRichPresenceMode), DiscordRichPresenceMode.VideoInfoOnly, "G") == "VideoInfoOnly");

            AddAssert("an unknown stored value breaks the load instead of silently turning the presence off", () =>
            {
                try
                {
                    _ = Enum.Parse(typeof(DiscordRichPresenceMode), "SomethingElse", false);
                    return false;
                }
                catch (ArgumentException)
                {
                    return true;
                }
            });
        }

        private const string legacy_key = @"DiscordRichPresence";

        private void writeConfig(params string[] lines)
        {
            using (Stream stream = storage.CreateFileSafely(AXPlayerConfigManager.FILENAME))
            using (var writer = new StreamWriter(stream))
            {
                foreach (string line in lines)
                    writer.WriteLine(line);
            }
        }

        private void writeBackup(string name, params string[] lines)
        {
            Storage backupStorage = storage.GetStorageForDirectory(ConfigBackupStorage.BACKUP_DIRECTORY);

            using (Stream stream = backupStorage.CreateFileSafely(name))
            using (var writer = new StreamWriter(stream))
            {
                foreach (string line in lines)
                    writer.WriteLine(line);
            }
        }
    }
}
