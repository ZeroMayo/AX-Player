// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Localisation;
using PrismPlayer.App.Localisation;

namespace PrismPlayer.App.Config
{
    /// <summary>
    /// The activity a Discord rich presence is shown as.
    /// </summary>
    public enum DiscordActivityType
    {
        [LocalisableDescription(typeof(AXPlayerStrings), nameof(AXPlayerStrings.DiscordActivityPrismPlayer))]
        PrismPlayer,

        [LocalisableDescription(typeof(AXPlayerStrings), nameof(AXPlayerStrings.DiscordActivityYouTube))]
        YouTube,
    }

    /// <summary>
    /// How much of the playing video a Discord rich presence may reveal.
    /// </summary>
    /// <remarks>
    /// The two values keep the names of the two fully configurable legacy modes, so a stored legacy value
    /// can be migrated into the visibility setting without parsing the configuration file by hand.
    /// </remarks>
    public enum DiscordPresenceVisibility
    {
        /// <summary>
        /// Only the video thumbnail and the watch button are shown. Nothing identifiable is announced.
        /// </summary>
        [LocalisableDescription(typeof(AXPlayerStrings), nameof(AXPlayerStrings.HideIdentifiableInformation))]
        Limited,

        /// <summary>
        /// The configured activity name and text templates are shown.
        /// </summary>
        [LocalisableDescription(typeof(AXPlayerStrings), nameof(AXPlayerStrings.DiscordPresenceFull))]
        Full,
    }

    /// <summary>
    /// The legacy <c>DiscordRichPresence</c> setting which was replaced by a plain enabled toggle and
    /// the separate display and text settings.
    /// </summary>
    /// <remarks>
    /// The setting is kept so an existing configuration can be migrated once. <see cref="Unspecified"/> is
    /// the default, so a configuration which never stored the setting (or which was already migrated) is not
    /// treated as having been explicitly turned off.
    /// </remarks>
    public enum DiscordRichPresenceMode
    {
        Unspecified = -1,

        [LocalisableDescription(typeof(AXPlayerStrings), nameof(AXPlayerStrings.DiscordPresenceOff))]
        Off,

        [LocalisableDescription(typeof(AXPlayerStrings), nameof(AXPlayerStrings.HideIdentifiableInformation))]
        Limited,

        [LocalisableDescription(typeof(AXPlayerStrings), nameof(AXPlayerStrings.DiscordPresenceVideoInfoOnly))]
        VideoInfoOnly,

        [LocalisableDescription(typeof(AXPlayerStrings), nameof(AXPlayerStrings.DiscordPresenceFull))]
        Full,
    }
}
