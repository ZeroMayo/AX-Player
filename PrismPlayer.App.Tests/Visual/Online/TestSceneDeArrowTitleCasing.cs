// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using PrismPlayer.App.Graphics.UserInterface;
using PrismPlayer.App.Online;
using NUnit.Framework;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Sprites;

namespace PrismPlayer.App.Tests.Visual.Online
{
    /// <summary>
    /// Shows how the DeArrow title formatting reads on the rows of a list, for every casing the user can choose.
    /// </summary>
    [TestFixture]
    public partial class TestSceneDeArrowTitleCasing : AXPlayerTestScene
    {
        private static readonly string[] sample_titles =
        {
            @"THIS IS THE CLICKBAIT TITLE! (GONE WRONG)",
            @"i am a quiet title",
            @"The iPhone 16 review",
            @"one. brand new sentence!",
            @"lofi hip hop radio - beats to relax/study to",
        };

        private readonly DeArrowTitleCasing[] casings =
        {
            DeArrowTitleCasing.Original,
            DeArrowTitleCasing.TitleCase,
            DeArrowTitleCasing.SentenceCase,
            DeArrowTitleCasing.LowerCase,
        };

        public TestSceneDeArrowTitleCasing()
        {
            float y = 0;

            foreach (DeArrowTitleCasing casing in casings)
            {
                DeArrow.Configure(casing, true);

                Add(new SpriteText
                {
                    Y = y,
                    Font = PrismPlayerApp.DefaultFont.With(size: 13, weight: "Bold"),
                    Text = $@"{nameof(DeArrowTitleCasing)}.{casing}",
                });

                y += 25;

                foreach (string title in sample_titles)
                {
                    SpriteText text = new SpriteText
                    {
                        Y = y,
                        Font = PrismPlayerApp.DefaultFont.With(size: 17),
                    };

                    // What a row of a list shows: the community title when there is one, the formatted original
                    // title when formatting changed it, and YouTube's own title otherwise.
                    text.Text = YouTubeSearchResultView.GetDisplayTitle(title, DeArrow.ApplyTitleCasing(title, casing));

                    Add(text);
                    y += 30;
                }

                y += 15;
            }

            DeArrow.Configure(DeArrowTitleCasing.TitleCase, true);
        }
    }
}
