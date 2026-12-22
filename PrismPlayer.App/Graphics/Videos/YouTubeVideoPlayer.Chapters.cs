// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PrismPlayer.App.Extensions;
using PrismPlayer.App.Online;
using osu.Framework.Extensions;

namespace PrismPlayer.App.Graphics.Videos
{
    public partial class YouTubeVideoPlayer
    {
        private CancellationTokenSource? chapterLoadCancellation;
        private IReadOnlyList<VideoChapter> chaptersView = Array.Empty<VideoChapter>();

        /// <summary>
        /// The chapters of this video, in playback order. A new list is created whenever the chapters change.
        /// </summary>
        public IReadOnlyList<VideoChapter> Chapters => chaptersView;

        /// <summary>
        /// Invoked whenever the chapters of this player change, so that the seek bar can mark them.
        /// </summary>
        public Action<IReadOnlyList<VideoChapter>>? OnChaptersChanged;

        /// <summary>
        /// (Re)builds the chapters. The description is always used, since it costs nothing, and the chapters the
        /// SponsorBlock community submitted are added while SponsorBlock is turned on.
        /// </summary>
        private void startChapterLoad()
        {
            chapterLoadCancellation?.Cancel();
            chapterLoadCancellation?.Dispose();
            chapterLoadCancellation = null;

            IReadOnlyList<VideoChapter> descriptionChapters = VideoChapterParser.ParseDescription(videoData?.Snippet?.Description);

            string? videoId = videoData?.Id;

            if (!sponsorBlockEnabled.Value || string.IsNullOrEmpty(videoId))
            {
                setChapters(VideoChapterParser.Merge(descriptionChapters, null));
                return;
            }

            // The description is shown right away, the chapters of SponsorBlock follow when they arrive.
            setChapters(VideoChapterParser.Merge(descriptionChapters, null));

            chapterLoadCancellation = new CancellationTokenSource();
            CancellationToken cancellationToken = chapterLoadCancellation.Token;

            SponsorBlock.GetChaptersAsync(videoId, cancellationToken)
                         .ContinueWith(task => Schedule(() =>
                         {
                             if (cancellationToken.IsCancellationRequested || videoData?.Id != videoId)
                                 return;

                             // A failed lookup is reported by the API client and means there are no chapters to add.
                             setChapters(VideoChapterParser.Merge(descriptionChapters, task.GetResultSafely()));
                         }), TaskContinuationOptions.ExecuteSynchronously)
                     .FireAndForget();
        }

        /// <summary>
        /// Replaces the chapters of this player. The markers on the seek bar are only rebuilt when something changed.
        /// </summary>
        private void setChapters(IReadOnlyList<VideoChapter> chapters)
        {
            if (chaptersEqual(chapters, chaptersView))
                return;

            chaptersView = chapters;
            OnChaptersChanged?.Invoke(chaptersView);
        }

        private static bool chaptersEqual(IReadOnlyList<VideoChapter> a, IReadOnlyList<VideoChapter> b)
        {
            if (a.Count != b.Count)
                return false;

            for (int i = 0; i < a.Count; i++)
            {
                // The start points come from the API as floats, so they are compared with the same tolerance the merge uses.
                if (Math.Abs(a[i].Start - b[i].Start) > 0.001 || !string.Equals(a[i].Title, b[i].Title, StringComparison.Ordinal))
                    return false;
            }

            return true;
        }
    }
}
