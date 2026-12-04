// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System.Collections.Generic;
using System.Linq;
using AXPlayer.App.Audio;
using AXPlayer.App.Config;
using AXPlayer.App.Graphics.UserInterface;
using AXPlayer.App.Localisation;
using Google.Apis.YouTube.v3.Data;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;

namespace AXPlayer.App.Tests.Visual.UserInterface
{
    /// <summary>
    /// Renders the rows of a loaded playlist. The rows are marked as the current item while a video
    /// plays, which is skipped for an index the playlist does not hold yet.
    /// </summary>
    [TestFixture]
    public partial class TestScenePlaylistItemView : AXPlayerTestScene
    {
        private FillFlowContainer rowContainer = null!;
        private readonly List<PlaylistItemView> rows = new List<PlaylistItemView>();

        [Resolved]
        private AXPlayerConfigManager appConfig { get; set; } = null!;

        [Resolved]
        private SmartMixConfigManager smartMixConfig { get; set; } = null!;

        public TestScenePlaylistItemView()
        {
            Add(rowContainer = new FillFlowContainer
            {
                Width = 500,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
            });
        }

        [Test]
        public void TestRowsAreRenderedAndMarked()
        {
            AddStep("show the rows of the playlist", () =>
            {
                rowContainer.Clear();
                rows.Clear();

                for (int i = 0; i < 3; i++)
                {
                    var row = new PlaylistItemView(i) { RelativeSizeAxes = Axes.X };

                    rows.Add(row);
                    rowContainer.Add(row);
                }
            });

            AddAssert("every row is shown", () => rowContainer.Children.Count, () => Is.EqualTo(3));
            AddAssert("the rows keep their index", () => rows.Select(row => row.Index).ToArray(), () => Is.EqualTo(new[] { 0, 1, 2 }));

            AddStep("mark the second row as the current item", () =>
            {
                foreach (PlaylistItemView row in rows)
                    row.UpdateState(row.Index == 1);
            });

            AddAssert("the second row is marked", () => rows[1].BorderThickness, () => Is.EqualTo(3));
            AddAssert("the first row is not marked", () => rows[0].BorderThickness, () => Is.EqualTo(0));
        }

        [Test]
        public void TestSmartMixStylingFollowsTheSetting()
        {
            var smartRows = new List<PlaylistItemView>();

            AddStep("disable smart mix", () => appConfig.GetBindable<bool>(AXPlayerSetting.SmartMixEnabled).Value = false);

            AddStep("show rows with smart mix data", () =>
            {
                rowContainer.Clear();
                smartRows.Clear();

                for (int i = 0; i < 3; i++)
                {
                    var row = new PlaylistItemView(i)
                    {
                        RelativeSizeAxes = Axes.X,
                        Data = new Video { Id = $"video-{i}" },
                        HasNextItem = i < 2,
                    };

                    smartRows.Add(row);
                    rowContainer.Add(row);
                }
            });

            AddUntilStep("smart mix rows are laid out", () => smartRows.All(row => row.SmartMixVisualReady));

            AddAssert("smart mix styling is off", () => smartRows[0].SmartMixActive, () => Is.False);
            AddAssert("the link strip is hidden", () => smartRows[0].SmartMixStripVisible, () => Is.False);

            AddStep("give the first video a preset", () => smartMixConfig.SetProfile("video-0", SmartMixPresets.ProfileOf(SmartMixPreset.Fade)));

            AddStep("enable smart mix", () =>
            {
                appConfig.GetBindable<bool>(AXPlayerSetting.SmartMixEnabled).Value = true;

                foreach (PlaylistItemView row in smartRows)
                    row.RefreshSmartMix();
            });

            AddAssert("smart mix styling is on", () => smartRows[0].SmartMixActive);
            AddAssert("the link strip is shown", () => smartRows[0].SmartMixStripVisible);
            AddAssert("the last row has no link strip", () => smartRows[2].SmartMixStripVisible, () => Is.False);
            AddAssert("the strip shows the preset of the transition", () => smartRows[0].SmartMixPresetLabel, () => Is.EqualTo(AXPlayerStrings.SmartMixPresetFade));

            AddStep("clear the preset", () => smartMixConfig.SetProfile("video-0", SmartMixProfile.Neutral));
            AddStep("refresh the row", () => smartRows[0].RefreshSmartMix());
            AddAssert("a neutral profile reads as auto", () => smartRows[0].SmartMixPresetLabel, () => Is.EqualTo(AXPlayerStrings.SmartMixPresetAuto));

            AddStep("disable smart mix again", () =>
            {
                appConfig.GetBindable<bool>(AXPlayerSetting.SmartMixEnabled).Value = false;

                foreach (PlaylistItemView row in smartRows)
                    row.RefreshSmartMix();
            });

            AddAssert("smart mix styling is off again", () => smartRows[0].SmartMixActive, () => Is.False);
            AddAssert("the link strip is hidden again", () => smartRows[0].SmartMixStripVisible, () => Is.False);
            AddAssert("the row is back to its normal height", () => smartRows[0].Height, () => Is.EqualTo(110));
        }
    }
}
