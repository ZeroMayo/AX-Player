// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using AXPlayer.App.Graphics.Sprites;
using AXPlayer.App.Graphics.UserInterface.NiconicoComments;
using AXPlayer.App.Online;
using NUnit.Framework;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Testing;
using osuTK;

namespace AXPlayer.App.Tests.Visual.UserInterface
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
            AddStep("use the Rubik caption font", () => overlay.Font = AXPlayerApp.Fonts.Rubik.With(weight: "Bold"));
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

            AddStep("switch to the Rubik caption font", () => overlay.Font = AXPlayerApp.Fonts.Rubik.With(weight: "Bold"));

            AddUntilStep("the visible comment uses Rubik", () =>
                overlay.ChildrenOfType<NiconicoCommentDrawable>()
                       .SelectMany(comment => comment.ChildrenOfType<ProjectYomiSpriteText>())
                       .Any(text => text.Font.Family == "Rubik"));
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
