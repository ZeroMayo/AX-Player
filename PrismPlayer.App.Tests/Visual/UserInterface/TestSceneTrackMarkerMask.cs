// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using PrismPlayer.App.Graphics.UserInterface;
using NUnit.Framework;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Testing;
using osuTK;
using osuTK.Graphics;

namespace PrismPlayer.App.Tests.Visual.UserInterface
{
    /// <summary>
    /// Exercises the <c>TrackMarkers</c> mask: content inside the drawable must be visible from the mask start onwards
    /// and completely hidden before it, without any of it showing through whatever is drawn over the masked part.
    /// </summary>
    [TestFixture]
    public partial class TestSceneTrackMarkerMask : AXPlayerTestScene
    {
        private TrackMarkerMask mask = null!;
        private Box cover = null!;

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("create mask with markers", () =>
            {
                Child = new Container
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Size = new Vector2(600, 40),
                    Children = new Drawable[]
                    {
                        new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = Color4.Black,
                        },
                        mask = new TrackMarkerMask
                        {
                            RelativeSizeAxes = Axes.Both,
                            Child = new FillFlowContainer
                            {
                                RelativeSizeAxes = Axes.Both,
                                Spacing = new Vector2(20, 0),
                            },
                        },
                        // Stands in for the translucent wave drawn over the played half of the track.
                        cover = new Box
                        {
                            Height = 7,
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            Colour = Color4.White.Opacity(0.4f),
                        },
                    },
                };

                var markers = (FillFlowContainer)mask.Child;

                for (int i = 0; i < 6; i++)
                {
                    markers.Add(new Container
                    {
                        Width = 40,
                        Height = 7,
                        Anchor = Anchor.CentreLeft,
                        Origin = Anchor.CentreLeft,
                        Child = new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = Color4.Lime,
                        },
                    });
                }
            });
        }

        [Test]
        public void TestMaskStart()
        {
            AddStep("mask everything", () => mask.MaskStart = 600);
            AddStep("mask nothing", () => mask.MaskStart = 0);
            AddStep("mask the first half", () => mask.MaskStart = 300);
            AddStep("cover the first half", () => cover.Width = 300);

            // A negative start must not wrap around and show a sliver on the left edge.
            AddStep("mask before the start", () => mask.MaskStart = -50);
            AddStep("cover everything", () => cover.Width = 600);
            AddStep("mask past the end", () => mask.MaskStart = 1000);
        }

        [Test]
        public void TestAnimatedMaskStart()
        {
            AddStep("animate the mask", () =>
            {
                cover.Width = 0;
                mask.MaskStart = 0;
                mask.MaskStart = 600;
            });
        }

        [Test]
        public void TestDispose()
        {
            // Disposing while the buffer exists must release it without errors.
            AddStep("replace the mask", () => mask.Expire());
        }
    }
}
