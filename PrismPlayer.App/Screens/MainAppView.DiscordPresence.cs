// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Threading.Tasks;
using PrismPlayer.App.Config;
using PrismPlayer.App.Extensions;
using PrismPlayer.App.Localisation;
using PrismPlayer.App.Online;
using PrismPlayer.App.Utils;
using DiscordRPC;
using Google.Apis.YouTube.v3.Data;
using osu.Framework.Extensions;
using osu.Framework.Localisation;
using osu.Framework.Logging;

namespace PrismPlayer.App.Screens
{
    public partial class MainAppView
    {
        /// <summary>
        /// Everything a presence update needs, snapshotted on the update thread so the build never
        /// touches bindables, the video source or the config from a background thread.
        /// </summary>
        private readonly record struct PresenceRequest(
            bool Enabled,
            DiscordPresenceVisibility Visibility,
            DiscordActivityType ActivityType,
            bool ShowTimestamps,
            bool ShowButtons,
            string DetailsTemplate,
            string StateTemplate,
            string ButtonLabelTemplate,
            Video? Video,
            bool IsPlaying,
            double ProgressSeconds,
            double PlaybackSpeed,
            DateTime CapturedAtUtc,
            string ContentKey);

        /// <summary>
        /// The presence strings of the current video, resolved once per video and settings change.
        /// </summary>
        /// <remarks>
        /// Resolving them costs a channel request and possibly a translation, so they are never
        /// recomputed for updates that only change the playback position or the play state.
        /// </remarks>
        private sealed class PresenceContent
        {
            public string VideoTitle = string.Empty;
            public string ChannelTitle = string.Empty;
            public string VideoUrl = string.Empty;
            public string ChannelUrl = string.Empty;
            public string ThumbnailUrl = string.Empty;
            public double DurationSeconds;

            /// <summary>
            /// The text of the activity the current video is announced through, resolved per activity type.
            /// </summary>
            public PresenceStrings Strings = PresenceStrings.EMPTY;
        }

        /// <summary>
        /// The localised texts which depend on the configured activity name.
        /// </summary>
        private readonly record struct PresenceStrings(string ActivityName, string FallbackDetails, string FallbackButtonLabel)
        {
            public static readonly PresenceStrings EMPTY = new PresenceStrings(string.Empty, string.Empty, string.Empty);
        }

        private readonly object presenceRequestLock = new object();

        private PresenceRequest? pendingPresenceRequest;
        private bool presenceBuildRunning;

        // Only touched by the single background presence worker.
        private PresenceContent? cachedPresenceContent;
        private string? cachedPresenceContentKey;
        private DiscordActivityType? cachedPresenceStringsActivityType;

        private void updatePresence()
        {
            if (discordRPC == null)
                return;

            // Callers may run on other threads, so the snapshot is taken on the update thread.
            Schedule(() =>
            {
                queuePresenceRequest(new PresenceRequest(
                    discordRichPresenceEnabled.Value,
                    discordPresenceVisibility.Value,
                    discordPresenceActivityType.Value,
                    discordPresenceShowTimestamps.Value,
                    discordPresenceShowButtons.Value,
                    discordPresenceDetails.Value,
                    discordPresenceState.Value,
                    discordPresenceButtonLabel.Value,
                    videoData,
                    videoPlaying.Value,
                    currentVideoSource != null ? currentVideoSource.VideoProgress.Value : 0,
                    playbackSpeed.Value,
                    DateTime.UtcNow,
                    buildPresenceContentKey()));
            });
        }

        /// <summary>
        /// The key the resolved presence content is cached under. It covers everything the resolved
        /// titles depend on, so changing a related setting rebuilds them exactly once.
        /// </summary>
        private string buildPresenceContentKey()
        {
            if (videoData == null)
                return string.Empty;

            return $"{videoData.Id}|{localeBindable.Value}|{usernameDisplayMode.Value}|{config.Get<VideoMetadataTranslateSource>(AXPlayerSetting.VideoMetadataTranslateSource)}";
        }

        private void queuePresenceRequest(PresenceRequest request)
        {
            lock (presenceRequestLock)
            {
                // Only the newest state matters: a request that arrived while the worker was busy is
                // replaced instead of being built and sent one after another.
                pendingPresenceRequest = request;

                if (presenceBuildRunning)
                    return;

                presenceBuildRunning = true;
            }

            Task.Run(processPresenceRequests).FireAndForget();
        }

        /// <summary>
        /// Drains the queued presence requests on a background thread until nothing is left, so a
        /// burst of calls (seeking, skipping, settings) costs a single worker.
        /// </summary>
        private void processPresenceRequests()
        {
            while (true)
            {
                PresenceRequest request;

                lock (presenceRequestLock)
                {
                    if (pendingPresenceRequest == null)
                    {
                        presenceBuildRunning = false;
                        return;
                    }

                    request = pendingPresenceRequest.Value;
                    pendingPresenceRequest = null;
                }

                try
                {
                    applyPresence(request);
                }
                catch (Exception e)
                {
                    Logger.Error(e, $"[Discord] Failed to build the rich presence: {e.GetDescription()}");
                }
            }
        }

        private void applyPresence(PresenceRequest request)
        {
            DiscordRPCClient? rpc = discordRPC;

            if (rpc == null)
                return;

            Video? video = request.Video;

            if (!request.Enabled || !request.IsPlaying || video == null)
            {
                rpc.ClearPresence();
                return;
            }

            string videoUrl = $"https://youtu.be/{video.Id}";

            // An empty label template falls back to the label which matched the configured activity's name.
            string fallbackButtonLabel = getFallbackButtonLabel();

            DiscordRPC.Button? watchButton = request.ShowButtons
                ? new DiscordRPC.Button
                {
                    Label = DiscordPresenceContent.ResolveButtonLabel(request.ButtonLabelTemplate, fallbackButtonLabel),
                    Url = videoUrl,
                }
                : null;

            if (request.Visibility == DiscordPresenceVisibility.Limited)
            {
                rpc.UpdatePresence(new RichPresence
                {
                    Type = ActivityType.Watching,
                    State = getFallbackDetails(),
                    Timestamps = request.ShowTimestamps ? new Timestamps { Start = request.CapturedAtUtc } : null,
                    Assets = new Assets { LargeImageKey = "prismplayericon" },
                    Buttons = watchButton != null ? [watchButton] : null,
                });

                return;
            }

            PresenceContent content = getOrCreatePresenceContent(request);
            PresenceStrings strings = content.Strings;

            // Discord mirrors the activity name in its own UI, where an empty one is not allowed.
            string activityName = string.IsNullOrWhiteSpace(strings.ActivityName) ? "Prism Player" : strings.ActivityName;

            // A template which renders to nothing is omitted instead of being sent as an empty string.
            string? details = DiscordPresenceContent.ResolveTemplate(request.DetailsTemplate, content.VideoTitle, content.ChannelTitle, request.PlaybackSpeed);

            if (details == null)
                details = DiscordPresenceContent.TruncateWithEllipsis(strings.FallbackDetails, DiscordPresenceContent.MaximumLength);

            string? state = DiscordPresenceContent.ResolveTemplate(request.StateTemplate, content.VideoTitle, content.ChannelTitle, request.PlaybackSpeed);

            Assets assets = new Assets
            {
                LargeImageUrl = content.VideoUrl,
                SmallImageText = "Prism Player",
                SmallImageKey = "prismplayericon",
            };

            if (!string.IsNullOrEmpty(content.ThumbnailUrl))
                assets.LargeImageKey = content.ThumbnailUrl;

            RichPresence presence = new RichPresence
            {
                Name = activityName,
                Type = ActivityType.Watching,

                // Discord rejects a status display and its target for an activity when the corresponding text is missing.
                Details = details,
                State = state,
                DetailsUrl = string.IsNullOrEmpty(details) ? null : content.VideoUrl,
                StateUrl = string.IsNullOrEmpty(state) || string.IsNullOrEmpty(content.ChannelUrl) ? null : content.ChannelUrl,
                Assets = assets,
                Buttons = watchButton != null ? [watchButton] : null,
            };

            if (!string.IsNullOrEmpty(details))
                presence.StatusDisplay = StatusDisplayType.Details;

            if (request.ShowTimestamps && DiscordPresenceContent.TryResolveTimestamps(request.ProgressSeconds, content.DurationSeconds, request.PlaybackSpeed, request.CapturedAtUtc, out DateTime start, out DateTime end))
                presence.Timestamps = new Timestamps { Start = start, End = end };

            rpc.UpdatePresence(presence);
        }

        private PresenceContent getOrCreatePresenceContent(PresenceRequest request)
        {
            PresenceContent? cached = cachedPresenceContent;

            if (cached != null && string.Equals(cachedPresenceContentKey, request.ContentKey, StringComparison.Ordinal))
            {
                if (cachedPresenceStringsActivityType != request.ActivityType)
                {
                    cached.Strings = resolvePresenceStrings(request.ActivityType);
                    cachedPresenceStringsActivityType = request.ActivityType;
                }

                return cached;
            }

            Video video = request.Video!;

            PresenceContent content = new PresenceContent
            {
                VideoTitle = api.GetLocalizedVideoTitle(video),
                VideoUrl = $"https://youtu.be/{video.Id}",
                ThumbnailUrl = video.Snippet?.Thumbnails?.High?.Url ?? string.Empty,
                Strings = resolvePresenceStrings(request.ActivityType),
            };

            if (DiscordPresenceContent.TryParseDurationSeconds(video.ContentDetails?.Duration, out double durationSeconds))
                content.DurationSeconds = durationSeconds;

            string? channelId = video.Snippet?.ChannelId;

            if (!string.IsNullOrWhiteSpace(channelId))
            {
                // A single lookup instead of the three the previous version performed per update.
                Channel? channel = api.TryGetChannel(channelId);

                if (channel != null)
                {
                    content.ChannelTitle = api.GetLocalizedChannelTitle(channel) ?? string.Empty;

                    if (!string.IsNullOrWhiteSpace(channel.Id))
                        content.ChannelUrl = $"https://www.youtube.com/channel/{channel.Id}";
                }
            }

            cachedPresenceContentKey = request.ContentKey;
            cachedPresenceContent = content;
            cachedPresenceStringsActivityType = request.ActivityType;

            return content;
        }

        /// <summary>
        /// Resolves the localised texts of the activity the presence is announced through.
        /// </summary>
        private PresenceStrings resolvePresenceStrings(DiscordActivityType activityType) => activityType switch
        {
            DiscordActivityType.PrismPlayer => new PresenceStrings("Prism Player", getFallbackDetails(), getFallbackButtonLabel()),
            _ => new PresenceStrings("YouTube", getFallbackDetails(), getFallbackButtonLabel()),
        };

        /// <summary>
        /// The text shown when the configured details template renders to nothing.
        /// </summary>
        private string getFallbackDetails() => resolveLocalisableString(AXPlayer_DiscordRPCStrings.WatchingVideo);

        /// <summary>
        /// The button label used when the configured label template renders to nothing.
        /// </summary>
        private string getFallbackButtonLabel() => resolveLocalisableString(AXPlayer_DiscordRPCStrings.WatchOnYouTube);

        /// <summary>
        /// Resolves a <see cref="LocalisableString"/> in the current locale.
        /// </summary>
        /// <remarks>Called from the background presence worker, so the localisation manager is only read here.</remarks>
        private string resolveLocalisableString(LocalisableString value) => localisationManager?.GetLocalisedString(value) ?? value.ToString();
    }
}
