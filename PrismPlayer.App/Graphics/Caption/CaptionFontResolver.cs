// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using PrismPlayer.App.Config;
using osu.Framework.Graphics.Sprites;

namespace PrismPlayer.App.Graphics.Caption
{
    /// <summary>
    /// Resolves the font that is selected for the closed captions, so another overlay can use the
    /// same font family.
    /// </summary>
    internal static class CaptionFontResolver
    {
        private const float base_size = 16;

        /// <summary>
        /// Returns the selected caption font. A custom font takes precedence when its family is available.
        /// </summary>
        /// <param name="font">The built-in caption font selected in the settings.</param>
        /// <param name="customFamily">The family of the selected custom font, or <c>null</c>.</param>
        /// <param name="bold">Whether a bold instance should be used when the font provides one.</param>
        public static FontUsage Resolve(CaptionFonts font, string? customFamily, bool bold = true)
        {
            if (!string.IsNullOrWhiteSpace(customFamily))
                return FontUsage.Default.With(customFamily, base_size);

            bool useBold = bold && supportsBold(font);

            FontUsage withWeight(FontUsage value)
                => useBold ? value.With(size: base_size, weight: "Bold") : value.With(size: base_size);

            switch (font)
            {
                case CaptionFonts.Rubik:
                    return withWeight(PrismPlayerApp.Fonts.Rubik);
                case CaptionFonts.Pretendard:
                    return withWeight(PrismPlayerApp.Fonts.Pretendard);
                case CaptionFonts.Ownglyph_PDH:
                    return PrismPlayerApp.Fonts.Ownglyph_PDH.With(size: base_size);
                case CaptionFonts.Dovemayo_Gothic:
                    return PrismPlayerApp.Fonts.Dovemayo_Gothic.With(size: base_size);
                case CaptionFonts.Griun_Mongtori:
                    return PrismPlayerApp.Fonts.Griun_Mongtori.With(size: base_size);
                case CaptionFonts.Cafe24Syongsyong:
                    return PrismPlayerApp.Fonts.Cafe24Syongsyong.With(size: base_size);
                case CaptionFonts.Roboto:
                    return withWeight(PrismPlayerApp.Fonts.Roboto);
                case CaptionFonts.DreamHeumulKR:
                    return PrismPlayerApp.Fonts.DreamHeumulKR.With(size: base_size);
                case CaptionFonts.Hakgyoansim_ManitoR:
                    return PrismPlayerApp.Fonts.Hakgyoansim_ManitoR.With(size: base_size);
                case CaptionFonts.OwnglyphDaisy:
                    return PrismPlayerApp.Fonts.OwnglyphDaisy.With(size: base_size);
                case CaptionFonts.OwnglyphYuntaeng:
                    return PrismPlayerApp.Fonts.OwnglyphYuntaeng.With(size: base_size);
                case CaptionFonts.GoogleSansFlexRounded:
                    return withWeight(PrismPlayerApp.Fonts.GoogleSansFlexRounded);
                case CaptionFonts.Hippie:
                    return PrismPlayerApp.Fonts.Hippie.With(size: base_size);
                case CaptionFonts.GriunSobokhee:
                    return PrismPlayerApp.Fonts.GriunSobokhee.With(size: base_size);
                case CaptionFonts.GriunNulnul:
                    return PrismPlayerApp.Fonts.Griun_Nulnul.With(size: base_size);
                default:
                    return withWeight(PrismPlayerApp.Fonts.GoogleSansFlex);
            }
        }

        private static bool supportsBold(CaptionFonts font) => font is CaptionFonts.Rubik
                                                                  or CaptionFonts.Pretendard
                                                                  or CaptionFonts.GoogleSansFlexRounded
                                                                  or CaptionFonts.GoogleSansFlex
                                                                  or CaptionFonts.Roboto;
    }
}
