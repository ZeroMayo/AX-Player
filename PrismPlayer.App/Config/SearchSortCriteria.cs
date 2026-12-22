// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using PrismPlayer.App.Localisation;
using osu.Framework.Localisation;

namespace PrismPlayer.App.Config
{
    public enum SearchSortCriteria
    {
        [LocalisableDescription(typeof(AXPlayerStrings), nameof(AXPlayerStrings.CommentsSortNewest))]
        Date,

        [LocalisableDescription(typeof(AXPlayerStrings), nameof(AXPlayerStrings.SearchSortRelevance))]
        Relevance,

        [LocalisableDescription(typeof(AXPlayerStrings), nameof(AXPlayerStrings.SearchSortAlphabet))]
        Alphabet,
    }
}
