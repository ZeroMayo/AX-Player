// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

// ReSharper disable once RedundantUsingDirective
using System;
using System.Collections.Generic;
using System.Linq;
using PrismPlayer.App.Graphics.UserInterface;
using PrismPlayer.App.Online;
using NUnit.Framework;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Testing;
using osuTK;

namespace PrismPlayer.App.Tests.Visual.UserInterface
{
    public partial class TestSceneChapterDots : AXPlayerTestScene
    {
        private WavySeekBar<double> seekBar;
        private VideoChapter selectedChapter;
        private readonly List<VideoChapter> clicks = new List<VideoChapter>();

        /// <summary>
        /// Chapters of a ten minute video, as the parser produces them from a description and from SponsorBlock.
        /// </summary>
        private static readonly List<VideoChapter> chapters = new List<VideoChapter>
        {
            new VideoChapter { Start = 0, Title = @"인트로", Source = VideoChapterSource.Description },
            new VideoChapter { Start = 10, Title = @"챕터 이름", Source = VideoChapterSource.Description },
            new VideoChapter { Start = 65, Title = @"두 번째 챕터", Source = VideoChapterSource.Description },
            new VideoChapter { Start = 300, Title = @"SponsorBlock chapter", Source = VideoChapterSource.SponsorBlock },
            new VideoChapter { Start = 600, Title = @"마지막", Source = VideoChapterSource.Description },
        };

        public TestSceneChapterDots()
        {
            Add(new Container
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Padding = new MarginPadding { Horizontal = 80, Vertical = 40 },
                Children = new Drawable[]
                {
                    seekBar = new WavySeekBar<double>
                    {
                        Width = 720,
                        Anchor = Anchor.TopCentre,
                        Origin = Anchor.TopCentre,
                        Current = new BindableNumber<double>(0.35)
                        {
                            MinValue = 0,
                            MaxValue = 1,
                            Default = 0,
                        },
                        MarkerLength = { Value = 600 },
                        PlaybackSpeed = { Value = 1 },
                        IsPlaying = { Value = true },
                    },
                },
            });

            // The dots are rebuilt from the outside, the same way the screen hands them over.
            AddStep("capture clicks", () => seekBar.ChapterSelected = chapter =>
            {
                selectedChapter = chapter;
                clicks.Add(chapter);
            });
        }

        [Test]
        public void TestDots()
        {
            AddStep("show chapters", () => seekBar.Chapters = chapters);
            AddAssert("one dot per chapter", () => seekBar.ChildrenOfType<WavySeekBar<double>.ChapterDot>().Count(), () => Is.EqualTo(chapters.Count));
        }

        [Test]
        public void TestDotsFollowPlaybackPosition()
        {
            AddStep("show chapters", () => seekBar.Chapters = chapters);

            // The dots are drawn over both halves of the track, so they must not move or hide as the playback advances.
            for (int second = 0; second <= 600; second += 60)
            {
                int position = second;

                AddStep($"seek to {position}s", () => seekBar.Current.Value = position / 600d);
                AddAssert("dots are unchanged", () => seekBar.ChildrenOfType<WavySeekBar<double>.ChapterDot>().Count(), () => Is.EqualTo(chapters.Count));
            }
        }

        [Test]
        public void TestClickSeeksToChapter()
        {
            AddStep("show chapters", () => seekBar.Chapters = chapters);
            AddStep("clear clicks", () => clicks.Clear());

            // Selecting a dot is exactly what a click on it does, and the scene does not offer a manual input manager
            // to send real mouse events with.
            AddStep("click the third dot", () => seekBar.ChildrenOfType<WavySeekBar<double>.ChapterDot>().ElementAt(2).Select());

            AddAssert("the chapter was selected", () => clicks.Count, () => Is.EqualTo(1));
            AddAssert("the right chapter was selected", () => selectedChapter?.Title, () => Is.EqualTo(@"두 번째 챕터"));
            AddAssert("the right position was selected", () => selectedChapter?.Start, () => Is.EqualTo(65).Within(0.001));
        }

        [Test]
        public void TestDotsAreOrderedAndInRange()
        {
            AddStep("show chapters", () => seekBar.Chapters = chapters);

            // The dots sit on the track in the order of the chapters, so their positions have to match the chapters they
            // belong to and stay between the two ends of the track.
            for (int i = 0; i < chapters.Count; i++)
            {
                int index = i;

                AddAssert($"dot {index} is at its chapter", () =>
                {
                    var dot = seekBar.ChildrenOfType<WavySeekBar<double>.ChapterDot>().ElementAt(index);
                    return dot.X;
                }, () => Is.EqualTo(chapters[index].Start / 600d).Within(0.0001));
            }
        }

        [Test]
        public void TestUnknownLength()
        {
            AddStep("show chapters", () => seekBar.Chapters = chapters);
            AddStep("forget the length", () => seekBar.MarkerLength.Value = 0);

            AddAssert("the dots are hidden", () => seekBar.ChildrenOfType<WavySeekBar<double>.ChapterDot>().Count(), () => Is.EqualTo(0));

            AddStep("restore the length", () => seekBar.MarkerLength.Value = 600);
            AddAssert("the dots are back", () => seekBar.ChildrenOfType<WavySeekBar<double>.ChapterDot>().Count(), () => Is.EqualTo(chapters.Count));
        }

        [Test]
        public void TestNoChapters()
        {
            AddStep("clear chapters", () => seekBar.Chapters = null);
            AddAssert("no dots", () => seekBar.ChildrenOfType<WavySeekBar<double>.ChapterDot>().Count(), () => Is.EqualTo(0));

            AddStep("show chapters", () => seekBar.Chapters = chapters);
            AddStep("clear chapters again", () => seekBar.Chapters = null);
            AddAssert("no dots", () => seekBar.ChildrenOfType<WavySeekBar<double>.ChapterDot>().Count(), () => Is.EqualTo(0));
        }
    }
}
