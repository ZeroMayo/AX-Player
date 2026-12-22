// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using PrismPlayer.App.Localisation;

namespace PrismPlayer.App.Online
{
    /// <summary>
    /// What the player should do while inside a SponsorBlock segment.
    /// </summary>
    public enum SponsorBlockActionType
    {
        /// <summary>
        /// Jump over the segment. Only relevant for video, since the audio and the video are separate tracks.
        /// </summary>
        Skip,

        /// <summary>
        /// Play the segment, but without audio (or video).
        /// </summary>
        Mute,

        /// <summary>
        /// The whole video is of this category, so there is nothing the player could skip to.
        /// </summary>
        Full,
    }

    public interface ISponsorBlockSegment
    {
        SponsorBlockCategory Category { get; }

        SponsorBlockActionType ActionType { get; }

        /// <summary>
        /// Start of the segment, in seconds. Never negative.
        /// </summary>
        double Start { get; }

        /// <summary>
        /// End of the segment, in seconds.
        /// </summary>
        double End { get; }

        double Duration => Math.Max(0, End - Start);

        /// <summary>
        /// Whether the player should jump over this segment rather than merely mute it.
        /// </summary>
        /// <remarks>
        /// Only segments the community confirmed as a skip (rather than a mute) are jumped over. Mute segments are
        /// kept muted so that the player does not send the viewer past the part of the video they chose to watch.
        /// </remarks>
        bool ShouldSkip => ActionType == SponsorBlockActionType.Skip;

        bool Contains(double position) => position >= Start && position < End;
    }

    public sealed class SponsorBlockSegment : ISponsorBlockSegment
    {
        /// <summary>
        /// The category the API named, exactly as it was sent. Kept as a string so that a category this build does not
        /// know about (or a segment without one) can be recognised and ignored instead of failing the whole response.
        /// </summary>
        [JsonPropertyName(@"category")]
        public string? ApiCategory { get; init; }

        /// <summary>
        /// The category of this segment, or <c>null</c> when the API named a category this build does not know about.
        /// </summary>
        [JsonIgnore]
        public SponsorBlockCategory? Category => SponsorBlockCategoryExtensions.FromApiValue(ApiCategory);

        /// <summary>
        /// A synthetic instance, used when a segment is created somewhere other than from an API response.
        /// </summary>
        [JsonIgnore]
        internal SponsorBlockCategory? ExplicitCategory { get; init; }

        [JsonIgnore]
        public SponsorBlockActionType ActionType => ExplicitActionType ?? (ApiActionType == @"mute" ? SponsorBlockActionType.Mute
                                                                         : ApiActionType == @"full" ? SponsorBlockActionType.Full
                                                                         : SponsorBlockActionType.Skip);

        /// <summary>
        /// The action the API named, exactly as it was sent. Kept as a string so that a missing or unknown action does not
        /// fail the whole response. <c>full</c> segments cover the whole video, so they only make sense when muted.
        /// </summary>
        [JsonPropertyName(@"actionType")]
        public string? ApiActionType { get; init; }

        [JsonIgnore]
        internal SponsorBlockActionType? ExplicitActionType { get; init; }

        /// <summary>
        /// The <c>[start, end]</c> array as the API returns it.
        /// </summary>
        [JsonIgnore]
        public double Start => Segment.Length > 0 ? Segment[0] : 0;

        [JsonIgnore]
        public double End => Segment.Length > 1 ? Segment[1] : Start;

        public double Duration => Math.Max(0, End - Start);

        public bool ShouldSkip => ActionType == SponsorBlockActionType.Skip;

        public bool Contains(double position) => position >= Start && position < End;

        /// <summary>
        /// Raw segment bounds, in seconds. Stored as an array so that a segment with missing or extra bounds can still be read.
        /// </summary>
        [JsonPropertyName(@"segment")]
        public double[] Segment { get; init; } = Array.Empty<double>();

        [JsonPropertyName(@"UUID")]
        public string? Uuid { get; init; }

        public string? Description { get; init; }

        public bool IsValid => Category != null && Segment.Length >= 2 && End > Start && Start >= 0;

        SponsorBlockCategory ISponsorBlockSegment.Category => Category ?? SponsorBlockCategory.Sponsor;
    }

    /// <summary>
    /// One entry of the API response. The API only returns videos whose hashed video id starts with the requested prefix.
    /// </summary>
    public sealed class SponsorBlockVideoSegments
    {
        [JsonPropertyName(@"videoID")]
        public string? VideoId { get; set; }

        [JsonPropertyName(@"segments")]
        public SponsorBlockSegment[]? Segments { get; set; }
    }

    /// <summary>
    /// Parses SponsorBlock API responses without throwing on unexpected data.
    /// </summary>
    public static class SponsorBlockParser
    {
        public static IReadOnlyList<SponsorBlockSegment> ParseSegments(string? json, string videoId)
        {
            if (string.IsNullOrWhiteSpace(json) || string.IsNullOrEmpty(videoId))
                return Array.Empty<SponsorBlockSegment>();

            try
            {
                SponsorBlockVideoSegments[]? videos = JsonSerializer.Deserialize<SponsorBlockVideoSegments[]>(json);
                SponsorBlockVideoSegments? video = videos == null ? null : Array.Find(videos, v => v.VideoId == videoId);

                if (video?.Segments == null)
                    return Array.Empty<SponsorBlockSegment>();

                return Array.FindAll(video.Segments, s => s != null && s.IsValid);
            }
            catch (JsonException)
            {
                return Array.Empty<SponsorBlockSegment>();
            }
        }
    }
}
