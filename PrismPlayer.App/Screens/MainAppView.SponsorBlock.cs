// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using PrismPlayer.App.Config;
using PrismPlayer.App.Extensions;
using PrismPlayer.App.Graphics.Videos;
using PrismPlayer.App.Online;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Framework.Graphics;
using osu.Framework.Logging;

namespace PrismPlayer.App.Screens
{
    public partial class MainAppView
    {
        private readonly Dictionary<string, IReadOnlyList<SponsorBlockSegment>> sponsorBlockPreloads = new();
        private readonly Queue<string> sponsorBlockPreloadOrder = new();
        private readonly object sponsorBlockPreloadLock = new();

        private const int sponsor_block_preload_cache_size = 4;

        private Bindable<bool> sponsorBlockEnabled;
        private Bindable<string> sponsorBlockCategories;

        /// <summary>
        /// Starts loading the SponsorBlock segments of a video in the background, so that the player finds them waiting
        /// when it is created. The API client keeps its own short cache, so a repeated load is free.
        /// </summary>
        private void preloadSponsorBlockSegments(string videoId)
        {
            if (string.IsNullOrEmpty(videoId) || sponsorBlockEnabled == null || !sponsorBlockEnabled.Value)
                return;

            SponsorBlockCategory[] categories = SponsorBlockCategoryExtensions.ParseCategories(sponsorBlockCategories.Value);

            if (categories.Length == 0)
                return;

            Task.Run(async () =>
            {
                IReadOnlyList<SponsorBlockSegment> segments = await SponsorBlock.GetSkipSegmentsAsync(videoId, categories).ConfigureAwait(false);

                Schedule(() =>
                {
                    lock (sponsorBlockPreloadLock)
                    {
                        if (!sponsorBlockPreloads.ContainsKey(videoId))
                        {
                            sponsorBlockPreloads[videoId] = segments;
                            sponsorBlockPreloadOrder.Enqueue(videoId);

                            while (sponsorBlockPreloadOrder.Count > sponsor_block_preload_cache_size)
                                sponsorBlockPreloads.Remove(sponsorBlockPreloadOrder.Dequeue());
                        }
                    }
                });
            }).FireAndForget();
        }

        /// <summary>
        /// The preloaded segments of a video, or <c>null</c> when they have not arrived yet (the player then loads them itself).
        /// Only segments of the categories that are selected now are returned, so changing the categories takes effect immediately.
        /// </summary>
        private IReadOnlyList<SponsorBlockSegment> getPreloadedSponsorBlockSegments(string videoId)
        {
            if (string.IsNullOrEmpty(videoId) || sponsorBlockEnabled == null || !sponsorBlockEnabled.Value)
                return null;

            IReadOnlyList<SponsorBlockSegment> segments;

            lock (sponsorBlockPreloadLock)
            {
                if (!sponsorBlockPreloads.TryGetValue(videoId, out segments))
                    return null;
            }

            SponsorBlockCategory[] categories = SponsorBlockCategoryExtensions.ParseCategories(sponsorBlockCategories.Value);

            return segments.Where(s => s.Category is SponsorBlockCategory category && categories.Contains(category)).ToArray();
        }

        /// <summary>
        /// Marks the segments of the current video on the seek bar. Markers do not depend on the master switch, so the
        /// viewer can still see where the segments are while skipping is turned off.
        /// </summary>
        private void updateSponsorBlockMarkers(YouTubeVideoPlayer player)
        {
            // The seek bar only accepts new segments when they are not the instance it already shows.
            seekbar.SponsorBlockSegments = player == null ? null : player.SponsorBlockSegments;
        }

        private void undoSponsorBlockSkip()
        {
            if (currentVideoSource == null)
                return;

            // The player seeks back itself, so only the progress bar has to follow. Both the segment bounds and the
            // duration are in seconds, which is what the bar is normalised against.
            if (currentVideoSource.UndoSkippedSegmentStart is double start && videoDurationBindable.Value > 0)
            {
                videoProgress.Value = start / videoDurationBindable.Value;
                undoSkippedSponsorBlockSegment = null;
            }
        }

        private void skipCurrentSponsorBlockSegment()
        {
            if (currentVideoSource == null)
                return;

            currentVideoSource.SkipCurrentSponsorBlockSegment();
        }

        /// <summary>
        /// Offers the undo button while the player still remembers the segment it skipped last. The button is disabled
        /// (rather than removed) so that the control bar does not jump around every time a segment is skipped.
        /// </summary>
        private void updateSponsorBlockUndoButton(YouTubeVideoPlayer player)
        {
            if (sponsorBlockUndoButton == null)
                return;

            SponsorBlockSegment segment = player?.GetUndoSkippedSegment();

            if (ReferenceEquals(segment, undoSkippedSponsorBlockSegment))
                return;

            undoSkippedSponsorBlockSegment = segment;
            sponsorBlockUndoButton.Enabled.Value = segment != null;
        }
    }
}
