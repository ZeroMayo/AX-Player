// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using PrismPlayer.App.Graphics.Videos;
using PrismPlayer.App.Online;

namespace PrismPlayer.App.Screens
{
    public partial class MainAppView
    {
        /// <summary>
        /// Marks the chapters of the current video on the seek bar. Chapters come from the description of the video and
        /// from SponsorBlock, so they are marked regardless of whether segments are being skipped.
        /// </summary>
        private void updateChapters(YouTubeVideoPlayer player)
        {
            timeText?.SetChapters(player?.Chapters);

            if (seekbar == null)
                return;

            seekbar.ChapterSelected = seekToChapter;
            seekbar.Chapters = player?.Chapters;
        }

        /// <summary>
        /// Jumps to a chapter the viewer picked on the seek bar.
        /// </summary>
        private void seekToChapter(VideoChapter chapter)
        {
            if (currentVideoSource == null || chapter == null)
                return;

            // The bar is moved as well, so that the jump is visible before the player catches up.
            videoProgress.Value = chapter.Start;
            seekTo(chapter.Start * 1000);
        }
    }
}
