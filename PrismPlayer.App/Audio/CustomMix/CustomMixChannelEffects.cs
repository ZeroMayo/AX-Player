// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

namespace PrismPlayer.App.Audio.CustomMix
{
    /// <summary>
    /// The two tracks a custom mix transition blends together.
    /// </summary>
    public enum CustomMixChannel
    {
        /// <summary>
        /// The video that is playing when the transition starts.
        /// </summary>
        Outgoing,

        /// <summary>
        /// The video that takes over when the transition ends.
        /// </summary>
        Incoming,
    }

    /// <summary>
    /// The effects of a single track of a custom mix transition.
    /// </summary>
    /// <remarks>
    /// Every effect of <see cref="CustomMixEffectType"/> can be added once per track.
    /// </remarks>
    public sealed class CustomMixChannelEffects
    {
        /// <summary>
        /// The track these effects belong to.
        /// </summary>
        public CustomMixChannel Channel { get; set; }

        /// <summary>
        /// The curves of the effects that were added to the track.
        /// </summary>
        public List<CustomMixCurve> Curves { get; set; } = new List<CustomMixCurve>();

        /// <summary>
        /// Creates a track without any audible effect.
        /// </summary>
        public static CustomMixChannelEffects CreateDefault(CustomMixChannel channel)
        {
            CustomMixChannelEffects effects = new CustomMixChannelEffects { Channel = channel };

            // Both tracks always carry a volume curve: it is what makes the transition a crossfade, and the
            // other effects are blended towards it.
            effects.Curves.Add(channel == CustomMixChannel.Outgoing
                ? CustomMixCurve.CreateRamp(CustomMixEffectType.Volume, 1, 0)
                : CustomMixCurve.CreateRamp(CustomMixEffectType.Volume, 0, 1));

            return effects;
        }

        /// <summary>
        /// The curve of the given effect, or <c>null</c> when the effect was not added to the track.
        /// </summary>
        public CustomMixCurve? GetCurve(CustomMixEffectType type)
        {
            if (Curves == null)
                return null;

            foreach (CustomMixCurve curve in Curves)
            {
                if (curve != null && curve.Effect == type)
                    return curve;
            }

            return null;
        }

        /// <summary>
        /// Whether the effect was added to the track.
        /// </summary>
        public bool HasEffect(CustomMixEffectType type) => GetCurve(type) != null;

        /// <summary>
        /// Adds the given effect to the track and returns its curve. An effect that is already present is
        /// returned as it is, so adding the same effect twice never drops the curve the user edited.
        /// </summary>
        public CustomMixCurve AddEffect(CustomMixEffectType type)
        {
            Curves ??= new List<CustomMixCurve>();

            CustomMixCurve? existing = GetCurve(type);

            if (existing != null)
            {
                existing.Enabled = true;
                return existing;
            }

            // The volume curve can not be removed, so it is re-added as an inactive effect.
            CustomMixCurve curve = CustomMixCurve.CreateConstant(type, CustomMixEffectRanges.GetNeutralValue(type), type == CustomMixEffectType.Volume);

            Curves.Add(curve);

            return curve;
        }

        /// <summary>
        /// Removes the given effect from the track. The volume of a track is part of the crossfade itself, so it
        /// can not be removed.
        /// </summary>
        /// <returns><c>true</c> if an effect was removed.</returns>
        public bool RemoveEffect(CustomMixEffectType type)
        {
            if (type == CustomMixEffectType.Volume || Curves == null)
                return false;

            int removed = Curves.RemoveAll(curve => curve != null && curve.Effect == type);

            return removed > 0;
        }

        /// <summary>
        /// Whether any effect of the track changes the audio.
        /// </summary>
        public bool HasActiveEffects() => Curves != null && Curves.Any(curve => curve != null && curve.Enabled);

        /// <summary>
        /// Makes sure every curve of the track is valid and that the volume curve exists.
        /// </summary>
        public void Normalize()
        {
            Curves ??= new List<CustomMixCurve>();

            Curves.RemoveAll(curve => curve == null);

            List<CustomMixCurve> curves = new List<CustomMixCurve>(Curves.Count);

            foreach (CustomMixCurve curve in Curves)
            {
                // An effect may only appear once per track; the first entry wins.
                if (curves.Any(existing => existing.Effect == curve.Effect))
                    continue;

                curve.Normalize();
                curves.Add(curve);
            }

            Curves = curves;

            if (!HasEffect(CustomMixEffectType.Volume))
                Curves.Insert(0, CustomMixCurve.CreateRamp(CustomMixEffectType.Volume, Channel == CustomMixChannel.Outgoing ? 1 : 0, Channel == CustomMixChannel.Outgoing ? 0 : 1));
        }

        /// <summary>
        /// Creates a copy of these effects that can be edited independently.
        /// </summary>
        public CustomMixChannelEffects Clone()
        {
            return new CustomMixChannelEffects
            {
                Channel = Channel,
                Curves = Curves == null ? new List<CustomMixCurve>() : Curves.Where(curve => curve != null).Select(curve => curve.Clone()).ToList(),
            };
        }
    }
}
