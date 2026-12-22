// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using PrismPlayer.App.Online;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osuTK;

namespace PrismPlayer.App.Graphics.UserInterface.NiconicoComments
{
    /// <summary>
    /// Draws live chat replay messages as Niconico-style comments which scroll across the video.
    /// The overlay only draws; it does not load the replay itself.
    /// </summary>
    /// <remarks>
    /// This is an independent implementation of the well-known scrolling comment behaviour:
    /// every comment crosses the view in <see cref="TravelDurationMs"/> milliseconds, lanes are
    /// assigned when a comment starts, and comments are removed once they leave the view. It is
    /// intentionally not a port of any third-party implementation.
    /// </remarks>
    public partial class NiconicoCommentOverlay : CompositeDrawable
    {
        /// <summary>
        /// The current video position, in seconds. Comments appear when this passes their offset.
        /// </summary>
        public BindableDouble PlaybackPosition { get; } = new BindableDouble();

        /// <summary>
        /// Font size of a comment, in pixels. The outline is scaled with it.
        /// </summary>
        public float FontSize
        {
            get => fontSize;
            set
            {
                if (value <= 0 || value == fontSize)
                    return;

                fontSize = value;
                refreshVisibleComments();
            }
        }

        /// <summary>
        /// Colour of regular comment text.
        /// </summary>
        public Colour4 TextColour
        {
            get => textColour;
            set
            {
                if (textColour == value)
                    return;

                textColour = value;
                refreshVisibleComments();
            }
        }

        /// <summary>
        /// Colour of the outline drawn around every comment.
        /// </summary>
        public Colour4 OutlineColour
        {
            get => outlineColour;
            set
            {
                if (outlineColour == value)
                    return;

                outlineColour = value;
                refreshVisibleComments();
            }
        }
        
        /// <summary>
        /// Colour used for highlighted comments, such as membership messages.
        /// </summary>
        public Colour4 HighlightTextColour
        {
            get => highlightTextColour;
            set
            {
                if (highlightTextColour == value)
                    return;

                highlightTextColour = value;
                refreshVisibleComments();
            }
        }

        /// <summary>
        /// The font used for comment text. The size is replaced by <see cref="FontSize"/> for each comment.
        /// </summary>
        public FontUsage Font
        {
            get => font;
            set
            {
                if (font.Family == value.Family
                    && font.Weight == value.Weight
                    && font.Size == value.Size)
                    return;

                font = value;
                refreshVisibleComments();
            }
        }

        /// <summary>
        /// Time a comment takes to cross the whole view, in milliseconds.
        /// </summary>
        public double TravelDurationMs { get; set; } = NiconicoCommentLayout.DEFAULT_TRAVEL_DURATION_MS;

        /// <summary>
        /// Fraction of the height, measured from the top, in which comments are allowed.
        /// </summary>
        public float DisplayArea { get; set; } = 1;

        /// <summary>
        /// Opacity applied to every comment.
        /// </summary>
        public float CommentOpacity { get; set; } = 1;

        /// <summary>
        /// Whether comments fade in when they appear and fade out before they leave the view
        /// instead of popping in and out.
        /// </summary>
        public bool FadeComments { get; set; }

        /// <summary>
        /// Free space kept between two comments in the same lane, in pixels.
        /// </summary>
        public float MinimumLaneGap { get; set; } = 8;

        public int ActiveCommentCount => active.Count;

        private const float top_padding = 8;
        private const float minimum_visible_pixels = 1;
        private const double fade_duration_ms = 300;
        private const double backward_seek_tolerance_ms = 400;
        private const double forward_seek_tolerance_ms = 2500;
        private const double unmeasured_comment_timeout_ms = 2000;

        private readonly List<ActiveComment> active = new();
        private readonly List<PendingComment> pending = new();
        private readonly Random random = new();

        private float fontSize = NiconicoCommentDrawable.DEFAULT_FONT_SIZE;
        private FontUsage font = PrismPlayerApp.DefaultFont.With(weight: "Bold");
        private Colour4 textColour = NiconicoCommentDrawable.DEFAULT_TEXT_COLOUR;
        private Colour4 outlineColour = NiconicoCommentDrawable.DEFAULT_OUTLINE_COLOUR;
        private Colour4 highlightTextColour = NiconicoCommentDrawable.DEFAULT_HIGHLIGHT_TEXT_COLOUR;

        private IReadOnlyList<LiveChatReplayMessage> messages = Array.Empty<LiveChatReplayMessage>();
        private Container commentLayer = null!;
        private int nextMessageIndex;
        private double lastPositionMs = double.NaN;

        [BackgroundDependencyLoader]
        private void load()
        {
            RelativeSizeAxes = Axes.Both;
            Masking = true;

            AddInternal(commentLayer = new Container
            {
                RelativeSizeAxes = Axes.Both,
            });

            resetTo(PlaybackPosition.Value * 1000);
        }

        /// <summary>
        /// Replaces the comments with the given replay messages. Must be called on the update thread.
        /// </summary>
        public void SetMessages(IEnumerable<LiveChatReplayMessage> replayMessages)
        {
            messages = replayMessages
                      .Where(isDisplayable)
                      .OrderBy(message => message.OffsetTimeMsec)
                      .ToArray();

            if (commentLayer == null)
                return;

            resetTo(Math.Max(0, PlaybackPosition.Value) * 1000);
        }

        /// <summary>
        /// Removes every comment. Must be called on the update thread.
        /// </summary>
        public void Clear()
        {
            messages = Array.Empty<LiveChatReplayMessage>();

            if (commentLayer == null)
                return;

            resetTo(Math.Max(0, PlaybackPosition.Value) * 1000);
        }

        protected override void Update()
        {
            base.Update();

            if (!IsLoaded || commentLayer == null)
                return;

            double positionMs = Math.Max(0, PlaybackPosition.Value * 1000);

            // A seek invalidates the active comments, but a small step is just normal playback.
            if (!double.IsNaN(lastPositionMs)
                && (positionMs < lastPositionMs - backward_seek_tolerance_ms
                    || positionMs > lastPositionMs + forward_seek_tolerance_ms))
            {
                resetTo(positionMs);
                return;
            }

            lastPositionMs = positionMs;

            spawnDue(positionMs);
            activatePending(positionMs);
            updateActive(positionMs);
        }

        /// <summary>
        /// Recreates the comments so a change to the font, the colours or the size is applied.
        /// Must be called on the update thread.
        /// </summary>
        private void refreshVisibleComments()
        {
            if (commentLayer == null)
                return;

            resetTo(Math.Max(0, PlaybackPosition.Value) * 1000);
        }

        private void resetTo(double positionMs)
        {
            pending.Clear();
            active.Clear();
            commentLayer?.Clear();

            lastPositionMs = positionMs;

            if (messages.Count == 0)
            {
                nextMessageIndex = 0;
                return;
            }

            // Comments which started within the last travel window are still visible after a seek.
            nextMessageIndex = findFirstIndexAtOrAfter(positionMs - TravelDurationMs);

            while (nextMessageIndex < messages.Count && messages[nextMessageIndex].OffsetTimeMsec <= positionMs)
            {
                enqueue(messages[nextMessageIndex], messages[nextMessageIndex].OffsetTimeMsec, positionMs);
                nextMessageIndex++;
            }
        }

        private void spawnDue(double positionMs)
        {
            while (nextMessageIndex < messages.Count && messages[nextMessageIndex].OffsetTimeMsec <= positionMs)
            {
                enqueue(messages[nextMessageIndex], messages[nextMessageIndex].OffsetTimeMsec, positionMs);
                nextMessageIndex++;
            }
        }

        private void enqueue(LiveChatReplayMessage message, double startTimeMs, double positionMs)
        {
            if (positionMs - startTimeMs >= TravelDurationMs)
                return;

            var drawable = new NiconicoCommentDrawable(message, fontSize, CommentOpacity, font)
            {
                TextColour = textColour,
                OutlineColour = outlineColour,
                HighlightTextColour = highlightTextColour,
                Alpha = 0,
            };

            commentLayer.Add(drawable);
            pending.Add(new PendingComment(drawable, startTimeMs, positionMs));
        }

        /// <summary>
        /// Comments need one layout pass before their real width is known. Reserving a lane with
        /// that width keeps lane spacing exact instead of relying on a character-count estimate.
        /// </summary>
        private void activatePending(double positionMs)
        {
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                PendingComment entry = pending[i];

                if (!entry.Drawable.IsLoaded)
                    continue;

                float width = entry.Drawable.DrawWidth;

                if (width <= 0)
                {
                    if (positionMs - entry.CreatedAtMs > unmeasured_comment_timeout_ms)
                        discard(entry, i);

                    continue;
                }

                if (positionMs - entry.StartTimeMs >= TravelDurationMs)
                {
                    discard(entry, i);
                    continue;
                }

                int lane = allocateLane(width, entry.StartTimeMs);

                // The comment is only faded in once updateActive() finds a visible pixel of it.
                active.Add(new ActiveComment(entry.Drawable, lane, entry.StartTimeMs, width));
                pending.RemoveAt(i);
            }
        }

        private void discard(PendingComment entry, int index)
        {
            commentLayer.Remove(entry.Drawable, true);
            pending.RemoveAt(index);
        }

        private int allocateLane(float width, double startTimeMs)
        {
            int laneCount = getLaneCount();
            int firstLane = random.Next(laneCount);
            int fallbackLane = firstLane;
            double fallbackFreeAtMs = double.MaxValue;

            // Starting at a random lane keeps the comments spread out instead of always filling
            // the top lane first.
            for (int i = 0; i < laneCount; i++)
            {
                int lane = (firstLane + i) % laneCount;
                bool free = true;
                double freeAtMs = startTimeMs;

                foreach (ActiveComment other in active)
                {
                    if (other.Lane % laneCount != lane)
                        continue;

                    freeAtMs = Math.Max(freeAtMs, other.StartTimeMs + TravelDurationMs);

                    bool canShare = other.StartTimeMs <= startTimeMs
                        ? NiconicoCommentLayout.CanShareLane(
                            other.StartTimeMs, other.Width, startTimeMs, width, DrawWidth, TravelDurationMs, MinimumLaneGap)
                        : NiconicoCommentLayout.CanShareLane(
                            startTimeMs, width, other.StartTimeMs, other.Width, DrawWidth, TravelDurationMs, MinimumLaneGap);

                    if (canShare)
                        continue;

                    free = false;
                    break;
                }

                if (free)
                    return lane;

                if (freeAtMs < fallbackFreeAtMs)
                {
                    fallbackFreeAtMs = freeAtMs;
                    fallbackLane = lane;
                }
            }

            // Every lane is busy: overlap the one which frees up first rather than hiding the message.
            return fallbackLane;
        }

        private void updateActive(double positionMs)
        {
            if (DrawWidth <= 0)
                return;

            int laneCount = getLaneCount();
            float laneHeight = getLaneHeight();

            for (int i = active.Count - 1; i >= 0; i--)
            {
                ActiveComment entry = active[i];
                double elapsed = positionMs - entry.StartTimeMs;
                double progress = elapsed / TravelDurationMs;

                float x = (float)(DrawWidth - progress * (DrawWidth + entry.Width));

                // The comment slides in from the right edge and leaves through the left one, so it
                // is only shown while at least one pixel of it is inside the view.
                if (visibleWidth(x, entry.Width) <= 0)
                {
                    commentLayer.Remove(entry.Drawable, true);
                    active.RemoveAt(i);
                    continue;
                }

                float y = top_padding + (entry.Lane % laneCount) * laneHeight;

                entry.Drawable.Position = new Vector2(x, y);
                entry.Drawable.Alpha = visibleWidth(x, entry.Width) >= minimum_visible_pixels
                    ? CommentOpacity * getFadeFactor(elapsed)
                    : 0;
            }
        }

        /// <summary>
        /// How opaque a comment is <paramref name="elapsedMs"/> after it started moving. The
        /// comment fades in after it appears and fades out before it is removed from the view.
        /// </summary>
        private float getFadeFactor(double elapsedMs)
        {
            if (!FadeComments)
                return 1;

            double fadeIn = Math.Clamp(elapsedMs / fade_duration_ms, 0, 1);
            double fadeOut = Math.Clamp((TravelDurationMs - elapsedMs) / fade_duration_ms, 0, 1);

            return (float)Math.Min(fadeIn, fadeOut);
        }

        /// <summary>
        /// The width of the comment which is currently inside the view when its left edge is at
        /// <paramref name="x"/>. Zero means the comment is completely off screen.
        /// </summary>
        private float visibleWidth(float x, float width) => Math.Min(x + width, DrawWidth) - Math.Max(x, 0);

        private int getLaneCount()
        {
            float displayHeight = DrawHeight - top_padding;

            if (displayHeight <= 0)
                return 1;

            float area = Math.Clamp(DisplayArea, 0.1f, 1f);
            return Math.Max(1, (int)(displayHeight * area / getLaneHeight()));
        }

        private float getLaneHeight() => Math.Max(1, fontSize * 1.5f + 4);

        private int findFirstIndexAtOrAfter(double timeMs)
        {
            int low = 0;
            int high = messages.Count;

            while (low < high)
            {
                int middle = low + ((high - low) / 2);

                if (messages[middle].OffsetTimeMsec < timeMs)
                    low = middle + 1;
                else
                    high = middle;
            }

            return low;
        }

        private static bool isDisplayable(LiveChatReplayMessage message)
        {
            if (message.Kind is LiveChatReplayMessageKind.ViewerEngagement or LiveChatReplayMessageKind.Unknown)
                return false;

            return !string.IsNullOrWhiteSpace(message.Text) || message.Segments.Count > 0;
        }

        private sealed class PendingComment
        {
            public NiconicoCommentDrawable Drawable { get; }
            public double StartTimeMs { get; }
            public double CreatedAtMs { get; }

            public PendingComment(NiconicoCommentDrawable drawable, double startTimeMs, double createdAtMs)
            {
                Drawable = drawable;
                StartTimeMs = startTimeMs;
                CreatedAtMs = createdAtMs;
            }
        }

        private sealed class ActiveComment
        {
            public NiconicoCommentDrawable Drawable { get; }
            public int Lane { get; }
            public double StartTimeMs { get; }
            public float Width { get; }

            public ActiveComment(NiconicoCommentDrawable drawable, int lane, double startTimeMs, float width)
            {
                Drawable = drawable;
                Lane = lane;
                StartTimeMs = startTimeMs;
                Width = width;
            }
        }
    }
}
