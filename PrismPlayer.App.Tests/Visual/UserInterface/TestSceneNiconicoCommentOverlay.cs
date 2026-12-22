// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using PrismPlayer.App.Graphics.Sprites;
using PrismPlayer.App.Graphics.UserInterface.NiconicoComments;
using PrismPlayer.App.Online;
using NUnit.Framework;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Testing;
using osuTK;

namespace PrismPlayer.App.Tests.Visual.UserInterface
{
    [TestFixture]
    public partial class TestSceneNiconicoCommentOverlay : AXPlayerTestScene
    {
        private NiconicoCommentOverlay overlay;

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("create overlay", () =>
            {
                Child = new Container
                {
                    Size = new Vector2(640, 360),
                    Child = overlay = new NiconicoCommentOverlay
                    {
                        FontSize = 24,
                        TravelDurationMs = 4000,
                    },
                };
            });
        }

        [Test]
        public void CommentsAppearWithPlaybackAndExpire()
        {
            AddStep("load messages", () => overlay.SetMessages(createMessages()));
            AddStep("start at the beginning", () => overlay.PlaybackPosition.Value = 0);
            AddUntilStep("first comment is visible", () => overlay.ActiveCommentCount == 1);

            AddStep("advance playback", () => overlay.PlaybackPosition.Value = 1.5);
            AddUntilStep("second comment joins", () => overlay.ActiveCommentCount == 2);

            AddStep("jump past the replay", () => overlay.PlaybackPosition.Value = 20);
            AddUntilStep("comments are gone", () => overlay.ActiveCommentCount == 0);
        }

        [Test]
        public void SimultaneousCommentsUseDifferentLanes()
        {
            AddStep("load simultaneous messages", () => overlay.SetMessages(
                Enumerable.Range(0, 6)
                          .Select(i => createMessage($"simultaneous-{i}", 0, $"Comment {i}"))
                          .ToArray()));

            AddUntilStep("all comments are visible", () => overlay.ActiveCommentCount == 6);
            AddAssert("comments are spread over multiple lanes", () =>
                overlay.ChildrenOfType<NiconicoCommentDrawable>()
                       .Select(comment => MathF.Round(comment.Y))
                       .Distinct()
                       .Count() > 1);
        }

        [Test]
        public void MessagesQueuedBeforeLoadAreShown()
        {
            NiconicoCommentOverlay earlyOverlay = null!;

            AddStep("queue messages before the overlay is loaded", () =>
            {
                earlyOverlay = new NiconicoCommentOverlay
                {
                    FontSize = 24,
                    TravelDurationMs = 4000,
                };
                earlyOverlay.SetMessages(createMessages());
            });

            AddStep("add the overlay", () => Child = new Container
            {
                Size = new Vector2(640, 360),
                Child = earlyOverlay,
            });

            AddUntilStep("first comment is visible", () => earlyOverlay.ActiveCommentCount == 1);
        }

        [Test]
        public void CommentsCanUseTheCaptionFont()
        {
            AddStep("use the Rubik caption font", () => overlay.Font = PrismPlayerApp.Fonts.Rubik.With(weight: "Bold"));
            AddStep("load messages", () => overlay.SetMessages(createMessages()));
            AddUntilStep("first comment is visible", () => overlay.ActiveCommentCount == 1);

            AddAssert("comment text uses Rubik", () =>
                overlay.ChildrenOfType<NiconicoCommentDrawable>()
                       .SelectMany(comment => comment.ChildrenOfType<ProjectYomiSpriteText>())
                       .Any(text => text.Font.Family == "Rubik" && text.Font.Weight == "Bold"));
        }

        [Test]
        public void ChangingTheFontUpdatesVisibleComments()
        {
            AddStep("load messages", () => overlay.SetMessages(createMessages()));
            AddUntilStep("first comment is visible", () => overlay.ActiveCommentCount == 1);

            AddStep("switch to the Rubik caption font", () => overlay.Font = PrismPlayerApp.Fonts.Rubik.With(weight: "Bold"));

            AddUntilStep("the visible comment uses Rubik", () =>
                overlay.ChildrenOfType<NiconicoCommentDrawable>()
                       .SelectMany(comment => comment.ChildrenOfType<ProjectYomiSpriteText>())
                       .Any(text => text.Font.Family == "Rubik"));
        }

        [Test]
        public void CommentColoursAndSizeCanBeConfigured()
        {
            AddStep("configure the appearance", () =>
            {
                overlay.TextColour = Colour4.Red;
                overlay.OutlineColour = Colour4.Blue;
                overlay.FontSize = 36;
            });

            AddStep("load messages", () => overlay.SetMessages(createMessages()));
            AddUntilStep("first comment is visible", () => overlay.ActiveCommentCount == 1);

            AddAssert("text uses the configured colour and size", () =>
                renderedTexts()
                    .Any(text => text.Colour.TopLeft == Colour4.Red && text.Font.Size == 36));

            AddAssert("outline uses the configured colour", () =>
                renderedTexts().Any(text => text.Colour.TopLeft == Colour4.Blue));
        }

        [Test]
        public void ChangingTheAppearanceUpdatesVisibleComments()
        {
            AddStep("load messages", () => overlay.SetMessages(createMessages()));
            AddUntilStep("first comment is visible", () => overlay.ActiveCommentCount == 1);

            AddStep("change the text colour and size", () =>
            {
                overlay.TextColour = Colour4.Yellow;
                overlay.FontSize = 32;
            });

            AddUntilStep("the visible comment uses the new appearance", () =>
                renderedTexts().Any(text => text.Colour.TopLeft == Colour4.Yellow && text.Font.Size == 32));
        }

        [Test]
        public void CommentsAreOnlyShownWhileOnScreen()
        {
            NiconicoCommentDrawable comment = null!;

            AddStep("create a comment outside the view", () =>
            {
                Child = new Container
                {
                    Size = new Vector2(200, 120),
                    Masking = true,
                    Child = comment = new NiconicoCommentDrawable(createMessage("offscreen", 0, "Off screen"))
                    {
                        X = 400,
                    },
                };
            });

            AddUntilStep("comment is hidden while fully outside", () => !comment.IsOnScreen);

            AddStep("move the comment so a few pixels are visible", () => comment.X = 2 - comment.DrawWidth);
            AddUntilStep("comment is shown while partly on screen", () => comment.IsOnScreen);

            AddStep("scroll the comment out of view", () => comment.X = -comment.DrawWidth - 1);
            AddUntilStep("comment is hidden again", () => !comment.IsOnScreen);
        }

        [Test]
        public void CommentsAreShownOnlyWhilePixelsAreOnScreen()
        {
            AddStep("load messages", () => overlay.SetMessages(createMessages()));

            AddUntilStep("the comment is queued", () => commentDrawables().Any());
            AddAssert("the comment stays hidden while it is off screen", () =>
                commentDrawables().All(comment => comment.Alpha == 0));

            AddStep("let the comment enter the view", () => overlay.PlaybackPosition.Value = 0.1);
            AddUntilStep("the comment is shown", () =>
                commentDrawables().Any() && commentDrawables().All(comment => comment.Alpha > 0));

            AddStep("move past the replay", () => overlay.PlaybackPosition.Value = 20);
            AddUntilStep("the comment is gone", () => overlay.ActiveCommentCount == 0);
        }

        [Test]
        public void FadeCommentsFadesThemInAndOut()
        {
            AddStep("enable fading", () => overlay.FadeComments = true);
            AddStep("load messages", () => overlay.SetMessages(createMessages()));

            AddUntilStep("the first comment appears", () => findComment("one") != null);

            AddStep("advance slightly", () => overlay.PlaybackPosition.Value = 0.05);
            AddUntilStep("the comment is almost transparent while fading in", () => findComment("one") is { } fadingIn && fadingIn.Alpha < 0.5f);

            AddStep("advance into the middle of the view", () => overlay.PlaybackPosition.Value = 1.5);
            AddUntilStep("the comment is fully opaque", () => findComment("one") is { } opaque && opaque.Alpha == overlay.CommentOpacity);

            AddStep("advance towards the end of its travel", () => overlay.PlaybackPosition.Value = 3.9);
            AddUntilStep("the comment fades out before it leaves", () => findComment("one") is { } fadingOut && fadingOut.Alpha < 0.5f);

            AddStep("disable fading", () => overlay.FadeComments = false);
            AddUntilStep("the comment becomes fully opaque again", () => findComment("one") is { } solid && solid.Alpha == overlay.CommentOpacity);
        }

        [Test]
        public void BlurredFadeBlursCommentsWhileTheyFade()
        {
            AddStep("enable fading", () => overlay.FadeComments = true);
            AddStep("load messages", () => overlay.SetMessages(createMessages()));

            AddUntilStep("the first comment appears", () => findComment("one") != null);

            AddStep("probe", () => { });
            AddStep("advance slightly", () => overlay.PlaybackPosition.Value = 0.05);
            AddUntilStep("the comment is blurred while it fades in", () => findComment("one") is { } fadingIn && fadingIn.BlurSigma > 0);

            AddStep("probe2", () => { });

            AddStep("advance into the middle of the view", () => overlay.PlaybackPosition.Value = 1.5);
            AddUntilStep("the comment is sharp once it is fully visible", () => findComment("one") is { } opaque && opaque.BlurSigma == 0);

            AddStep("advance towards the end of its travel", () => overlay.PlaybackPosition.Value = 3.9);
            AddUntilStep("the comment is blurred again before it leaves", () => findComment("one") is { } fadingOut && fadingOut.BlurSigma > 0);
        }

        [Test]
        public void BlurredFadeCanBeDisabled()
        {
            NiconicoCommentDrawable comment = null!;

            AddStep("create a partly faded comment", () => Child = new Container
            {
                Size = new Vector2(400, 120),
                Child = comment = new NiconicoCommentDrawable(createMessage("blurred", 0, "Blurred fade"))
                {
                    Alpha = 0.5f,
                },
            });

            AddUntilStep("the comment is blurred while it fades", () => comment.BlurSigma > 0);

            AddStep("disable the blurred fade", () => comment.BlurredFade = false);
            AddUntilStep("the comment is drawn sharply", () => comment.BlurSigma == 0);
        }

        [Test]
        public void SeekingBackRestoresTheVisibleWindow()
        {
            AddStep("load messages", () => overlay.SetMessages(createMessages()));
            AddStep("position after two messages", () => overlay.PlaybackPosition.Value = 1.5);
            AddUntilStep("two comments are visible", () => overlay.ActiveCommentCount == 2);

            AddStep("seek back", () => overlay.PlaybackPosition.Value = 0.5);
            AddUntilStep("only the first comment is visible", () => overlay.ActiveCommentCount == 1);
        }

        [Test]
        public void HighlightedMessagesAreKept()
        {
            AddStep("load highlighted messages", () => overlay.SetMessages(new[]
            {
                createMessage("text", 0, "Hello"),
                createMessage("paid", 0, "Super chat", LiveChatReplayMessageKind.Paid),
                createMessage("member", 0, "Membership", LiveChatReplayMessageKind.Membership),
            }));

            AddUntilStep("all comments are visible", () => overlay.ActiveCommentCount == 3);
            AddAssert("all message kinds are rendered", () =>
                overlay.ChildrenOfType<NiconicoCommentDrawable>()
                       .Select(comment => comment.Message.Kind)
                       .Distinct()
                       .Count() == 3);
        }

        private IEnumerable<NiconicoCommentDrawable> commentDrawables() => overlay.ChildrenOfType<NiconicoCommentDrawable>();

        private NiconicoCommentDrawable? findComment(string id) => commentDrawables().FirstOrDefault(comment => comment.Message.Id == id);

        private IEnumerable<ProjectYomiSpriteText> renderedTexts() => overlay.ChildrenOfType<NiconicoCommentDrawable>()
                                                                          .SelectMany(comment => comment.ChildrenOfType<ProjectYomiSpriteText>());

        private static LiveChatReplayMessage[] createMessages() => new[]
        {
            createMessage("one", 0, "First comment"),
            createMessage("two", 1000, "Second comment"),
            createMessage("three", 2000, "Third comment"),
        };

        private static LiveChatReplayMessage createMessage(
            string id,
            double offsetMs,
            string text,
            LiveChatReplayMessageKind kind = LiveChatReplayMessageKind.Text) => new LiveChatReplayMessage
        {
            Id = id,
            OffsetTimeMsec = offsetMs,
            Text = text,
            Kind = kind,
        };
    }
}
