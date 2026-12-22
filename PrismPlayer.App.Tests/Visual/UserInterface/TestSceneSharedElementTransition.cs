// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using PrismPlayer.App.Graphics.Transitions;
using NUnit.Framework;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osuTK;
using osuTK.Graphics;

namespace PrismPlayer.App.Tests.Visual.UserInterface
{
    [TestFixture]
    public partial class TestSceneSharedElementTransition : AXPlayerTestScene
    {
        private SharedElementTransitionLayer layer = null!;
        private Container source = null!;
        private Container destination = null!;
        private Box destinationContent = null!;
        private bool completed;

        public TestSceneSharedElementTransition()
        {
            Add(new Container
            {
                RelativeSizeAxes = Axes.Both,
                Children = new Drawable[]
                {
                    destination = new Container
                    {
                        Position = new Vector2(420, 120),
                        Size = new Vector2(360, 260),
                        Masking = true,
                        Child = destinationContent = new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = Color4.SteelBlue,
                        },
                    },
                    source = new Container
                    {
                        Position = new Vector2(80, 320),
                        Size = new Vector2(180, 100),
                        Masking = true,
                        Child = new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = Color4.OrangeRed,
                        },
                    },
                    layer = new SharedElementTransitionLayer(),
                },
            });
        }

        [Test]
        public void TestExpandingIntoDestination()
        {
            AddStep("play the transition", () =>
            {
                resetElements();

                layer.Play(source, destination, createContent, sourceCornerRadius: 12, destinationCornerRadius: 4, duration: 1000, fadeOutDuration: 50,
                    completed: () => completed = true);
            });

            AddAssert("the source is hidden", () => source.Alpha, () => Is.Zero);
            AddAssert("one transition is active", () => layer.ActiveTransitionCount, () => Is.EqualTo(1));

            AddUntilStep("the transition finishes", () => completed);
            AddUntilStep("the proxy is removed", () => !layer.IsTransitioning);
            AddAssert("the source is visible again", () => source.Alpha, () => Is.EqualTo(1f));
        }

        [Test]
        public void TestNotRestoringLeavesSourceHidden()
        {
            AddStep("play without restoring the source", () =>
            {
                resetElements();

                layer.Play(source, destination, createContent, duration: 100, fadeOutDuration: 50, completed: () => completed = true,
                    restoreSource: false);
            });

            AddUntilStep("the transition finishes", () => completed);
            AddUntilStep("the proxy is removed", () => !layer.IsTransitioning);
            AddAssert("the source stays hidden", () => source.Alpha, () => Is.Zero);
        }

        [Test]
        public void TestInvisibleSourceSkipsTransition()
        {
            bool started = true;

            AddStep("play from an invisible source", () =>
            {
                resetElements();
                source.Alpha = 0;
                started = layer.Play(source, destination, createContent);
            });

            AddAssert("the transition is skipped", () => started, () => Is.False);
            AddAssert("no transition is active", () => layer.ActiveTransitionCount, () => Is.Zero);

            AddStep("restore the source", () => source.Alpha = 1);
        }

        [Test]
        public void TestCollapsingBackIntoSource()
        {
            AddStep("play the reverse transition", () =>
            {
                resetElements();

                layer.Play(destination, source, createContent, sourceCornerRadius: 4, destinationCornerRadius: 12, duration: 1000, fadeOutDuration: 50,
                    completed: () => completed = true);
            });

            AddAssert("the destination is hidden", () => destination.Alpha, () => Is.Zero);
            AddAssert("one transition is active", () => layer.ActiveTransitionCount, () => Is.EqualTo(1));

            AddUntilStep("the transition finishes", () => completed);
            AddUntilStep("the proxy is removed", () => !layer.IsTransitioning);
            AddAssert("the destination is visible again", () => destination.Alpha, () => Is.EqualTo(1f));
        }

        [Test]
        public void TestLiveContentMirrorTracksDestination()
        {
            Box mirror = null!;
            int synchronizationCount = 0;
            bool factoryReceivedDestination = false;
            bool synchronizerReceivedDestination = false;

            AddStep("play with a live content mirror", () =>
            {
                resetElements();

                layer.PlayWithLiveContent(
                    source,
                    destination,
                    target =>
                    {
                        factoryReceivedDestination = ReferenceEquals(target, destination);
                        return mirror = new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Alpha = destinationContent.Alpha,
                        };
                    },
                    (target, content) =>
                    {
                        synchronizerReceivedDestination = ReferenceEquals(target, destination);
                        synchronizationCount++;
                        content.Alpha = destinationContent.Alpha;
                    },
                    duration: 2000,
                    fadeOutDuration: 50,
                    completed: () => completed = true);
            });

            AddAssert("the mirror factory receives the destination", () => factoryReceivedDestination, () => Is.True);
            AddAssert("the synchronizer receives the destination", () => synchronizerReceivedDestination, () => Is.True);
            AddStep("change the destination while it is transitioning", () => destinationContent.Alpha = 0.4f);
            AddUntilStep("the mirror reflects the live destination content", () =>
                synchronizationCount > 1 && MathF.Abs(mirror.Alpha - 0.4f) < 0.001f);
            AddUntilStep("the transition finishes", () => completed);
            AddUntilStep("the proxy is removed", () => !layer.IsTransitioning);
        }

        private void resetElements()
        {
            source.Alpha = 1;
            destination.Alpha = 1;
            completed = false;
        }

        private static Drawable createContent() => new Box
        {
            RelativeSizeAxes = Axes.Both,
            Colour = Color4.White,
        };
    }
}
