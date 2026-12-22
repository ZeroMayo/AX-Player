// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

namespace PrismPlayer.App.Graphics.UserInterface.NiconicoComments
{
    /// <summary>
    /// Geometry helpers for comments which travel across the view at a constant speed.
    /// </summary>
    /// <remarks>
    /// The movement model is deliberately simple: every comment crosses the view in the same
    /// amount of time, so a wider comment travels faster. Two comments can share a lane when the
    /// leading one has cleared enough room and the trailing one cannot catch up before the
    /// leading one leaves. The two checks below are derived from that constant-speed motion.
    /// </remarks>
    internal static class NiconicoCommentLayout
    {
        public const double DEFAULT_TRAVEL_DURATION_MS = 5000;

        /// <summary>
        /// Whether a comment which starts later can safely follow another comment in the same lane.
        /// </summary>
        /// <param name="leadingStartMs">Start time of the comment which is ahead.</param>
        /// <param name="leadingWidth">Width of the comment which is ahead.</param>
        /// <param name="trailingStartMs">Start time of the comment which follows.</param>
        /// <param name="trailingWidth">Width of the comment which follows.</param>
        /// <param name="viewWidth">Width the comments travel across.</param>
        /// <param name="travelDurationMs">Time a comment takes to cross the view.</param>
        /// <param name="minimumGap">Free space kept between two comments.</param>
        public static bool CanShareLane(
            double leadingStartMs,
            float leadingWidth,
            double trailingStartMs,
            float trailingWidth,
            float viewWidth,
            double travelDurationMs,
            float minimumGap)
        {
            if (travelDurationMs <= 0 || viewWidth <= 0)
                return true;

            double elapsedMs = trailingStartMs - leadingStartMs;

            if (elapsedMs < 0)
                return false;

            if (elapsedMs >= travelDurationMs)
                return true;

            // The leading comment has to be fully on screen, plus the gap, before the next one enters.
            double distanceTravelledByLeading = elapsedMs / travelDurationMs * (viewWidth + leadingWidth);

            if (distanceTravelledByLeading < leadingWidth + minimumGap)
                return false;

            // At the moment the leading comment leaves, the trailing comment must still be at least
            // one gap behind the left edge of the view.
            double trailingLeftAtLeadingExit = viewWidth
                                              - (travelDurationMs - elapsedMs) / travelDurationMs * (viewWidth + trailingWidth);

            return trailingLeftAtLeadingExit >= minimumGap;
        }
    }
}
