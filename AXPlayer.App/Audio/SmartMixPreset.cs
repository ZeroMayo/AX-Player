// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;

namespace AXPlayer.App.Audio
{
    /// <summary>
    /// The quick presets offered by the Smart Mix editor. <see cref="Custom"/> represents an edited
    /// profile that no preset produces.
    /// </summary>
    public enum SmartMixPreset
    {
        Custom,
        Auto,
        Fade,
        Rise,
        Blend,
        Weight,
    }

    /// <summary>
    /// Defines the profiles applied by <see cref="SmartMixPreset"/>.
    /// </summary>
    public static class SmartMixPresets
    {
        /// <summary>
        /// The profile produced by the given preset. <see cref="SmartMixPreset.Custom"/> has no profile of
        /// its own and yields a neutral profile, which is only meaningful for <see cref="Find"/> comparisons.
        /// </summary>
        public static SmartMixProfile ProfileOf(SmartMixPreset preset) => (preset switch
        {
            SmartMixPreset.Auto => SmartMixProfile.Neutral,
            SmartMixPreset.Fade => new SmartMixProfile(-0.2f, 0, -0.25f),
            SmartMixPreset.Rise => new SmartMixProfile(0.2f, 0, 0.35f),
            SmartMixPreset.Blend => new SmartMixProfile(-0.05f, -0.1f, 0),
            SmartMixPreset.Weight => new SmartMixProfile(0.1f, 0.4f, -0.35f),
            _ => SmartMixProfile.Neutral,
        }).Normalised;

        /// <summary>
        /// The preset that currently produces <paramref name="profile"/>, or <see cref="SmartMixPreset.Custom"/>
        /// when the profile was edited by hand.
        /// </summary>
        public static SmartMixPreset Find(SmartMixProfile profile)
        {
            SmartMixProfile normalised = profile.Normalised;

            foreach (SmartMixPreset preset in Enum.GetValues<SmartMixPreset>())
            {
                if (preset == SmartMixPreset.Custom)
                    continue;

                if (ProfileOf(preset) == normalised)
                    return preset;
            }

            return SmartMixPreset.Custom;
        }
    }
}
