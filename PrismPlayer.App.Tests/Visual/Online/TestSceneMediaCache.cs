// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using PrismPlayer.App.Online;
using NUnit.Framework;
using osu.Framework.Platform;
using osu.Framework.Testing;

namespace PrismPlayer.App.Tests.Visual.Online
{
    /// <summary>
    /// Covers the Realm backed cache index and the content addressed cache layout.
    /// </summary>
    [TestFixture]
    public partial class TestSceneMediaCache : AXPlayerTestScene
    {
        private TemporaryNativeStorage storage = null!;
        private MediaCacheDatabase database = null!;

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("create isolated cache storage", () =>
            {
                MediaCache.Reset();

                storage = new TemporaryNativeStorage(@"media-cache-test");
                database = new MediaCacheDatabase(Path.Combine(storage.GetFullPath("cache_index"), MediaCache.DATABASE_FILE));
            });
        }

        [TearDownSteps]
        public void TearDownSteps()
        {
            AddStep("dispose the cache index", () =>
            {
                MediaCache.Reset();
                database?.Dispose();
                storage?.Dispose();
            });
        }

        [Test]
        public void TestRecordFindAndRemove()
        {
            string path = null!;
            long length = 0;
            DateTimeOffset createdAt = default;

            AddStep("write a cached audio file", () =>
            {
                path = createFile(Path.Combine("tmp", "video-id", "audio.ogg"), "audio");
                length = new FileInfo(path).Length;
                createdAt = DateTimeOffset.UtcNow;

                database.Record(MediaCacheKind.AudioStream, "video-id", path, length, File.GetLastWriteTimeUtc(path), createdAt);
            });

            AddAssert("entry is found", () =>
            {
                MediaCacheEntrySnapshot? found = database.Find(MediaCacheKind.AudioStream, "video-id");
                return found.HasValue && found.Value.Path == path && found.Value.Length == length;
            });

            AddAssert("statistics include the entry", () =>
            {
                MediaCacheStatistics statistics = database.GetStatistics();
                return statistics.EntryCount == 1
                       && statistics.TotalLength == length
                       && statistics.LengthByKind.TryGetValue(MediaCacheKind.AudioStream, out long kindLength)
                       && kindLength == length;
            });

            AddStep("touch the entry", () => database.Touch(MediaCacheKind.AudioStream, "video-id", createdAt.AddMinutes(2)));

            AddAssert("touch is recorded", () =>
            {
                MediaCacheEntrySnapshot? found = database.Find(MediaCacheKind.AudioStream, "video-id");
                return found.HasValue && found.Value.AccessCount == 1 && found.Value.LastAccessedAt >= createdAt.AddMinutes(2);
            });

            AddAssert("remove reports the entry", () => database.Remove(MediaCacheKind.AudioStream, "video-id"));
            AddAssert("entry is gone", () => !database.Find(MediaCacheKind.AudioStream, "video-id").HasValue);
        }

        [Test]
        public void TestStaleEntriesArePruned()
        {
            string path = null!;

            AddStep("record a file that is removed afterwards", () =>
            {
                path = createFile(Path.Combine("tmp", "stale-video", "video.webm"), "video");
                database.Record(MediaCacheKind.VideoStream, "stale-video", path, new FileInfo(path).Length, File.GetLastWriteTimeUtc(path), DateTimeOffset.UtcNow);
                File.Delete(path);
            });

            AddAssert("the stale entry is pruned", () => database.Prune() == 1);
            AddAssert("the stale entry is gone", () => !database.Find(MediaCacheKind.VideoStream, "stale-video").HasValue);
        }

        [Test]
        public void TestRemoveByPathRemovesEveryKind()
        {
            string path = null!;

            AddStep("record the same file under two kinds", () =>
            {
                path = createFile(Path.Combine("tmp", "shared.bin"), "shared");
                long length = new FileInfo(path).Length;
                DateTimeOffset now = DateTimeOffset.UtcNow;

                database.Record(MediaCacheKind.AudioStream, "shared", path, length, File.GetLastWriteTimeUtc(path), now);
                database.Record(MediaCacheKind.VideoStream, "shared", path, length, File.GetLastWriteTimeUtc(path), now);
            });

            AddAssert("both entries are removed", () => database.RemoveByPath(path) == 2);
            AddAssert("audio entry is gone", () => !database.Find(MediaCacheKind.AudioStream, "shared").HasValue);
            AddAssert("video entry is gone", () => !database.Find(MediaCacheKind.VideoStream, "shared").HasValue);
        }

        [Test]
        public void TestStoredFileIsContentAddressed()
        {
            AddStep("initialise the cache", () => MediaCache.Initialise(storage));

            const string video_id = "video-id";
            byte[] contents = Encoding.UTF8.GetBytes("audio");
            string source = null!;
            string stored = null!;

            AddStep("store a staged download", () =>
            {
                source = createFile(Path.Combine("tmp", "video-id", "audio.ogg"), contents);
                stored = MediaCache.StoreAsync(MediaCacheKind.AudioStream, video_id, source).GetAwaiter().GetResult()!;
            });

            AddAssert("the file is stored as files/<sha256>", () =>
            {
                string expectedHash = Convert.ToHexString(SHA256.HashData(contents)).ToLowerInvariant();

                return stored == Path.Combine(storage.GetFullPath(MediaCache.FILES_DIRECTORY), expectedHash)
                       && File.Exists(stored);
            });

            AddAssert("the staged file was moved into the cache", () => !File.Exists(source));

            AddAssert("the cached file is found by key", () => MediaCache.TryGetFile(MediaCacheKind.AudioStream, video_id, out string cachedPath)
                                                       && cachedPath == stored);
        }

        [Test]
        public void TestMissingAudioCacheEntryIsReportedAsUnavailable()
        {
            AddStep("initialise the cache", () => MediaCache.Initialise(storage));

            AddAssert("missing audio has no path to open", () => !MediaCache.TryGetFile(MediaCacheKind.AudioStream, "missing-audio", out string path)
                                                                   && string.IsNullOrEmpty(path));
        }

        [Test]
        public void TestIdenticalContentsShareOneFile()
        {
            AddStep("initialise the cache", () => MediaCache.Initialise(storage));

            byte[] contents = Encoding.UTF8.GetBytes("same contents");
            string first = null!;
            string second = null!;

            AddStep("store identical files under two keys", () =>
            {
                string firstSource = createFile(Path.Combine("tmp", "first.bin"), contents);
                string secondSource = createFile(Path.Combine("tmp", "second.bin"), contents);

                first = MediaCache.StoreAsync(MediaCacheKind.AudioStream, "first", firstSource).GetAwaiter().GetResult()!;
                second = MediaCache.StoreAsync(MediaCacheKind.VideoStream, "second", secondSource).GetAwaiter().GetResult()!;
            });

            AddAssert("both keys point at the same file", () => first == second && File.Exists(first));
            AddAssert("only one file was written", () => Directory.GetFiles(storage.GetFullPath(MediaCache.FILES_DIRECTORY)).Length == 1);
            AddAssert("both entries are indexed", () => MediaCache.TryGetFile(MediaCacheKind.AudioStream, "first", out _)
                                                    && MediaCache.TryGetFile(MediaCacheKind.VideoStream, "second", out _));
        }

        [Test]
        public void TestSubtitlesAreStoredAndFound()
        {
            AddStep("initialise the cache", () => MediaCache.Initialise(storage));

            const string video_id = "video-id";
            string directory = null!;

            AddStep("stage downloaded subtitles", () =>
            {
                directory = MediaCache.GetStagingDirectory("subtitle-test");
                File.WriteAllText(Path.Combine(directory, $"{video_id}.en.srv3"), "subtitle");
                MediaCache.StoreSubtitleDirectoryAsync(video_id, directory).GetAwaiter().GetResult();
            });

            AddAssert("the subtitle is found by language", () => MediaCache.TryGetSubtitle(video_id, "en", out string path)
                                                          && File.ReadAllText(path) == "subtitle");
            AddAssert("the video reports cached subtitles", () => MediaCache.HasCachedSubtitles(video_id));
            AddAssert("another language is not found", () => !MediaCache.TryGetSubtitle(video_id, "ko", out _));
            AddAssert("the staging folder is cleaned up", () => !Directory.Exists(directory));
        }

        [Test]
        public void TestThumbnailIsReadFromCache()
        {
            AddStep("initialise the cache", () => MediaCache.Initialise(storage));

            byte[] expected = { 1, 2, 3, 4 };

            AddStep("store a thumbnail", () => MediaCache.StoreAsync(MediaCacheKind.VideoThumbnail, "cached-thumb", expected).GetAwaiter().GetResult());

            AddAssert("thumbnail is served from the cache", () =>
            {
                byte[] result = MediaThumbnailCache.GetThumbnailAsync(MediaCacheKind.VideoThumbnail, "cached-thumb", "http://127.0.0.1:1/not-used").GetAwaiter().GetResult();
                return result.SequenceEqual(expected);
            });
        }

        [Test]
        public void TestRemoveDeletesUnreferencedFile()
        {
            AddStep("initialise the cache", () => MediaCache.Initialise(storage));

            byte[] contents = Encoding.UTF8.GetBytes("shared contents");
            string stored = null!;

            AddStep("store the same contents under two keys", () =>
            {
                stored = MediaCache.StoreAsync(MediaCacheKind.AudioStream, "first", contents).GetAwaiter().GetResult()!;
                MediaCache.StoreAsync(MediaCacheKind.VideoStream, "second", contents).GetAwaiter().GetResult();
            });

            AddStep("remove the first key", () => MediaCache.Remove(MediaCacheKind.AudioStream, "first", deleteFile: true));
            AddAssert("the shared file is kept", () => File.Exists(stored));

            AddStep("remove the second key", () => MediaCache.Remove(MediaCacheKind.VideoStream, "second", deleteFile: true));
            AddAssert("the unreferenced file is deleted", () => !File.Exists(stored));
        }

        private string createFile(string relativePath, string contents) => createFile(relativePath, Encoding.UTF8.GetBytes(contents));

        private string createFile(string relativePath, byte[] contents)
        {
            string path = storage.GetFullPath(relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, contents);
            return path;
        }
    }
}
