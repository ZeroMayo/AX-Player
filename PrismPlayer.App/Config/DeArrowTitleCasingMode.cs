// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using PrismPlayer.App.Localisation;
using PrismPlayer.App.Online;
using osu.Framework.Localisation;

namespace PrismPlayer.App.Config
{
    /// <summary>
    /// How the original YouTube title is shown when the DeArrow community did not submit a title for a video.
    /// </summary>
    public enum DeArrowTitleCasingMode
    {
        [LocalisableDescription(typeof(AXPlayerStrings), nameof(AXPlayerStrings.DeArrowTitleCasingOriginal))]
        Original,

        [LocalisableDescription(typeof(AXPlayerStrings), nameof(AXPlayerStrings.DeArrowTitleCasingTitleCase))]
        TitleCase,

        [LocalisableDescription(typeof(AXPlayerStrings), nameof(AXPlayerStrings.DeArrowTitleCasingSentenceCase))]
        SentenceCase,

        [LocalisableDescription(typeof(AXPlayerStrings), nameof(AXPlayerStrings.DeArrowTitleCasingLowerCase))]
        LowerCase,
    }

    public static class DeArrowTitleCasingModeExtensions
    {
        public static DeArrowTitleCasing ToTitleCasing(this DeArrowTitleCasingMode mode) => mode switch
        {
            DeArrowTitleCasingMode.Original => DeArrowTitleCasing.Original,
            DeArrowTitleCasingMode.SentenceCase => DeArrowTitleCasing.SentenceCase,
            DeArrowTitleCasingMode.LowerCase => DeArrowTitleCasing.LowerCase,
            _ => DeArrowTitleCasing.TitleCase,
        };
    }
}
