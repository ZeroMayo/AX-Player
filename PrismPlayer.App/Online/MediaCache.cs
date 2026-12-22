// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using PrismPlayer.App.Extensions;
using osu.Framework.Logging;
using osu.Framework.Platform;

namespace PrismPlayer.App.Online
{
    /// <summary>
    /// Stores cached files in a content addressed folder and keeps track of them using a Realm database.
    /// </summary>
    /// <remarks>
    /// Every file is stored as <c>&lt;storage root&gt;/files/&lt;sha256&gt;</c>, where the file name is the lower case
    /// hexadecimal SHA-256 hash of the file contents. Identical contents therefore share a single file, and the
    /// index maps the caller supplied kind and key to the stored path. The index is an optional accelerator: a
    /// file is still written when the database is unavailable, it simply cannot be looked up again by key.
    /// </remarks>
    public static class MediaCache
    {
        public const string DATABASE_DIRECTORY = "cache_index";
        public const string DATABASE_FILE = "media_cache.realm";

        /// <summary>The folder that contains the content addressed cache files.</summary>
        public const string FILES_DIRECTORY = "files";

        /// <summary>The folder that contains files that are still being written.</summary>
        public const string STAGING_DIRECTORY = "files.tmp";

        private static readonly object initialise_lock = new object();
        private static readonly object store_lock = new object();

        private static MediaCacheDatabase? database;
        private static string? storageRoot;
        private static string? filesRoot;
        private static bool initialise_attempted;

        /// <summary>
        /// Whether the Realm index has been opened successfully.
        /// </summary>
        public static bool IsAvailable => database != null;

        /// <summary>
        /// Opens the cache index, if it has not been opened yet.
        /// </summary>
        /// <param name="storage">The storage the <c>files</c> folder is created in.</param>
        public static void Initialise(Storage storage)
        {
            ArgumentNullException.ThrowIfNull(storage);

            lock (initialise_lock)
            {
                if (initialise_attempted)
                    return;

                initialise_attempted = true;

                try
                {
                    string root = storage.GetFullPath(string.Empty);
                    storageRoot = root;
                    filesRoot = Path.Combine(root, FILES_DIRECTORY);
                    Directory.CreateDirectory(filesRoot);

                    string directory = Path.Combine(root, DATABASE_DIRECTORY);
                    Directory.CreateDirectory(directory);

                    database = new MediaCacheDatabase(Path.Combine(directory, DATABASE_FILE));
                }
                catch (Exception exception)
                {
                    // The Realm native library may not be available on every platform. The content addressed files
                    // keep working in that case, so a missing index must never prevent the application from starting.
                    Logger.Error(exception, "The Realm media cache index is unavailable; cached files cannot be looked up by key.");
                }
            }

            if (database != null)
                Task.Run(pruneIndex).FireAndForget();
        }

        /// <summary>
        /// Finds a cached file, verifying that it still exists with the recorded size.
        /// </summary>
        /// <param name="kind">The kind of file to look for.</param>
        /// <param name="key">The key the file was recorded under.</param>
        /// <param name="path">The path of the cached file when this method returns <c>true</c>.</param>
        public static bool TryGetFile(MediaCacheKind kind, string key, out string path)
        {
            path = string.Empty;

            if (string.IsNullOrEmpty(key))
                return false;

            MediaCacheDatabase? db = database;

            if (db == null)
                return false;

            try
            {
                MediaCacheEntrySnapshot? entry = db.Find(kind, key);

                if (entry is not { } cached)
                    return false;

                if (IsFileCurrent(cached.Path, cached.Length))
                {
                    db.Touch(kind, key, DateTimeOffset.UtcNow);
                    path = cached.Path;
                    return true;
                }

                db.Remove(kind, key);
            }
            catch (Exception exception)
            {
                Logger.Error(exception, $"Failed to query the media cache for {kind} [{key}].");
            }

            return false;
        }

        /// <summary>
        /// Stores a file in the content addressed cache and records it under the supplied key.
        /// </summary>
        /// <param name="kind">The kind of file being stored.</param>
        /// <param name="key">The key the file is recorded under.</param>
        /// <param name="sourcePath">The file to store. It is moved into the cache on success.</param>
        /// <param name="cancellationToken">Cancels hashing and the file move.</param>
        /// <returns>The path of the stored file, or <c>null</c> when it could not be stored.</returns>
        public static async Task<string?> StoreAsync(MediaCacheKind kind, string key, string sourcePath, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key);

            if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
                return null;

            string? files = filesRoot;

            if (string.IsNullOrEmpty(files))
                return null;

            try
            {
                if (new FileInfo(sourcePath).Length <= 0)
                    return null;

                string hash = await computeHashAsync(sourcePath, cancellationToken).ConfigureAwait(false);
                string target = Path.Combine(files, hash);

                Directory.CreateDirectory(files);

                lock (store_lock)
                {
                    if (File.Exists(target))
                    {
                        // The contents are already stored. Files are only ever moved into place, so the existing
                        // file is complete and the duplicate can be discarded.
                        deleteQuietly(sourcePath);
                    }
                    else
                    {
                        try
                        {
                            File.Move(sourcePath, target);
                        }
                        catch (IOException) when (File.Exists(target))
                        {
                            // Another writer stored the same contents first.
                            deleteQuietly(sourcePath);
                        }
                    }
                }

                recordFile(kind, key, target);
                return target;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                Logger.Error(exception, $"Failed to store {kind} [{key}] in the media cache.");
                return null;
            }
        }

        /// <summary>
        /// Stores an in-memory file in the content addressed cache and records it under the supplied key.
        /// </summary>
        /// <param name="kind">The kind of file being stored.</param>
        /// <param name="key">The key the file is recorded under.</param>
        /// <param name="content">The contents of the file.</param>
        /// <param name="cancellationToken">Cancels writing the file.</param>
        /// <returns>The path of the stored file, or <c>null</c> when it could not be stored.</returns>
        public static async Task<string?> StoreAsync(MediaCacheKind kind, string key, ReadOnlyMemory<byte> content, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key);

            string? files = filesRoot;

            if (string.IsNullOrEmpty(files) || content.Length == 0)
                return null;

            try
            {
                string hash = Convert.ToHexString(SHA256.HashData(content.Span)).ToLowerInvariant();
                string target = Path.Combine(files, hash);

                Directory.CreateDirectory(files);

                if (!File.Exists(target))
                {
                    string temporary = $"{target}.{Guid.NewGuid():N}.tmp";

                    try
                    {
                        await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous))
                            await stream.WriteAsync(content, cancellationToken).ConfigureAwait(false);

                        lock (store_lock)
                        {
                            if (File.Exists(target))
                                deleteQuietly(temporary);
                            else
                                File.Move(temporary, target);
                        }
                    }
                    finally
                    {
                        deleteQuietly(temporary);
                    }
                }

                recordFile(kind, key, target);
                return target;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                Logger.Error(exception, $"Failed to store {kind} [{key}] in the media cache.");
                return null;
            }
        }

        /// <summary>
        /// Returns a folder that can be used to write a file before it is stored in the cache.
        /// </summary>
        /// <remarks>The folder is stable for a key, so concurrent writers can be serialised the same way as before.</remarks>
        public static string GetStagingDirectory(string key)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key);

            string root = storageRoot ?? Path.Combine(Path.GetTempPath(), "AXPlayer");
            string directory = Path.Combine(root, STAGING_DIRECTORY, hashKey(key));

            Directory.CreateDirectory(directory);
            return directory;
        }

        /// <summary>
        /// Whether at least one subtitle file has already been cached for the supplied video.
        /// </summary>
        public static bool HasCachedSubtitles(string videoId)
        {
            if (string.IsNullOrEmpty(videoId) || database == null)
                return false;

            try
            {
                return database.GetEntriesWithKeyPrefix(MediaCacheKind.Subtitle, $"{videoId}.")
                               .Any(entry => IsFileCurrent(entry.Path, entry.Length));
            }
            catch (Exception exception)
            {
                Logger.Error(exception, $"Failed to inspect the subtitle cache for [{videoId}].");
                return false;
            }
        }

        /// <summary>
        /// Finds the cached subtitle file of a video and language.
        /// </summary>
        public static bool TryGetSubtitle(string videoId, string languageCode, out string path)
        {
            path = string.Empty;

            if (string.IsNullOrEmpty(videoId) || string.IsNullOrEmpty(languageCode))
                return false;

            return TryGetFile(MediaCacheKind.Subtitle, getSubtitleKey(videoId, languageCode), out path);
        }

        /// <summary>
        /// Stores every subtitle file that was written into the supplied staging folder.
        /// </summary>
        /// <returns>The number of subtitles that were stored.</returns>
        public static async Task<int> StoreSubtitleDirectoryAsync(string videoId, string directory)
        {
            if (string.IsNullOrEmpty(videoId) || string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
                return 0;

            int stored = 0;

            try
            {
                // Materialise the list before moving the files out of the folder, because moving entries while
                // enumerating a directory can skip files on some platforms.
                foreach (string file in Directory.GetFiles(directory, "*.srv3"))
                {
                    if (await StoreAsync(MediaCacheKind.Subtitle, Path.GetFileName(file), file).ConfigureAwait(false) != null)
                        stored++;
                }
            }
            catch (Exception exception)
            {
                Logger.Error(exception, $"Failed to record the subtitle cache for [{videoId}].");
            }
            finally
            {
                try
                {
                    if (Directory.Exists(directory))
                        Directory.Delete(directory, true);
                }
                catch (Exception exception)
                {
                    Logger.Error(exception, $"Failed to clean up the subtitle staging folder [{directory}].");
                }
            }

            return stored;
        }

        /// <summary>
        /// Removes the index entry for the supplied key.
        /// </summary>
        /// <param name="kind">The kind of file to remove.</param>
        /// <param name="key">The key of the file to remove.</param>
        /// <param name="deleteFile">Whether the stored file should be deleted when no other entry uses it.</param>
        public static void Remove(MediaCacheKind kind, string key, bool deleteFile = false)
        {
            MediaCacheDatabase? db = database;

            if (db == null || string.IsNullOrEmpty(key))
                return;

            try
            {
                string? path = deleteFile ? db.Find(kind, key)?.Path : null;

                db.Remove(kind, key);

                if (deleteFile && !string.IsNullOrEmpty(path) && !db.HasEntryWithPath(path))
                    deleteQuietly(path);
            }
            catch (Exception exception)
            {
                Logger.Error(exception, $"Failed to remove {kind} [{key}] from the media cache.");
            }
        }

        /// <summary>
        /// Removes every index entry that points at the supplied path.
        /// </summary>
        public static void RemoveByPath(string path)
        {
            if (string.IsNullOrEmpty(path))
                return;

            try
            {
                database?.RemoveByPath(path);
            }
            catch (Exception exception)
            {
                Logger.Error(exception, $"Failed to remove [{path}] from the media cache.");
            }
        }

        /// <summary>
        /// Returns aggregate information about the cache index.
        /// </summary>
        internal static MediaCacheStatistics GetStatistics()
        {
            try
            {
                return database?.GetStatistics() ?? MediaCacheStatistics.Empty;
            }
            catch (Exception exception)
            {
                Logger.Error(exception, "Failed to read the media cache statistics.");
                return MediaCacheStatistics.Empty;
            }
        }

        /// <summary>
        /// Returns a snapshot of every index entry, most recently used first.
        /// </summary>
        internal static IReadOnlyList<MediaCacheEntrySnapshot> GetEntries()
        {
            try
            {
                return database?.GetEntries() ?? Array.Empty<MediaCacheEntrySnapshot>();
            }
            catch (Exception exception)
            {
                Logger.Error(exception, "Failed to read the media cache entries.");
                return Array.Empty<MediaCacheEntrySnapshot>();
            }
        }

        /// <summary>
        /// Verifies that a file still matches the metadata recorded for it.
        /// </summary>
        internal static bool IsFileCurrent(string path, long expectedLength)
        {
            if (string.IsNullOrEmpty(path))
                return false;

            try
            {
                var info = new FileInfo(path);

                if (!info.Exists || info.Length <= 0)
                    return false;

                return expectedLength < 0 || info.Length == expectedLength;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Closes the index and forgets the initialisation state. Intended for tests.
        /// </summary>
        internal static void Reset()
        {
            lock (initialise_lock)
            {
                database?.Dispose();
                database = null;
                storageRoot = null;
                filesRoot = null;
                initialise_attempted = false;
            }
        }

        private static string getSubtitleKey(string videoId, string languageCode) => $"{videoId}.{languageCode}.srv3";

        private static async Task<string> computeHashAsync(string path, CancellationToken cancellationToken)
        {
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
            byte[] hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);

            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        private static string hashKey(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

        private static void recordFile(MediaCacheKind kind, string key, string path)
        {
            MediaCacheDatabase? db = database;

            if (db == null)
                return;

            try
            {
                var info = new FileInfo(path);

                if (!info.Exists || info.Length <= 0)
                {
                    db.Remove(kind, key);
                    return;
                }

                db.Record(kind, key, path, info.Length, info.LastWriteTimeUtc, DateTimeOffset.UtcNow);
            }
            catch (Exception exception)
            {
                Logger.Error(exception, $"Failed to record {kind} [{key}] in the media cache.");
            }
        }

        private static void deleteQuietly(string path)
        {
            if (string.IsNullOrEmpty(path))
                return;

            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception exception)
            {
                Logger.Error(exception, $"Failed to delete the media cache file [{path}].");
            }
        }

        private static void pruneIndex()
        {
            try
            {
                database?.Prune();
            }
            catch (Exception exception)
            {
                Logger.Error(exception, "Failed to prune the media cache index.");
            }
        }
    }
}
