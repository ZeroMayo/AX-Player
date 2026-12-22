// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PrismPlayer.App.Online
{
    /// <summary>
    /// A chapter as the SponsorBlock API returns it. Chapters are submitted as segments of the <c>chapter</c> category
    /// with the <c>chapter</c> action type, and their name is carried in the <c>description</c> field.
    /// </summary>
    public sealed class SponsorBlockChapter
    {
        /// <summary>
        /// The <c>[start, end]</c> array as the API returns it.
        /// </summary>
        [JsonPropertyName(@"segment")]
        public double[] Segment { get; init; } = Array.Empty<double>();

        /// <summary>
        /// The name of the chapter. The API sends an empty string for every segment that is not a chapter.
        /// </summary>
        [JsonPropertyName(@"description")]
        public string? Description { get; init; }

        [JsonIgnore]
        public double Start => Segment.Length > 0 ? Segment[0] : 0;

        [JsonIgnore]
        public double End => Segment.Length > 1 ? Segment[1] : Start;

        public bool IsValid => Segment.Length >= 2 && End > Start && Start >= 0;
    }

    /// <summary>
    /// One entry of the chapter response. The API only returns videos whose hashed video id starts with the requested
    /// prefix, so the response can hold other videos as well.
    /// </summary>
    public sealed class SponsorBlockVideoChapters
    {
        [JsonPropertyName(@"videoID")]
        public string? VideoId { get; set; }

        [JsonPropertyName(@"segments")]
        public SponsorBlockChapter[]? Segments { get; set; }
    }

    /// <summary>
    /// Parses the chapter response of the SponsorBlock API without throwing on unexpected data.
    /// </summary>
    public static class SponsorBlockChapterParser
    {
        public static IReadOnlyList<VideoChapter> ParseChapters(string? json, string videoId)
        {
            if (string.IsNullOrWhiteSpace(json) || string.IsNullOrEmpty(videoId))
                return Array.Empty<VideoChapter>();

            try
            {
                SponsorBlockVideoChapters[]? videos = JsonSerializer.Deserialize<SponsorBlockVideoChapters[]>(json);
                SponsorBlockVideoChapters? video = videos == null ? null : Array.Find(videos, v => v.VideoId == videoId);

                if (video?.Segments == null)
                    return Array.Empty<VideoChapter>();

                var chapters = new List<VideoChapter>();

                foreach (SponsorBlockChapter chapter in video.Segments)
                {
                    if (chapter == null || !chapter.IsValid)
                        continue;

                    // A chapter without a name is still a place to jump to, it only has no tooltip to show.
                    chapters.Add(new VideoChapter
                    {
                        Start = chapter.Start,
                        Title = (chapter.Description ?? string.Empty).Trim(),
                        Source = VideoChapterSource.SponsorBlock,
                    });
                }

                chapters.Sort((a, b) => a.Start.CompareTo(b.Start));

                return chapters;
            }
            catch (JsonException)
            {
                return Array.Empty<VideoChapter>();
            }
        }
    }
}
