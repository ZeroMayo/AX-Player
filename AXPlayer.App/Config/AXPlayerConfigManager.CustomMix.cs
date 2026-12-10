// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using AXPlayer.App.Audio.CustomMix;
using osu.Framework.Bindables;
using osu.Framework.Logging;
using osu.Framework.Platform;

namespace AXPlayer.App.Config
{
    public partial class AXPlayerConfigManager
    {
        /// <summary>
        /// Directory (relative to the configuration storage) that holds exported transitions.
        /// </summary>
        public const string CUSTOM_MIX_EXPORT_DIRECTORY = @"custom_mix";

        /// <summary>
        /// Returns every stored custom mix transition.
        /// </summary>
        public IReadOnlyList<CustomMixTransition> GetCustomMixTransitions() => loadCustomMixTransitions();

        /// <summary>
        /// Returns the transition between the two given videos, or <c>null</c> when the boundary was never mixed.
        /// </summary>
        public CustomMixTransition? GetCustomMixTransition(string outgoingVideoId, string incomingVideoId)
        {
            if (string.IsNullOrEmpty(outgoingVideoId) || string.IsNullOrEmpty(incomingVideoId))
                return null;

            return loadCustomMixTransitions().FirstOrDefault(transition => transition.Matches(outgoingVideoId, incomingVideoId));
        }

        /// <summary>
        /// Returns the transition between the two given videos. When the boundary was never mixed, a transition with
        /// the default crossfade is created so the editor has something to show.
        /// </summary>
        public CustomMixTransition CreateOrLoadCustomMixTransition(string outgoingVideoId, string incomingVideoId)
        {
            CustomMixTransition? existing = GetCustomMixTransition(outgoingVideoId, incomingVideoId);

            if (existing != null)
                return existing.Clone();

            double duration = GetBindable<float>(AXPlayerSetting.CustomMixDefaultDuration).Value;

            return CustomMixTransition.CreateDefault(outgoingVideoId, incomingVideoId, CustomMixBars.FromSeconds(duration));
        }

        /// <summary>
        /// Stores the given transition, replacing the transition of the same boundary.
        /// </summary>
        public void SaveCustomMixTransition(CustomMixTransition transition)
        {
            if (transition == null || !transition.HasVideoIds)
                return;

            transition.Normalize();

            List<CustomMixTransition> transitions = loadCustomMixTransitions();

            transitions.RemoveAll(existing => existing.Matches(transition.OutgoingVideoId, transition.IncomingVideoId));
            transitions.Add(transition.Clone());

            storeCustomMixTransitions(transitions);
        }

        /// <summary>
        /// Removes the transition of the given boundary.
        /// </summary>
        /// <returns><c>true</c> if a transition was removed.</returns>
        public bool DeleteCustomMixTransition(string outgoingVideoId, string incomingVideoId)
        {
            List<CustomMixTransition> transitions = loadCustomMixTransitions();

            int removed = transitions.RemoveAll(existing => existing.Matches(outgoingVideoId, incomingVideoId));

            if (removed == 0)
                return false;

            storeCustomMixTransitions(transitions);
            return true;
        }

        /// <summary>
        /// Whether the boundary between the two videos was mixed by the user.
        /// </summary>
        public bool HasCustomMixTransition(string outgoingVideoId, string incomingVideoId) => GetCustomMixTransition(outgoingVideoId, incomingVideoId) != null;

        /// <summary>
        /// Writes the transition to a JSON file inside the export directory of the configuration storage.
        /// </summary>
        /// <returns>The full path of the written file, or <c>null</c> when it could not be written.</returns>
        public string? ExportCustomMixTransitionToFile(CustomMixTransition transition)
        {
            if (transition == null)
                throw new ArgumentNullException(nameof(transition));

            try
            {
                Storage exportStorage = storage.GetStorageForDirectory(CUSTOM_MIX_EXPORT_DIRECTORY);

                string fileName = getExportFileName(transition);
                int duplicate = 1;

                while (exportStorage.Exists(fileName))
                    fileName = getExportFileName(transition, ++duplicate);

                byte[] contents = Encoding.UTF8.GetBytes(transition.ToJson());

                using (Stream stream = exportStorage.GetStream(fileName, FileAccess.Write, FileMode.Create))
                    stream.Write(contents, 0, contents.Length);

                return exportStorage.GetFullPath(fileName);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
            {
                Logger.Error(e, "Failed to export a custom mix transition.");
                return null;
            }
        }

        /// <summary>
        /// Reads a transition from JSON text. The video ids of the given boundary are kept, so a transition that was
        /// mixed for other videos can be reused for this one.
        /// </summary>
        /// <returns><c>null</c> when the text is not a valid transition.</returns>
        public CustomMixTransition? ImportCustomMixTransitionFromJson(string? json, string outgoingVideoId, string incomingVideoId)
        {
            CustomMixTransition? transition = CustomMixTransition.FromJson(json);

            if (transition == null)
                return null;

            transition.OutgoingVideoId = outgoingVideoId;
            transition.IncomingVideoId = incomingVideoId;
            transition.Normalize();

            return transition;
        }

        /// <summary>
        /// Returns the JSON of a transition as it is written to a file.
        /// </summary>
        public static string ToExportJson(CustomMixTransition transition) => transition.ToJson();

        private static string getExportFileName(CustomMixTransition transition, int duplicate = 0)
        {
            string suffix = duplicate > 0 ? $"-{duplicate}" : string.Empty;
            string name = $"{sanitizeFilePart(transition.OutgoingVideoId)}__{sanitizeFilePart(transition.IncomingVideoId)}{suffix}";

            return $"{name}.json";
        }

        private static string sanitizeFilePart(string value)
        {
            if (string.IsNullOrEmpty(value))
                return "unknown";

            StringBuilder builder = new StringBuilder(value.Length);

            foreach (char c in value)
                builder.Append(char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '_');

            return builder.ToString();
        }

        /// <summary>
        /// The transitions that were read from <see cref="AXPlayerSetting.CustomMixTransitions"/> together with the
        /// encoded text they were read from. The playback asks for the transition of a boundary every frame, so the
        /// list is kept until the stored text changes.
        /// </summary>
        private List<CustomMixTransition>? customMixTransitionCache;
        private string? customMixTransitionCacheSource;

        private List<CustomMixTransition> loadCustomMixTransitions()
        {
            string encoded = GetBindable<string>(AXPlayerSetting.CustomMixTransitions).Value;

            if (customMixTransitionCache != null && string.Equals(customMixTransitionCacheSource, encoded, StringComparison.Ordinal))
                return new List<CustomMixTransition>(customMixTransitionCache);

            if (string.IsNullOrEmpty(encoded))
            {
                customMixTransitionCache = new List<CustomMixTransition>();
                customMixTransitionCacheSource = encoded;
                return new List<CustomMixTransition>();
            }

            List<CustomMixTransition>? deserialized;

            try
            {
                deserialized = JsonSerializer.Deserialize<List<CustomMixTransition>>(decode(encoded), CustomMixTransition.SerializerOptions);
            }
            catch (Exception e) when (e is JsonException or FormatException or NotSupportedException)
            {
                Logger.Error(e, "Failed to read the stored custom mix transitions.");
                customMixTransitionCache = null;
                customMixTransitionCacheSource = null;
                return new List<CustomMixTransition>();
            }

            if (deserialized == null)
            {
                customMixTransitionCache = new List<CustomMixTransition>();
                customMixTransitionCacheSource = encoded;
                return new List<CustomMixTransition>();
            }

            List<CustomMixTransition> transitions = new List<CustomMixTransition>();

            foreach (CustomMixTransition transition in deserialized)
            {
                if (transition == null || !transition.HasVideoIds)
                    continue;

                transition.Normalize();

                // A boundary can only hold one transition; the newest entry wins.
                transitions.RemoveAll(existing => existing.Matches(transition.OutgoingVideoId, transition.IncomingVideoId));
                transitions.Add(transition);
            }

            customMixTransitionCache = transitions;
            customMixTransitionCacheSource = encoded;

            return new List<CustomMixTransition>(transitions);
        }

        private void storeCustomMixTransitions(IEnumerable<CustomMixTransition> transitions)
        {
            List<CustomMixTransition> stored = transitions.ToList();
            string encoded = encode(JsonSerializer.Serialize(stored, CustomMixTransition.SerializerOptions));

            GetBindable<string>(AXPlayerSetting.CustomMixTransitions).Value = encoded;

            customMixTransitionCache = stored;
            customMixTransitionCacheSource = encoded;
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
}
