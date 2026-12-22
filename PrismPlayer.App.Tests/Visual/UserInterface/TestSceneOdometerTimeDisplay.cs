// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using PrismPlayer.App.Graphics.Sprites;
using PrismPlayer.App.Graphics.Sprites.Odometer;
using PrismPlayer.App.Online;
using NUnit.Framework;
using osu.Framework.Graphics;
using osu.Framework.Testing;

namespace PrismPlayer.App.Tests.Visual.UserInterface
{
    public partial class TestSceneOdometerTimeDisplay : AXPlayerTestScene
    {
        private readonly OdometerTimeDisplay timeDisplay;

        private static readonly IReadOnlyList<VideoChapter> chapters = new List<VideoChapter>
        {
            new VideoChapter { Start = 0, Title = "Intro" },
            new VideoChapter { Start = 60, Title = "Main topic" },
        };

        public TestSceneOdometerTimeDisplay()
        {
            Add(timeDisplay = new OdometerTimeDisplay
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
            });

            AddStep("set time without chapters", () =>
            {
                timeDisplay.SetChapters(null);
                timeDisplay.SetTime("0:30", "5:00", 30);
            });
            AddAssert("no chapter title is shown", () => timeDisplay.ChildrenOfType<ProjectYomiSpriteText>().Any(text => text.Text == "Intro"), () => Is.False);

            AddStep("show chapters", () => timeDisplay.SetChapters(chapters));
            AddStep("show the first chapter", () => timeDisplay.SetTime("0:30", "5:00", 30));
            AddAssert("current chapter is shown", () => timeDisplay.ChildrenOfType<ProjectYomiSpriteText>().Any(text => text.Text == "Intro"), () => Is.True);

            AddStep("advance to the next chapter", () => timeDisplay.SetTime("1:10", "5:00", 70));
            AddAssert("chapter title follows playback", () => timeDisplay.ChildrenOfType<ProjectYomiSpriteText>().Any(text => text.Text == "Main topic"), () => Is.True);

            AddStep("clear chapters", () => timeDisplay.SetChapters(new List<VideoChapter>()));
            AddAssert("chapter title is hidden when empty", () => timeDisplay.ChildrenOfType<ProjectYomiSpriteText>().Any(text => text.Text == "Main topic"), () => Is.False);
        }
    }
}
