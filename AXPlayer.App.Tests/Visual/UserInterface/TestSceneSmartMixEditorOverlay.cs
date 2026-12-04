// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using AXPlayer.App.Audio;
using AXPlayer.App.Graphics.UserInterfaceV2;
using osu.Framework.Bindables;
using AXPlayer.App.Overlays;
using NUnit.Framework;
using osu.Framework.Graphics;
using osuTK;

namespace AXPlayer.App.Tests.Visual.UserInterface
{
    public partial class TestSceneSmartMixEditorOverlay : AXPlayerTestScene
    {
        [Test]
        public void TestShowsTheProfileOfTheVideo()
        {
            SmartMixEditorOverlay overlay = null!;

            AddStep("create overlay", () =>
            {
                Child = overlay = new SmartMixEditorOverlay
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                };
            });

            AddStep("show profile", () => overlay.ShowFor("video-id", "Test video", new SmartMixProfile(0.5f, -1f, 1f), true));

            AddAssert("video id is kept", () => overlay.VideoId == "video-id");
            AddAssert("the shown profile matches the loaded one", () => overlay.Profile == new SmartMixProfile(0.5f, -1f, 1f));

            AddStep("show neutral profile", () => overlay.ShowFor("other-video", "Other video", SmartMixProfile.Neutral, false));
            AddAssert("neutral values are used", () => overlay.Profile == SmartMixProfile.Neutral);
            AddAssert("the new video is kept", () => overlay.VideoId == "other-video");
        }

        [Test]
        public void TestPresetsApplyProfiles()
        {
            SmartMixEditorOverlay overlay = null!;

            AddStep("create overlay", () =>
            {
                Child = overlay = new SmartMixEditorOverlay
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                };
            });

            AddStep("show neutral profile", () => overlay.ShowFor("video-id", "Test video", SmartMixProfile.Neutral, true));
            AddUntilStep("graph is laid out", () => overlay.Graph.DrawSize.X > 0);
            AddAssert("the neutral profile matches auto", () => overlay.SelectedPreset == SmartMixPreset.Auto);

            AddStep("apply fade", () => overlay.ApplyPreset(SmartMixPreset.Fade));
            AddAssert("fade is selected", () => overlay.SelectedPreset == SmartMixPreset.Fade);
            AddAssert("fade profile is applied", () => overlay.Profile == SmartMixPresets.ProfileOf(SmartMixPreset.Fade));

            AddStep("apply weight", () => overlay.ApplyPreset(SmartMixPreset.Weight));
            AddAssert("weight is selected", () => overlay.SelectedPreset == SmartMixPreset.Weight);
            AddAssert("weight profile is applied", () => overlay.Profile == SmartMixPresets.ProfileOf(SmartMixPreset.Weight));

            AddStep("select custom", () => overlay.ApplyPreset(SmartMixPreset.Custom));
            AddAssert("custom is selected", () => overlay.SelectedPreset == SmartMixPreset.Custom);
            AddAssert("custom keeps the profile", () => overlay.Profile == SmartMixPresets.ProfileOf(SmartMixPreset.Weight));

            AddStep("drag the volume handle to the bottom", () =>
            {
                float plotHeight = overlay.Graph.DrawSize.Y - 14 - 22;
                overlay.Graph.ApplyPointer(new Vector2(SmartMixGraphInteraction.RAIL_INSET, plotHeight - SmartMixGraphInteraction.RAIL_INSET));
            });

            AddAssert("a manual edit selects custom", () => overlay.SelectedPreset == SmartMixPreset.Custom);

            AddStep("apply auto", () => overlay.ApplyPreset(SmartMixPreset.Auto));
            AddAssert("auto is selected", () => overlay.SelectedPreset == SmartMixPreset.Auto);
            AddAssert("auto restores the neutral profile", () => overlay.Profile == SmartMixProfile.Neutral);
        }

        [Test]
        public void TestPreviewStateAndStatus()
        {
            SmartMixEditorOverlay overlay = null!;

            AddStep("create overlay", () =>
            {
                Child = overlay = new SmartMixEditorOverlay
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                };
            });

            AddStep("show profile", () => overlay.ShowFor("video-id", "Test video", new SmartMixProfile(0, 0, 0), true));

            AddStep("mark preview playing", () => overlay.SetPreviewActive(true));
            AddAssert("preview is flagged as playing", () => overlay.PreviewActive);

            AddStep("mark preview stopped", () => overlay.SetPreviewActive(false));
            AddAssert("preview is no longer playing", () => !overlay.PreviewActive);

            AddStep("notify saved", () => overlay.NotifyProfileSaved());
        }

        [Test]
        public void TestGraphHandlesAreDraggable()
        {
            SmartMixGraph graph = null!;
            BindableNumber<float> volume = null!;
            BindableNumber<float> equalizer = null!;
            BindableNumber<float> filter = null!;

            var plotSize = new Vector2(380, 140);

            AddStep("create graph", () =>
            {
                Child = graph = new SmartMixGraph
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    RelativeSizeAxes = Axes.X,
                    Width = 400,
                };

                volume = new BindableNumber<float>(0) { MinValue = -1, MaxValue = 1, Precision = 0.01f };
                equalizer = new BindableNumber<float>(0) { MinValue = -1, MaxValue = 1, Precision = 0.01f };
                filter = new BindableNumber<float>(0) { MinValue = -1, MaxValue = 1, Precision = 0.01f };

                graph.BindAxes(volume, equalizer, filter);
                graph.ShowProfile(SmartMixProfile.Neutral);
            });

            AddUntilStep("graph is laid out", () => graph.DrawSize.X > 0);

            AddAssert("a click near the left rail picks the volume axis", () => SmartMixGraphInteraction.AxisAt(new Vector2(5, 70), plotSize) == SmartMixCurveComponent.Volume);
            AddAssert("a click near the right rail picks the equalizer axis", () => SmartMixGraphInteraction.AxisAt(new Vector2(375, 70), plotSize) == SmartMixCurveComponent.Equalizer);
            AddAssert("a click near the bottom rail picks the filter axis", () => SmartMixGraphInteraction.AxisAt(new Vector2(190, 138), plotSize) == SmartMixCurveComponent.Filter);
            AddAssert("a click at the vertical centre is neutral", () => SmartMixGraphInteraction.ValueAt(SmartMixCurveComponent.Volume, new Vector2(8, 70), plotSize) == 0);

            AddStep("drag the volume handle to the top", () => graph.ApplyPointer(SmartMixGraphInteraction.HandlePosition(SmartMixCurveComponent.Volume, 1, plotSize)));
            AddAssert("volume is boosted", () => volume.Value == 1);

            AddStep("drag the equalizer handle to the bottom", () => graph.ApplyPointer(SmartMixGraphInteraction.HandlePosition(SmartMixCurveComponent.Equalizer, -1, plotSize)));
            AddAssert("equalizer is at the bottom", () => equalizer.Value == -1);

            AddStep("drag the filter handle rightwards", () => graph.ApplyPointer(SmartMixGraphInteraction.HandlePosition(SmartMixCurveComponent.Filter, 0.5f, plotSize)));
            AddAssert("filter is half open", () => filter.Value == 0.5f);

            AddAssert("the volume handle follows the axis", () => volume.Value > 0.99f);
        }

        [Test]
        public void TestDraggingTheGraphEditsTheProfile()
        {
            SmartMixEditorOverlay overlay = null!;

            AddStep("create overlay", () =>
            {
                Child = overlay = new SmartMixEditorOverlay
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                };
            });

            AddStep("show profile", () => overlay.ShowFor("video-id", "Test video", SmartMixProfile.Neutral, true));
            AddUntilStep("graph is laid out", () => overlay.Graph.DrawSize.X > 0);

            AddStep("drag the volume handle to the bottom", () =>
            {
                float plotHeight = overlay.Graph.DrawSize.Y - 14 - 22;
                overlay.Graph.ApplyPointer(new Vector2(SmartMixGraphInteraction.RAIL_INSET, plotHeight - SmartMixGraphInteraction.RAIL_INSET));
            });

            AddAssert("the profile follows the drag", () => overlay.Profile.Volume == SmartMixProfile.MIN_VALUE);
            AddAssert("a manual edit selects custom", () => overlay.SelectedPreset == SmartMixPreset.Custom);
        }

        [Test]
        public void TestGraphRendersEveryAxis()
        {
            SmartMixGraph graph = null!;

            AddStep("create graph", () =>
            {
                Child = graph = new SmartMixGraph
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    RelativeSizeAxes = Axes.X,
                    Width = 400,
                };
            });

            AddStep("show boosted profile", () => graph.ShowProfile(new SmartMixProfile(1, 1, -1)));
            AddStep("show cut profile", () => graph.ShowProfile(new SmartMixProfile(-1, -1, 1)));
        }
    }
}
