// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace PrismPlayer.App.Online
{
    /// <summary>
    /// Where a chapter of a video was reported.
    /// </summary>
    public enum VideoChapterSource
    {
        /// <summary>
        /// A timestamp of the video description, for example <c>0:10 [챕터 이름]</c>.
        /// </summary>
        Description,

        /// <summary>
        /// A chapter segment submitted to SponsorBlock.
        /// </summary>
        SponsorBlock,
    }

    /// <summary>
    /// A point of the video the viewer can jump to, unlike a segment, which is a part that is skipped.
    /// </summary>
    public sealed class VideoChapter
    {
        /// <summary>
        /// Where the chapter starts, in seconds. Never negative.
        /// </summary>
        public double Start { get; init; }

        /// <summary>
        /// The name of the chapter, as the description or SponsorBlock gives it. Never <c>null</c>, but can be empty when
        /// SponsorBlock holds a chapter without a title.
        /// </summary>
        public string Title { get; init; } = string.Empty;

        public VideoChapterSource Source { get; init; }

        public override string ToString() => $@"{Title} ({Start.ToString("0.##", CultureInfo.InvariantCulture)}s)";
    }

    public static class VideoChapterParser
    {
        /// <summary>
        /// A line of the description that names a chapter. The timestamp has to come first, so that the timestamps that
        /// appear in the middle of a sentence (where a description talks about a part of the video) are not mistaken for
        /// chapters. The name can be wrapped in the brackets descriptions commonly use.
        /// </summary>
        private static readonly Regex chapter_line_pattern = new Regex(
            @"^[ \t]*(?:[-*\u2022\u00b7][ \t]*)?[\[\uff08\u3010(]?[ \t]*(?<time>\d{1,3}:\d{2}(?::\d{2})?)[ \t]*[\]\uff09\u3011)]?[ \t]*(?<title>.*)$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        /// <summary>
        /// Chapters of a description need at least this many timestamps. A lone timestamp is a link into the video
        /// rather than a list of chapters.
        /// </summary>
        private const int minimum_description_chapters = 2;

        /// <summary>
        /// How far a SponsorBlock chapter can be from a chapter of the description and still be the same chapter.
        /// </summary>
        private const double merge_tolerance = 1;

        /// <summary>
        /// Reads the chapters of a video description, for example: <c>0:10 [챕터 이름]</c>.
        /// Timestamps that do not increase are ignored, since neither the description nor a seek bar can go backwards.
        /// </summary>
        public static IReadOnlyList<VideoChapter> ParseDescription(string? description)
        {
            var chapters = new List<VideoChapter>();

            if (string.IsNullOrEmpty(description))
                return chapters;

            double lastStart = double.NegativeInfinity;

            foreach (string line in description.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
            {
                Match match = chapter_line_pattern.Match(line);

                if (!match.Success)
                    continue;

                double? start = ParseTimestamp(match.Groups[@"time"].Value);

                if (start == null || start.Value <= lastStart)
                    continue;

                string title = cleanTitle(match.Groups[@"title"].Value);

                if (title.Length == 0)
                    continue;

                chapters.Add(new VideoChapter
                {
                    Start = start.Value,
                    Title = title,
                    Source = VideoChapterSource.Description,
                });

                lastStart = start.Value;
            }

            return chapters.Count >= minimum_description_chapters ? chapters : new List<VideoChapter>();
        }

        /// <summary>
        /// Combines the chapters of both sources into one list in playback order.
        /// </summary>
        public static IReadOnlyList<VideoChapter> Merge(IReadOnlyList<VideoChapter>? descriptionChapters, IReadOnlyList<VideoChapter>? sponsorBlockChapters)
        {
            var merged = new List<VideoChapter>(descriptionChapters ?? Array.Empty<VideoChapter>());

            foreach (VideoChapter chapter in sponsorBlockChapters ?? Array.Empty<VideoChapter>())
            {
                int index = merged.FindIndex(existing => Math.Abs(existing.Start - chapter.Start) <= merge_tolerance);

                if (index < 0)
                {
                    merged.Add(chapter);
                    continue;
                }

                // Both sources describe the same chapter. SponsorBlock is curated, so its point wins, but a chapter
                // submitted without a title keeps the name the description gave it.
                merged[index] = string.IsNullOrWhiteSpace(chapter.Title)
                    ? new VideoChapter { Start = chapter.Start, Title = merged[index].Title, Source = chapter.Source }
                    : chapter;
            }

            merged.Sort((a, b) => a.Start.CompareTo(b.Start));

            return merged;
        }

        /// <summary>
        /// Parses <c>m:ss</c> and <c>h:mm:ss</c> into seconds. Anything else (including a negative or overflowing value)
        /// returns <c>null</c>.
        /// </summary>
        public static double? ParseTimestamp(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return null;

            string[] parts = value.Trim().Split(':');

            if (parts.Length is < 2 or > 3)
                return null;

            int total = 0;

            foreach (string part in parts)
            {
                // NumberStyles.None rejects the signs and the separators a description could otherwise sneak in.
                if (part.Length == 0 || !int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out int number))
                    return null;

                total = (total * 60) + number;
            }

            return total;
        }

        /// <summary>
        /// Removes the separators and the brackets descriptions put around a chapter name.
        /// </summary>
        private static string cleanTitle(string title)
        {
            string cleaned = title.Trim().TrimStart('-', '\u2013', '\u2014', ':', '|', '\u2022', '\u00b7').Trim();

            if (cleaned.Length >= 2 && isBracketPair(cleaned[0], cleaned[^1]))
                cleaned = cleaned[1..^1].Trim();

            return cleaned;
        }

        private static bool isBracketPair(char opening, char closing)
            => (opening, closing) switch
            {
                ('[', ']') => true,
                ('(', ')') => true,
                ('\uff08', '\uff09') => true,
                ('\u3010', '\u3011') => true,
                _ => false,
            };
    }
}
