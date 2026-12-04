// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using osu.Framework.Configuration;
using osu.Framework.Platform;
using AXPlayer.App.Audio;

namespace AXPlayer.App.Config
{
    /// <summary>
    /// Every setting stored by <see cref="SmartMixConfigManager"/>.
    /// </summary>
    public enum SmartMixSetting
    {
        /// <summary>
        /// The per-video Smart Mix profiles, encoded as JSON.
        /// </summary>
        Profiles,
    }

    /// <summary>
    /// Stores the Smart Mix profile of every video. A profile only exists for videos that were edited,
    /// so a neutral profile is never persisted.
    /// </summary>
    public class SmartMixConfigManager : IniConfigManager<SmartMixSetting>
    {
        internal const string FILENAME = @"smart_mix.ini";

        private const int MAX_PROFILE_COUNT = 10000;

        protected override string Filename => FILENAME;

        private readonly Storage storage;

        private string cachedEncoded = string.Empty;
        private Dictionary<string, SmartMixProfile> cachedProfiles = new Dictionary<string, SmartMixProfile>(StringComparer.Ordinal);

        public SmartMixConfigManager(Storage storage, IDictionary<SmartMixSetting, object> defaultOverrides = null)
            : base(storage, defaultOverrides)
        {
            this.storage = storage;
        }

        protected override void InitialiseDefaults()
        {
            SetDefault(SmartMixSetting.Profiles, string.Empty);
        }

        /// <summary>
        /// Returns the profile of the given video. Videos without an explicit profile are neutral.
        /// </summary>
        public SmartMixProfile GetProfile(string videoId)
        {
            if (string.IsNullOrEmpty(videoId))
                return SmartMixProfile.Neutral;

            return getProfiles().TryGetValue(videoId, out SmartMixProfile profile) ? profile : SmartMixProfile.Neutral;
        }

        /// <summary>
        /// Whether the given video has an explicit, non neutral profile.
        /// </summary>
        public bool HasProfile(string videoId) => !GetProfile(videoId).IsNeutral;

        /// <summary>
        /// Stores the profile of the given video. A neutral profile removes the entry instead.
        /// </summary>
        public void SetProfile(string videoId, SmartMixProfile profile)
        {
            if (string.IsNullOrEmpty(videoId))
                return;

            SmartMixProfile normalised = profile.Normalised;
            Dictionary<string, SmartMixProfile> profiles = getProfiles();

            if (normalised.IsNeutral)
            {
                if (!profiles.Remove(videoId))
                    return;
            }
            else
            {
                bool isNewEntry = !profiles.ContainsKey(videoId);

                if (isNewEntry && profiles.Count >= MAX_PROFILE_COUNT)
                    throw new InvalidOperationException($@"At most {MAX_PROFILE_COUNT} Smart Mix profiles can be stored.");

                profiles[videoId] = normalised;
            }

            storeProfiles(profiles);
        }

        /// <summary>
        /// Removes the profile of the given video.
        /// </summary>
        public void RemoveProfile(string videoId) => SetProfile(videoId, SmartMixProfile.Neutral);

        /// <summary>
        /// Returns every video id that has a non neutral profile, in storage order.
        /// </summary>
        public IReadOnlyList<string> GetVideoIdsWithProfiles() => new List<string>(getProfiles().Keys);

        /// <summary>
        /// Saves the current configuration and stores a timestamped copy of <c>smart_mix.ini</c>
        /// in the backups directory.
        /// </summary>
        /// <returns>The name of the created backup.</returns>
        public string CreateBackup()
        {
            Save();
            return ConfigBackupStorage.Create(storage, FILENAME);
        }

        /// <summary>
        /// Returns every backup of <c>smart_mix.ini</c>, newest first.
        /// </summary>
        public IReadOnlyList<string> GetBackups() => ConfigBackupStorage.GetAll(storage, FILENAME);

        /// <summary>
        /// Restores a previously created backup and reloads every stored profile from it.
        /// The current configuration is saved and backed up first, so a restore can be undone.
        /// </summary>
        /// <returns><c>true</c> if the backup existed and was restored.</returns>
        public bool RestoreBackup(string backupFilename)
        {
            byte[]? contents = ConfigBackupStorage.Read(storage, FILENAME, backupFilename);

            if (contents == null)
                return false;

            Save();
            ConfigBackupStorage.Create(storage, FILENAME);
            ConfigBackupStorage.Write(storage, FILENAME, contents);
            Load();
            cachedEncoded = string.Empty;
            return true;
        }

        private Dictionary<string, SmartMixProfile> getProfiles()
        {
            string encoded = GetBindable<string>(SmartMixSetting.Profiles).Value ?? string.Empty;

            if (encoded == cachedEncoded)
                return cachedProfiles;

            cachedEncoded = encoded;
            cachedProfiles = parseProfiles(encoded);

            return cachedProfiles;
        }

        private void storeProfiles(Dictionary<string, SmartMixProfile> profiles)
        {
            Dictionary<string, SmartMixProfileData> data = new Dictionary<string, SmartMixProfileData>(profiles.Count, StringComparer.Ordinal);

            foreach ((string videoId, SmartMixProfile profile) in profiles)
                data[videoId] = new SmartMixProfileData(profile);

            string encoded = encode(JsonSerializer.Serialize(data));

            cachedEncoded = encoded;
            cachedProfiles = profiles;
            GetBindable<string>(SmartMixSetting.Profiles).Value = encoded;
        }

        private static Dictionary<string, SmartMixProfile> parseProfiles(string encoded)
        {
            Dictionary<string, SmartMixProfile> profiles = new Dictionary<string, SmartMixProfile>(StringComparer.Ordinal);

            if (string.IsNullOrEmpty(encoded))
                return profiles;

            Dictionary<string, SmartMixProfileData>? deserialized;

            try
            {
                deserialized = JsonSerializer.Deserialize<Dictionary<string, SmartMixProfileData>>(decode(encoded));
            }
            catch (Exception exception) when (exception is JsonException or FormatException or NotSupportedException or ArgumentException)
            {
                return profiles;
            }

            if (deserialized == null)
                return profiles;

            foreach ((string videoId, SmartMixProfileData? data) in deserialized)
            {
                if (string.IsNullOrEmpty(videoId) || data == null)
                    continue;

                SmartMixProfile profile = data.ToProfile();

                if (!profile.IsNeutral)
                    profiles[videoId] = profile;
            }

            return profiles;
        }

        private static string encode(string value) =>
            Convert.ToBase64String(Encoding.UTF8.GetBytes(value)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        private static string decode(string value)
        {
            string base64 = value.Replace('-', '+').Replace('_', '/');

            switch (base64.Length % 4)
            {
                case 2:
                    base64 += "==";
                    break;

                case 3:
                    base64 += "=";
                    break;
            }

            return Encoding.UTF8.GetString(Convert.FromBase64String(base64));
        }
    }

    /// <summary>
    /// The serialised form of a <see cref="SmartMixProfile"/>. Kept as a mutable class so the JSON
    /// serialiser can construct it without relying on a parameterised constructor.
    /// </summary>
    public sealed class SmartMixProfileData
    {
        public float Volume { get; set; }

        public float Equalizer { get; set; }

        public float Filter { get; set; }

        public SmartMixProfileData()
        {
        }

        public SmartMixProfileData(SmartMixProfile profile)
        {
            Volume = profile.Volume;
            Equalizer = profile.Equalizer;
            Filter = profile.Filter;
        }

        public SmartMixProfile ToProfile() => new SmartMixProfile(Volume, Equalizer, Filter).Normalised;
    }
}
