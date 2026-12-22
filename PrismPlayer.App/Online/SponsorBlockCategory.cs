// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using PrismPlayer.App.Localisation;
using osu.Framework.Localisation;

namespace PrismPlayer.App.Online
{
    /// <summary>
    /// A category of SponsorBlock segments, as named by the SponsorBlock API.
    /// </summary>
    public enum SponsorBlockCategory
    {
        Sponsor,
        SelfPromo,
        Interaction,
        Intro,
        Outro,
        Preview,
        Filler,
        MusicOfftopic,
        PoiHighlight,
    }

    public static class SponsorBlockCategoryExtensions
    {
        /// <summary>
        /// Every category in the order they are offered to the user.
        /// </summary>
        public static readonly IReadOnlyList<SponsorBlockCategory> ALL =
            Enum.GetValues<SponsorBlockCategory>().Where(c => c != SponsorBlockCategory.PoiHighlight).ToArray();

        /// <summary>
        /// The names used by the SponsorBlock API in the <c>category</c> field and the <c>categories</c> query parameter.
        /// </summary>
        /// <remarks>
        /// Kept in the app rather than in the resources, since these strings are sent to and parsed from the API.
        /// </remarks>
        public static string ToApiValue(this SponsorBlockCategory category) => category switch
        {
            SponsorBlockCategory.Sponsor => @"sponsor",
            SponsorBlockCategory.SelfPromo => @"selfpromo",
            SponsorBlockCategory.Interaction => @"interaction",
            SponsorBlockCategory.Intro => @"intro",
            SponsorBlockCategory.Outro => @"outro",
            SponsorBlockCategory.Preview => @"preview",
            SponsorBlockCategory.Filler => @"filler",
            SponsorBlockCategory.MusicOfftopic => @"music_offtopic",
            SponsorBlockCategory.PoiHighlight => @"poi_highlight",
            _ => throw new ArgumentOutOfRangeException(nameof(category), category, null),
        };

        /// <summary>
        /// Parses an API category name. Unknown categories (added by the API after this app was built) return <c>null</c>.
        /// </summary>
        public static SponsorBlockCategory? FromApiValue(string? value)
        {
            foreach (SponsorBlockCategory category in Enum.GetValues<SponsorBlockCategory>())
            {
                if (string.Equals(category.ToApiValue(), value, StringComparison.OrdinalIgnoreCase))
                    return category;
            }

            return null;
        }

        /// <summary>
        /// The categories selected in the configuration, in the order they are offered to the user.
        /// </summary>
        public static SponsorBlockCategory[] ParseCategories(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return Array.Empty<SponsorBlockCategory>();

            var categories = new HashSet<SponsorBlockCategory>();

            foreach (string name in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                SponsorBlockCategory? category = FromApiValue(name);

                if (category != null && category != SponsorBlockCategory.PoiHighlight)
                    categories.Add(category.Value);
            }

            return ALL.Where(categories.Contains).ToArray();
        }

        /// <summary>
        /// Serialises categories for the configuration. <see cref="ParseCategories"/> reads the result back.
        /// </summary>
        public static string FormatCategories(IEnumerable<SponsorBlockCategory> categories)
            => string.Join(@",", categories.Select(c => c.ToApiValue()));

        public static LocalisableString GetLocalisableName(this SponsorBlockCategory category) => category switch
        {
            SponsorBlockCategory.Sponsor => AXPlayerStrings.SponsorBlockCategorySponsor,
            SponsorBlockCategory.SelfPromo => AXPlayerStrings.SponsorBlockCategorySelfPromo,
            SponsorBlockCategory.Interaction => AXPlayerStrings.SponsorBlockCategoryInteraction,
            SponsorBlockCategory.Intro => AXPlayerStrings.SponsorBlockCategoryIntro,
            SponsorBlockCategory.Outro => AXPlayerStrings.SponsorBlockCategoryOutro,
            SponsorBlockCategory.Preview => AXPlayerStrings.SponsorBlockCategoryPreview,
            SponsorBlockCategory.Filler => AXPlayerStrings.SponsorBlockCategoryFiller,
            SponsorBlockCategory.MusicOfftopic => AXPlayerStrings.SponsorBlockCategoryMusicOfftopic,
            SponsorBlockCategory.PoiHighlight => AXPlayerStrings.SponsorBlockCategoryPoiHighlight,
            _ => throw new ArgumentOutOfRangeException(nameof(category), category, null),
        };
    }
}
