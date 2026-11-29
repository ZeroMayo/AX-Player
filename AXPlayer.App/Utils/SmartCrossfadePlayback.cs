// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

namespace AXPlayer.App.Utils
{
    /// <summary>
    /// Decides how the smart crossfade handles the incoming track when the outgoing track is no longer playing.
    /// </summary>
    public static class SmartCrossfadePlayback
    {
        /// <summary>
        /// Whether the crossfade should complete instead of pausing the incoming track.
        /// </summary>
        /// <param name="outgoingReachedEnd">Whether the outgoing track reached its end.</param>
        /// <param name="sourceSwitched">
        /// Whether the incoming track already became the current source, which happens at the midpoint of the fade.
        /// </param>
        /// <remarks>
        /// Pausing the incoming track is only correct while it is a preloaded preview that follows a paused or
        /// seeking outgoing track. Once it is the current source, pausing it stops the video the user is watching,
        /// so the transition is completed instead. The same applies when the outgoing track reached its end,
        /// where there is nothing left to fade out of.
        /// </remarks>
        public static bool ShouldCompleteTransition(bool outgoingReachedEnd, bool sourceSwitched)
            => outgoingReachedEnd || sourceSwitched;
    }
}
