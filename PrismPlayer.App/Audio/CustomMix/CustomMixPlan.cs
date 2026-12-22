// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;

namespace PrismPlayer.App.Audio.CustomMix
{
    /// <summary>
    /// The timing of a single transition between two playlist videos, ready to be played.
    /// </summary>
    public sealed class CustomMixPlan
    {
        /// <summary>
        /// The length of the transition, in seconds.
        /// </summary>
        public double Duration { get; init; }

        /// <summary>
        /// How many seconds before the audible end of the outgoing video the transition starts.
        /// </summary>
        public double StartLead { get; init; }

        /// <summary>
        /// The position of the incoming video where playback starts, in seconds.
        /// </summary>
        public double IncomingStartOffset { get; init; }

        /// <summary>
        /// The silence detected at the end of the outgoing video, in seconds.
        /// </summary>
        public double OutgoingTailSilence { get; init; }

        /// <summary>
        /// The custom mix the user edited for this boundary, or <c>null</c> when the analysed crossfade is used.
        /// </summary>
        public CustomMixTransition? Transition { get; init; }

        /// <summary>
        /// Whether the plan applies effects the user added to one of the tracks.
        /// </summary>
        public bool HasCustomEffects => Transition != null;

        /// <summary>
        /// Creates a plan from a custom mix transition the user edited.
        /// </summary>
        /// <param name="transition">The transition.</param>
        /// <param name="outgoingDuration">The length of the outgoing video, in seconds.</param>
        /// <param name="outgoingTailSilence">The silence detected at the end of the outgoing video, in seconds.</param>
        /// <param name="trimSilence">Whether the silence at the end of the outgoing video is skipped.</param>
        public static CustomMixPlan FromTransition(CustomMixTransition transition, double outgoingDuration, double outgoingTailSilence, bool trimSilence)
        {
            outgoingDuration = Math.Max(0, outgoingDuration);

            double tailSilence = trimSilence
                ? Math.Clamp(outgoingTailSilence, 0, Math.Max(0, outgoingDuration - 0.5))
                : 0;

            double audibleDuration = Math.Max(0.5, outgoingDuration - tailSilence);

            double duration = Math.Clamp(transition.TransitionDuration, CustomMixTransition.MIN_DURATION, CustomMixTransition.MAX_DURATION);
            double startLead = Math.Clamp(transition.TransitionStart, CustomMixTransition.MIN_DURATION, CustomMixTransition.MAX_START);

            // Neither the lead time nor the overlap can outlive the audio that is left of the outgoing video.
            startLead = Math.Min(startLead, audibleDuration);
            duration = Math.Min(duration, startLead);

            return new CustomMixPlan
            {
                Duration = Math.Max(CustomMixTransition.MIN_DURATION / 2, duration),
                StartLead = Math.Max(CustomMixTransition.MIN_DURATION / 2, startLead),
                IncomingStartOffset = Math.Max(0, transition.IncomingStartOffset),
                OutgoingTailSilence = tailSilence,
                Transition = transition,
            };
        }

        /// <summary>
        /// Creates a plan from the crossfade that was analysed for the boundary.
        /// </summary>
        public static CustomMixPlan FromCrossfadePlan(CrossfadePlan plan)
        {
            return new CustomMixPlan
            {
                Duration = plan.Duration,
                StartLead = plan.Duration,
                IncomingStartOffset = plan.IncomingStartOffset,
                OutgoingTailSilence = plan.OutgoingTailSilence,
                Transition = null,
            };
        }
    }
}
