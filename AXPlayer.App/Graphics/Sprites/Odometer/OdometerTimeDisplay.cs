// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using AXPlayer.App.Online;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;

namespace AXPlayer.App.Graphics.Sprites.Odometer
{
    public partial class OdometerTimeDisplay : FillFlowContainer
    {
        private readonly OdometerTextTicker currentTime;
        private readonly ProjectYomiSpriteText chapterTitle;
        private readonly ProjectYomiSpriteText separator;
        private readonly ProjectYomiSpriteText totalTime;
        private IReadOnlyList<VideoChapter> chapters = Array.Empty<VideoChapter>();

        public OdometerTimeDisplay()
        {
            AutoSizeAxes = Axes.Both;
            Direction = FillDirection.Horizontal;

            Children = new Drawable[]
            {
                currentTime = new OdometerTextTicker(),
                separator = new ProjectYomiSpriteText
                {
                    Margin = new MarginPadding
                    {
                        Top = 7
                    },
                    Font = AXPlayerApp.DefaultFont.With(weight: "Bold"),
                    Text = " / ",
                    Alpha = 0.45f,
                },
                totalTime = new ProjectYomiSpriteText
                {
                    Margin = new MarginPadding
                    {
                        Top = 7
                    },
                    Font = AXPlayerApp.DefaultFont.With(weight: "Bold"),
                    Text = "0:00",
                    Alpha = 0.65f,
                },
                chapterTitle = new ProjectYomiSpriteText
                {
                    Margin = new MarginPadding
                    {
                        Top = 7
                    },
                    Font = AXPlayerApp.DefaultFont.With(weight: "Bold"),
                },
            };
        }

        public void SetChapters(IReadOnlyList<VideoChapter>? chapters)
        {
            this.chapters = chapters ?? Array.Empty<VideoChapter>();
            updateChapterTitle(0);
        }

        public void SetTime(string current, string total, double position)
        {
            currentTime.SetText(current);
            if (totalTime.Text != total)
                totalTime.Text = total;

            updateChapterTitle(position);
        }

        private void updateChapterTitle(double position)
        {
            VideoChapter? currentChapter = null;
            foreach (VideoChapter chapter in chapters)
            {
                if (chapter.Start > position)
                    break;

                currentChapter = chapter;
            }

            string title = !string.IsNullOrEmpty(currentChapter?.Title) ? $" • {currentChapter?.Title}" : string.Empty;
            chapterTitle.Text = title;
            chapterTitle.Margin = new MarginPadding
            {
                Left = string.IsNullOrWhiteSpace(title) ? 0 : 8,
                Top = 7,
            };
        }
    }
}
