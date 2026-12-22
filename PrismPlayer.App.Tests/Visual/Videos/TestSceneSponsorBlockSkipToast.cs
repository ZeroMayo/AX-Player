// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using PrismPlayer.App.Graphics.UserInterfaceV2;
using PrismPlayer.App.Graphics.Videos;
using PrismPlayer.App.Online;
using NUnit.Framework;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Testing;
using osuTK.Graphics;

namespace PrismPlayer.App.Tests.Visual.Videos
{
    [TestFixture]
    public partial class TestSceneSponsorBlockSkipToast : AXPlayerTestScene
    {
        private SponsorBlockSkipToast toast;
        private int undoCount;
        private int skipCount;

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("create toast", () =>
            {
                undoCount = 0;
                skipCount = 0;

                Child = new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Children = new Drawable[]
                    {
                        new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = Color4.Black,
                        },
                        toast = new SponsorBlockSkipToast(() => undoCount++, () => skipCount++)
                        {
                            Anchor = Anchor.TopLeft,
                            Origin = Anchor.TopLeft,
                            Margin = new MarginPadding { Left = 16, Top = 16 },
                        },
                    },
                };
            });
        }

        /// <summary>
        /// The toast shows one button at a time, so the one that is enabled is the one offering the action.
        /// </summary>
        private RoundedIconOnlyButton actionableButton => toast.ChildrenOfType<RoundedIconOnlyButton>().Single(b => b.Enabled.Value);

        [Test]
        public void TestShow()
        {
            AddStep("show sponsor", () => toast.Show(SponsorBlockCategory.Sponsor));
            AddUntilStep("toast visible", () => toast.Alpha, () => Is.GreaterThan(0.9f));
            AddStep("dismiss", () => toast.Dismiss());
            AddUntilStep("toast hidden", () => toast.Alpha, () => Is.LessThan(0.01f));
        }

        [Test]
        public void TestShowEveryCategory()
        {
            foreach (SponsorBlockCategory category in Enum.GetValues<SponsorBlockCategory>())
            {
                AddStep($"show {category}", () => toast.Show(category));
                AddUntilStep("toast visible", () => toast.Alpha, () => Is.GreaterThan(0.9f));
            }

            AddStep("dismiss", () => toast.Dismiss());
        }

        [Test]
        public void TestUndo()
        {
            AddStep("show intro", () => toast.Show(SponsorBlockCategory.Intro));
            AddUntilStep("toast visible", () => toast.Alpha, () => Is.GreaterThan(0.9f));
            AddStep("click undo", () => actionableButton.TriggerClick());
            AddUntilStep("toast hidden", () => toast.Alpha, () => Is.LessThan(0.01f));
            AddAssert("undo invoked", () => undoCount, () => Is.EqualTo(1));
            AddAssert("skip not invoked", () => skipCount, () => Is.EqualTo(0));
        }

        [Test]
        public void TestSkipPrompt()
        {
            AddStep("show prompt", () => toast.ShowSkipPrompt(SponsorBlockCategory.Sponsor));
            AddUntilStep("toast visible", () => toast.Alpha, () => Is.GreaterThan(0.9f));
            AddStep("click skip", () => actionableButton.TriggerClick());
            AddUntilStep("toast hidden", () => toast.Alpha, () => Is.LessThan(0.01f));
            AddAssert("skip invoked", () => skipCount, () => Is.EqualTo(1));
            AddAssert("undo not invoked", () => undoCount, () => Is.EqualTo(0));
        }

        [Test]
        public void TestOnlyOneButtonIsOffered()
        {
            AddStep("show prompt", () => toast.ShowSkipPrompt(SponsorBlockCategory.Sponsor));
            AddAssert("one enabled button", () => toast.ChildrenOfType<RoundedIconOnlyButton>().Count(b => b.Enabled.Value), () => Is.EqualTo(1));
            AddAssert("one visible button", () => toast.ChildrenOfType<RoundedIconOnlyButton>().Count(b => b.Alpha > 0), () => Is.EqualTo(1));

            AddStep("show skipped", () => toast.Show(SponsorBlockCategory.Sponsor));
            AddAssert("one enabled button", () => toast.ChildrenOfType<RoundedIconOnlyButton>().Count(b => b.Enabled.Value), () => Is.EqualTo(1));
            AddAssert("one visible button", () => toast.ChildrenOfType<RoundedIconOnlyButton>().Count(b => b.Alpha > 0), () => Is.EqualTo(1));
        }
    }
}
