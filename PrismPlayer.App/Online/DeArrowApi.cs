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
    /// The models of the branding (DeArrow) endpoint of the SponsorBlock API.
    /// </summary>
    internal static class DeArrowApi
    {
        internal sealed class BrandingResponse
        {
            [JsonPropertyName(@"titles")]
            public List<TitleSubmission>? Titles { get; set; }

            [JsonPropertyName(@"thumbnails")]
            public List<ThumbnailSubmission>? Thumbnails { get; set; }
        }

        internal sealed class TitleSubmission
        {
            [JsonPropertyName(@"title")]
            public string? Title { get; set; }

            [JsonPropertyName(@"original")]
            public bool Original { get; set; }

            [JsonPropertyName(@"votes")]
            [JsonConverter(typeof(VotesConverter))]
            public int Votes { get; set; }

            [JsonPropertyName(@"downvotes")]
            [JsonConverter(typeof(VotesConverter))]
            public int Downvotes { get; set; }

            [JsonPropertyName(@"locked")]
            public bool Locked { get; set; }
        }

        internal sealed class ThumbnailSubmission
        {
            [JsonPropertyName(@"timestamp")]
            public double? Timestamp { get; set; }

            [JsonPropertyName(@"original")]
            public bool Original { get; set; }

            [JsonPropertyName(@"votes")]
            [JsonConverter(typeof(VotesConverter))]
            public int Votes { get; set; }

            [JsonPropertyName(@"downvotes")]
            [JsonConverter(typeof(VotesConverter))]
            public int Downvotes { get; set; }

            [JsonPropertyName(@"locked")]
            public bool Locked { get; set; }
        }

        /// <summary>
        /// The score of a submission is a number that may be missing, and older entries may write it as a
        /// boolean. A malformed score must not fail the whole response.
        /// </summary>
        internal sealed class VotesConverter : JsonConverter<int>
        {
            public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            {
                switch (reader.TokenType)
                {
                    case JsonTokenType.Number:
                        return reader.TryGetInt32(out int value) ? value : (int)reader.GetDouble();

                    case JsonTokenType.String:
                        return int.TryParse(reader.GetString(), out int parsed) ? parsed : 0;

                    case JsonTokenType.True:
                        return 1;

                    default:
                        return 0;
                }
            }

            public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options) => writer.WriteNumberValue(value);
        }
    }
}
