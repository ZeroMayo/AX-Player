// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using osu.Framework.Logging;

namespace PrismPlayer.App.Audio.CustomMix
{
    /// <summary>
    /// A transition between two videos of the playlist that the user mixed themselves.
    /// </summary>
    /// <remarks>
    /// A custom mix replaces the analysed smart crossfade of the boundary it belongs to: it controls when the
    /// transition starts, how long both videos overlap, where the incoming video starts playing and how the
    /// audio of both tracks is shaped while they overlap.
    /// </remarks>
    public sealed class CustomMixTransition
    {
        /// <summary>
        /// The format version of the stored and exported JSON.
        /// </summary>
        public const int CURRENT_VERSION = 1;

        /// <summary>
        /// The shortest overlap a transition can have.
        /// </summary>
        public const double MIN_DURATION = 0.5;

        /// <summary>
        /// The longest overlap a transition can have: sixteen bars.
        /// </summary>
        public const double MAX_DURATION = (double)CustomMixBarLength.SixteenBars * CustomMixBars.SECONDS_PER_BAR;

        /// <summary>
        /// The latest point before the end of the outgoing video at which a transition can start.
        /// </summary>
        public const double MAX_START = 60;

        /// <summary>
        /// The latest position of the incoming video the transition can start playing from.
        /// </summary>
        public const double MAX_INCOMING_START_OFFSET = 600;

        /// <summary>
        /// The bar length of a transition that was never edited.
        /// </summary>
        public const CustomMixBarLength DEFAULT_BARS = CustomMixBarLength.FourBars;

        /// <summary>
        /// The overlap of a transition that was never edited, in seconds.
        /// </summary>
        public const double DEFAULT_DURATION = (double)CustomMixBarLength.FourBars * CustomMixBars.SECONDS_PER_BAR;

        /// <summary>
        /// The format version this transition was stored with.
        /// </summary>
        public int Version { get; set; } = CURRENT_VERSION;

        /// <summary>
        /// The id of the video the transition starts from.
        /// </summary>
        public string OutgoingVideoId { get; set; } = string.Empty;

        /// <summary>
        /// The id of the video the transition goes to.
        /// </summary>
        public string IncomingVideoId { get; set; } = string.Empty;

        /// <summary>
        /// Whether the transition is used while the playlist is playing.
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// How many seconds before the audible end of the outgoing video the transition starts.
        /// </summary>
        /// <remarks>
        /// This is the point at which the incoming video starts playing and the effects begin.
        /// </remarks>
        public double TransitionStart { get; set; } = DEFAULT_DURATION;

        /// <summary>
        /// How long both videos overlap, counted in bars.
        /// </summary>
        /// <remarks>
        /// The bars are what the user picks in the editor. The value is stored in the JSON next to the duration,
        /// so a transition stays on the beat when it is loaded again.
        /// </remarks>
        public CustomMixBarLength Bars { get; set; } = DEFAULT_BARS;

        /// <summary>
        /// How long both videos overlap, in seconds. This follows <see cref="Bars"/>.
        /// </summary>
        public double TransitionDuration => Math.Clamp(CustomMixBars.ToSeconds(Bars), MIN_DURATION, MAX_DURATION);

        /// <summary>
        /// The position of the incoming video where playback starts, in seconds.
        /// </summary>
        public double IncomingStartOffset { get; set; }

        /// <summary>
        /// The effects of the outgoing track.
        /// </summary>
        public CustomMixChannelEffects Outgoing { get; set; } = CustomMixChannelEffects.CreateDefault(CustomMixChannel.Outgoing);

        /// <summary>
        /// The effects of the incoming track.
        /// </summary>
        public CustomMixChannelEffects Incoming { get; set; } = CustomMixChannelEffects.CreateDefault(CustomMixChannel.Incoming);

        /// <summary>
        /// Whether the transition changes the audio beyond the plain crossfade of both volumes.
        /// </summary>
        [JsonIgnore]
        public bool HasEffects => hasActiveEffects(Outgoing) || hasActiveEffects(Incoming);

        /// <summary>
        /// The effects of the given track.
        /// </summary>
        public CustomMixChannelEffects GetChannel(CustomMixChannel channel)
        {
            CustomMixChannelEffects? effects = channel == CustomMixChannel.Outgoing ? Outgoing : Incoming;

            if (effects == null)
            {
                effects = CustomMixChannelEffects.CreateDefault(channel);

                if (channel == CustomMixChannel.Outgoing)
                    Outgoing = effects;
                else
                    Incoming = effects;
            }

            effects.Channel = channel;
            return effects;
        }

        /// <summary>
        /// Whether both video ids are set, which is what makes a transition usable.
        /// </summary>
        public bool HasVideoIds => !string.IsNullOrEmpty(OutgoingVideoId) && !string.IsNullOrEmpty(IncomingVideoId);

        /// <summary>
        /// Whether the given boundary of the playlist is the one this transition belongs to.
        /// </summary>
        public bool Matches(string outgoingVideoId, string incomingVideoId)
            => string.Equals(OutgoingVideoId, outgoingVideoId, StringComparison.Ordinal)
               && string.Equals(IncomingVideoId, incomingVideoId, StringComparison.Ordinal);

        /// <summary>
        /// Creates the transition of a playlist boundary with the default crossfade.
        /// </summary>
        public static CustomMixTransition CreateDefault(string outgoingVideoId, string incomingVideoId, CustomMixBarLength bars = DEFAULT_BARS)
        {
            if (!CustomMixBars.IsDefined(bars))
                bars = DEFAULT_BARS;

            double duration = Math.Clamp(CustomMixBars.ToSeconds(bars), MIN_DURATION, MAX_DURATION);

            return new CustomMixTransition
            {
                OutgoingVideoId = outgoingVideoId ?? string.Empty,
                IncomingVideoId = incomingVideoId ?? string.Empty,
                Bars = bars,
                TransitionStart = duration,
                Outgoing = CustomMixChannelEffects.CreateDefault(CustomMixChannel.Outgoing),
                Incoming = CustomMixChannelEffects.CreateDefault(CustomMixChannel.Incoming),
            };
        }

        /// <summary>
        /// Clamps every value into its valid range and makes sure both tracks hold valid curves.
        /// </summary>
        public void Normalize()
        {
            Version = Math.Max(CURRENT_VERSION, Version);
            OutgoingVideoId ??= string.Empty;
            IncomingVideoId ??= string.Empty;

            if (!CustomMixBars.IsDefined(Bars))
                Bars = DEFAULT_BARS;

            TransitionStart = Math.Clamp(TransitionStart, MIN_DURATION, MAX_START);
            IncomingStartOffset = Math.Clamp(IncomingStartOffset, 0, MAX_INCOMING_START_OFFSET);

            // The overlap can never be longer than the lead time it starts from, otherwise the transition would
            // outlive the video it fades out of. The start is moved back instead of shortening the bars, so the
            // transition keeps the length the user picked.
            TransitionStart = Math.Clamp(Math.Max(TransitionStart, TransitionDuration), MIN_DURATION, MAX_START);

            Outgoing ??= CustomMixChannelEffects.CreateDefault(CustomMixChannel.Outgoing);
            Incoming ??= CustomMixChannelEffects.CreateDefault(CustomMixChannel.Incoming);
            Outgoing.Channel = CustomMixChannel.Outgoing;
            Incoming.Channel = CustomMixChannel.Incoming;

            Outgoing.Normalize();
            Incoming.Normalize();
        }

        /// <summary>
        /// Creates a copy of this transition that can be edited independently.
        /// </summary>
        public CustomMixTransition Clone()
        {
            return new CustomMixTransition
            {
                Version = Version,
                OutgoingVideoId = OutgoingVideoId,
                IncomingVideoId = IncomingVideoId,
                Enabled = Enabled,
                TransitionStart = TransitionStart,
                Bars = Bars,
                IncomingStartOffset = IncomingStartOffset,
                Outgoing = Outgoing?.Clone() ?? CustomMixChannelEffects.CreateDefault(CustomMixChannel.Outgoing),
                Incoming = Incoming?.Clone() ?? CustomMixChannelEffects.CreateDefault(CustomMixChannel.Incoming),
            };
        }

        /// <summary>
        /// Writes the transition as indented JSON, which is what the editor can save and what another player can load.
        /// </summary>
        public string ToJson() => JsonSerializer.Serialize(this, SerializerOptions);

        /// <summary>
        /// Reads a transition from JSON.
        /// </summary>
        /// <returns><c>null</c> when the text is not a valid transition.</returns>
        public static CustomMixTransition? FromJson(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;

            try
            {
                CustomMixTransition? transition = JsonSerializer.Deserialize<CustomMixTransition>(json, SerializerOptions);

                if (transition == null)
                    return null;

                // A transition that was stored before the length became a bar count only holds its duration in
                // seconds. It is moved onto the closest bar count so it keeps a musical length.
                double? legacyDuration = readLegacyDuration(json);

                if (legacyDuration.HasValue)
                    transition.Bars = CustomMixBars.FromSeconds(legacyDuration.Value);

                transition.Normalize();
                return transition;
            }
            catch (Exception e) when (e is JsonException or NotSupportedException or ArgumentException)
            {
                Logger.Error(e, "Failed to read a custom mix transition from JSON.");
                return null;
            }
        }

        /// <summary>
        /// The options used to (de)serialise a transition. Enums are written as names so the JSON stays readable.
        /// </summary>
        public static readonly JsonSerializerOptions SerializerOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            Converters = { new JsonStringEnumConverter() },
        };

        /// <summary>
        /// The duration a transition that was stored before the length became a bar count carries, in seconds.
        /// </summary>
        /// <returns><c>null</c> when the JSON has a bar count or no duration.</returns>
        private static double? readLegacyDuration(string json)
        {
            try
            {
                using (JsonDocument document = JsonDocument.Parse(json))
                {
                    if (document.RootElement.ValueKind != JsonValueKind.Object)
                        return null;

                    if (document.RootElement.TryGetProperty(nameof(Bars), out _))
                        return null;

                    if (document.RootElement.TryGetProperty(nameof(TransitionDuration), out JsonElement duration) && duration.TryGetDouble(out double seconds))
                        return seconds;

                    return null;
                }
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static bool hasActiveEffects(CustomMixChannelEffects? effects)
        {
            if (effects == null)
                return false;

            foreach (CustomMixCurve curve in effects.Curves)
            {
                if (curve != null && curve.Enabled)
                    return true;
            }

            return false;
        }
    }
}
