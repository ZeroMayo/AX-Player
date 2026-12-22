// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PrismPlayer.App.Extensions;
using PrismPlayer.App.Online;
using osu.Framework.Audio;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Framework.Logging;
using osu.Framework.Threading;

namespace PrismPlayer.App.Graphics.Videos
{
    public partial class YouTubeVideoPlayer
    {
        /// <summary>
        /// Tolerance used when deciding whether the viewer is already at the end of a segment, to avoid seeking by a few milliseconds.
        /// </summary>
        private const double sponsor_block_seek_tolerance = 50;

        /// <summary>
        /// How long after a skip (in milliseconds) it can still be undone. The segment that was skipped can be quite long,
        /// so undoing it much later would look like the video jumping back to a place the viewer does not remember.
        /// </summary>
        private const double sponsor_block_undo_window = 10000;

        private double? undoSkippedSegmentTime;

        /// <summary>
        /// The segment the prompt is currently asking about, so that the same prompt is not shown again every frame.
        /// </summary>
        private SponsorBlockSegment? sponsorBlockPromptedSegment;

        private ScheduledDelegate? sponsorBlockUndoExpiry;

        /// <summary>
        /// Applies the saved SponsorBlock settings to this player, starting or stopping the segment lookup accordingly.
        /// </summary>
        private void updateSponsorBlockSettings(ValueChangedEvent<bool> change)
        {
            startSponsorBlockLoad();
        }

        /// <summary>
        /// (Re)starts the segment lookup for the current video. A preloaded result is used when one was handed to the player.
        /// </summary>
        private void startSponsorBlockLoad()
        {
            sponsorBlockLoadCancellation?.Cancel();
            sponsorBlockLoadCancellation?.Dispose();
            sponsorBlockLoadCancellation = null;

            undoSkippedSegment = null;
            sponsorBlockPromptedSegment = null;

            // Chapters are marked independently of the categories that are skipped, but they follow the same switch.
            startChapterLoad();

            if (!sponsorBlockEnabled.Value || sponsorBlockSelectedCategories.Length == 0)
            {
                setSponsorBlockSegments(Array.Empty<SponsorBlockSegment>());
                return;
            }

            string? videoId = videoData?.Id;

            if (string.IsNullOrEmpty(videoId))
            {
                setSponsorBlockSegments(Array.Empty<SponsorBlockSegment>());
                return;
            }

            if (preloadedSponsorBlockSegments != null)
            {
                setSponsorBlockSegments(preloadedSponsorBlockSegments.Where(s => s.Category is SponsorBlockCategory category && sponsorBlockSelectedCategories.Contains(category)).ToArray());
                return;
            }

            sponsorBlockLoadCancellation = new CancellationTokenSource();
            CancellationToken cancellationToken = sponsorBlockLoadCancellation.Token;

            SponsorBlock.GetSkipSegmentsAsync(videoId, sponsorBlockSelectedCategories, cancellationToken)
                         .ContinueWith(task => Schedule(() =>
                         {
                             if (cancellationToken.IsCancellationRequested || videoData?.Id != videoId)
                                 return;

                             // A failed lookup is reported by the API client and means there is nothing to skip.
                             setSponsorBlockSegments(task.GetResultSafely());
                         }), TaskContinuationOptions.ExecuteSynchronously)
                     .FireAndForget();
        }

        /// <summary>
        /// Replaces the segments of this player. Replacing them rebuilds the markers on the seek bar, so only
        /// <see cref="VideoProgress"/> itself is refreshed.
        /// </summary>
        private void setSponsorBlockSegments(IEnumerable<SponsorBlockSegment> segments)
        {
            List<SponsorBlockSegment> sorted = segments.Where(s => s.IsValid).OrderBy(s => s.Start).ToList();

            bool changed = sorted.Count != sponsorBlockSegments.Count || !sorted.SequenceEqual(sponsorBlockSegments);

            sponsorBlockSegments = sorted;

            if (changed)
            {
                sponsorBlockSegmentsView = sorted.ToArray();
                OnSponsorBlockSegmentsChanged?.Invoke(sponsorBlockSegmentsView);
            }

            updateSponsorBlockMute();
        }

        /// <summary>
        /// Invoked whenever the segments used by this player change, so that the seek bar can mark them.
        /// </summary>
        public Action<IReadOnlyList<SponsorBlockSegment>>? OnSponsorBlockSegmentsChanged;

        /// <summary>
        /// Skips segments as the playback enters them and mutes the segments marked as mute. When segments are not
        /// skipped automatically, the viewer is asked instead and skips them by hand.
        /// </summary>
        private void updateSponsorBlock()
        {
            updateSponsorBlockUndo();

            if (!sponsorBlockEnabled.Value || sponsorBlockSegments.Count == 0 || isSeeking)
            {
                updateSponsorBlockPrompt(null);
                updateSponsorBlockMute();
                return;
            }

            double position = drawableTrack.CurrentTime;

            SponsorBlockSegment? segment = findActiveSegment(position);

            // Segments that are too short to be worth skipping, and segments the viewer just undid, are played through
            // rather than skipped. Skipping an undone segment again would trap the viewer in a loop.
            if (segment == null
                || !segment.ShouldSkip
                || segment.Duration * milliseconds_per_second <= sponsor_block_seek_tolerance
                || ReferenceEquals(segment, sponsorBlockForcedSegment))
            {
                updateSponsorBlockPrompt(null);
                updateSponsorBlockMute();
                return;
            }

            if (sponsorBlockAutoSkip.Value)
            {
                updateSponsorBlockPrompt(null);
                skipSponsorBlockSegment(segment);
                return;
            }

            // The prompt replaces the toast when the viewer enters a segment, and goes away when they leave it.
            updateSponsorBlockPrompt(segment);
            updateSponsorBlockMute();
        }

        /// <summary>
        /// Shows or hides the prompt that offers to skip a segment. Passing the segment that is already being asked
        /// about keeps the prompt as it is, so it does not fade in again every frame.
        /// </summary>
        private void updateSponsorBlockPrompt(SponsorBlockSegment? segment)
        {
            if (ReferenceEquals(segment, sponsorBlockPromptedSegment))
                return;

            sponsorBlockPromptedSegment = segment;

            if (segment?.Category is not SponsorBlockCategory category)
            {
                sponsorBlockToast.Dismiss();
                return;
            }

            sponsorBlockToast.ShowSkipPrompt(category);
        }

        /// <summary>
        /// Skips the segment that is playing right now. Used by the prompt that is shown when segments are not skipped
        /// automatically.
        /// </summary>
        /// <returns>Whether a segment was skipped.</returns>
        public bool SkipCurrentSponsorBlockSegment()
        {
            if (!sponsorBlockEnabled.Value || drawableTrack == null)
                return false;

            SponsorBlockSegment? segment = findActiveSegment(drawableTrack.CurrentTime);

            if (segment == null
                || !segment.ShouldSkip
                || ReferenceEquals(segment, sponsorBlockForcedSegment))
                return false;

            sponsorBlockPromptedSegment = null;
            skipSponsorBlockSegment(segment);

            return true;
        }

        /// <summary>
        /// The segment the given position (in milliseconds) is in. Forced (undone) segments take precedence over overlapping ones.
        /// </summary>
        private SponsorBlockSegment? findActiveSegment(double position)
        {
            double seconds = position / milliseconds_per_second;

            if (sponsorBlockForcedSegment != null && sponsorBlockForcedSegment.Contains(seconds))
                return sponsorBlockForcedSegment;

            foreach (SponsorBlockSegment segment in sponsorBlockSegments)
            {
                if (segment.Contains(seconds))
                    return segment;
            }

            return null;
        }

        /// <summary>
        /// Whether the current playback position is inside a segment that is being muted.
        /// </summary>
        private bool isSponsorBlockMuteActive()
        {
            if (!sponsorBlockEnabled.Value || drawableTrack == null)
                return false;

            SponsorBlockSegment? segment = findActiveSegment(drawableTrack.CurrentTime);

            return segment != null && !segment.ShouldSkip;
        }

        /// <summary>
        /// Mutes the track while inside a segment marked as mute, or the whole video when every part of it was reported.
        /// Muting is an adjustment on the track, so the volume chosen outside of the segment comes back when it ends.
        /// </summary>
        private void updateSponsorBlockMute()
        {
            if (!isSponsorBlockMuteActive())
            {
                sponsorBlockMutedVolume = null;
                return;
            }

            if (sponsorBlockMutedVolume == null && drawableTrack != null)
                sponsorBlockMutedVolume = drawableTrack.Volume.Value;

            // Changing the volume of a track takes the adjustments back to their current value, so the mute is re-applied
            // (or applied again after the viewer moved the volume slider).
            if (drawableTrack != null)
                drawableTrack.AddAdjustment(AdjustableProperty.Volume, new BindableDouble(0));
        }

        /// <summary>
        /// Re-applies the mute state. Changing the volume of a track takes the adjustments back to their current value,
        /// so the main view calls this after volume or transition changes.
        /// </summary>
        public void RefreshSponsorBlockMute() => updateSponsorBlockMute();

        private void skipSponsorBlockSegment(SponsorBlockSegment segment)
        {
            double end = segment.End * milliseconds_per_second;

            // The end of the segment is where the video continues, unless the segment runs to the very end.
            if (drawableTrack.Length > 0)
                end = Math.Min(end, drawableTrack.Length);

            undoSkippedSegment = segment;
            undoSkippedSegmentTime = Time.Current;
            sponsorBlockForcedSegment = null;
            scheduleSponsorBlockUndoExpiry();

            drawableTrack.Seek(end);
            video.Seek(end);

            if (mediaSessionEnabled)
                mediaSession?.UpdateTimestamp(videoData, end);

            Logger.Log($@"SponsorBlock: skipped {segment.Category?.ToApiValue()} segment from {segment.Start:0.###}s to {segment.End:0.###}s of {videoData?.Id}.");

            if (sponsorBlockNotifyOnSkip.Value)
                sponsorBlockToast.Show(segment.Category!.Value);
            else
                sponsorBlockToast.Dismiss();

            Schedule(() => OnSeekAction?.Invoke());
        }

        /// <summary>
        /// Jumps back to the start of the segment that was skipped last, and keeps playing through it.
        /// </summary>
        /// <returns>The position that was seeked to, in milliseconds, or <c>null</c> when there was nothing to undo.</returns>
        public double? UndoSponsorBlockSkip()
        {
            SponsorBlockSegment? segment = undoSkippedSegment;

            if (segment == null || drawableTrack == null)
                return null;

            undoSkippedSegment = null;
            undoSkippedSegmentTime = null;
            sponsorBlockForcedSegment = segment;

            double start = segment.Start * milliseconds_per_second;

            drawableTrack.Seek(start);
            video.Seek(start);

            if (mediaSessionEnabled)
                mediaSession?.UpdateTimestamp(videoData, start);

            sponsorBlockToast.Hide();
            updateSponsorBlockMute();

            Schedule(() => OnSeekAction?.Invoke());

            return start;
        }

        private void undoSponsorBlockSkip() => UndoSponsorBlockSkip();

        /// <summary>
        /// Drops the possibility to undo once the window for it has passed, so the undo button in the control bar goes away.
        /// The check is scheduled alongside the skip, because playback can be paused while the window runs out.
        /// </summary>
        private void updateSponsorBlockUndo()
        {
            if (undoSkippedSegment == null || undoSkippedSegmentTime == null)
                return;

            if (Time.Current - undoSkippedSegmentTime.Value < sponsor_block_undo_window)
                return;

            undoSkippedSegment = null;
            undoSkippedSegmentTime = null;
            Schedule(() => OnSeekAction?.Invoke());
        }

        private void scheduleSponsorBlockUndoExpiry()
        {
            // Each skip starts its own window, so the previous one is replaced rather than reused.
            sponsorBlockUndoExpiry?.Cancel();
            sponsorBlockUndoExpiry = Scheduler.AddDelayed(updateSponsorBlockUndo, sponsor_block_undo_window);
        }

        /// <summary>
        /// A manual seek elsewhere clears the undo state and lets the player skip segments again.
        /// </summary>
        private void onManualSeek(double position)
        {
            undoSkippedSegment = null;
            undoSkippedSegmentTime = null;
            sponsorBlockForcedSegment = null;
            sponsorBlockPromptedSegment = null;
            sponsorBlockToast.Dismiss();
            updateSponsorBlockMute();
        }
    }
}
