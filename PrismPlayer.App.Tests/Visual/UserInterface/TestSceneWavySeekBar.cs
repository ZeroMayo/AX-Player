// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using PrismPlayer.App.Graphics.UserInterface;
using PrismPlayer.App.Online;
using NUnit.Framework;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osuTK;

namespace PrismPlayer.App.Tests.Visual.UserInterface
{
    public partial class TestSceneWavySeekBar : AXPlayerTestScene
    {
        private WavySeekBar<double> seekBar;

        /// <summary>
        /// Segments of a ten minute video, as the SponsorBlock API reports them.
        /// </summary>
        private static readonly SponsorBlockSegment[] segments =
        {
            new SponsorBlockSegment { ApiCategory = @"sponsor", ApiActionType = @"skip", Segment = new double[] { 30, 90 } },
            new SponsorBlockSegment { ApiCategory = @"intro", ApiActionType = @"skip", Segment = new double[] { 0, 12 } },
            new SponsorBlockSegment { ApiCategory = @"filler", ApiActionType = @"skip", Segment = new double[] { 200, 200.4 } },
            new SponsorBlockSegment { ApiCategory = @"music_offtopic", ApiActionType = @"mute", Segment = new double[] { 300, 420 } },
            new SponsorBlockSegment { ApiCategory = @"outro", ApiActionType = @"skip", Segment = new double[] { 555, 600 } },
        };

        public TestSceneWavySeekBar()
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
                        Current = new BindableNumber<double>(0.62)
                        {
                            MinValue = 0,
                            MaxValue = 1,
                            Default = 0.25,
                        },
                        MarkerLength = { Value = 600 },
                        PlaybackSpeed = { Value = 1.25 },
                        IsPlaying = { Value = true },
                    },
                },
            });
        }

        [Test]
        public void TestSponsorBlockMarkers()
        {
            AddStep("show segments", () => seekBar.SponsorBlockSegments = segments);
            AddStep("clear segments", () => seekBar.SponsorBlockSegments = null);
            AddStep("show only skippable segments", () => seekBar.SponsorBlockSegments = new List<SponsorBlockSegment> { segments[0], segments[2] });
            AddStep("seek into segment", () => seekBar.Current.Value = 40 / 600d);
            AddStep("unknown length", () => seekBar.MarkerLength.Value = 0);
        }

        /// <summary>
        /// A segment the playback position sits inside is cut off at the playback position, because the played half of the
        /// track must never show markers. Only the part of the segment that is still to come is marked.
        /// </summary>
        [Test]
        public void TestSponsorBlockMarkersStopAtPlaybackPosition()
        {
            AddStep("show segments", () => seekBar.SponsorBlockSegments = segments);

            AddStep("settle to the middle of a segment", () =>
            {
                seekBar.MarkerLength.Value = 600;
                seekBar.Current.Value = 60 / 600d;
            });

            AddStep("seek back before the segment", () => seekBar.Current.Value = 10 / 600d);
            AddStep("seek just before the segment", () => seekBar.Current.Value = 29 / 600d);
            AddStep("seek exactly to the end of the segment", () => seekBar.Current.Value = 90 / 600d);
            AddStep("seek past the segment", () => seekBar.Current.Value = 150 / 600d);
            AddStep("seek to the end of the video", () => seekBar.Current.Value = 1);
        }
    }
}
