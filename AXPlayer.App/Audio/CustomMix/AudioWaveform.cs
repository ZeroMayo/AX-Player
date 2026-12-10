// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using osu.Framework.Logging;

namespace AXPlayer.App.Audio.CustomMix
{
    /// <summary>
    /// Extracts the peaks of a part of an audio file, so the editor can draw its waveform.
    /// </summary>
    /// <remarks>
    /// Only the part of the file a preview needs is decoded, which keeps the analysis fast even for long videos.
    /// Analysis is best-effort: when ffmpeg is unavailable the peaks are empty and the preview falls back to a
    /// stylised waveform.
    /// </remarks>
    public static class AudioWaveform
    {
        private const int sample_rate = 100;
        private const int bytes_per_sample = sizeof(short);

        /// <summary>
        /// The largest number of peaks that is produced for a single waveform.
        /// </summary>
        public const int MAX_BUCKETS = 512;

        private const int max_cache_entries = 64;

        private static readonly ConcurrentDictionary<string, Task<double[]>> cache = new ConcurrentDictionary<string, Task<double[]>>();

        /// <summary>
        /// Returns the peaks of the given part of an audio file, normalised between <c>0</c> and <c>1</c>.
        /// </summary>
        /// <param name="audioFilePath">The audio file to read.</param>
        /// <param name="ffmpegPath">The ffmpeg executable.</param>
        /// <param name="startSeconds">The position the window starts at, in seconds. When <paramref name="fromEnd"/> is set, this is how far the window starts before the end of the file.</param>
        /// <param name="fromEnd">Whether <paramref name="startSeconds"/> is counted back from the end of the file.</param>
        /// <param name="durationSeconds">The length of the window, in seconds.</param>
        /// <param name="buckets">The number of peaks to produce.</param>
        /// <param name="cancellationToken">Cancels waiting for the analysis.</param>
        public static Task<double[]> GetPeaksAsync(string audioFilePath, string ffmpegPath, double startSeconds, bool fromEnd, double durationSeconds, int buckets,
                                                   CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(audioFilePath) || string.IsNullOrEmpty(ffmpegPath) || !File.Exists(audioFilePath))
                return Task.FromResult(Array.Empty<double>());

            buckets = Math.Clamp(buckets, 8, MAX_BUCKETS);
            startSeconds = Math.Max(0, startSeconds);
            durationSeconds = Math.Max(0.1, durationSeconds);

            string cacheKey;

            try
            {
                var fileInfo = new FileInfo(audioFilePath);

                cacheKey = string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}|{3:0.###}|{4}|{5:0.###}|{6}",
                    fileInfo.FullName, fileInfo.Length, fileInfo.LastWriteTimeUtc.Ticks, startSeconds, fromEnd, durationSeconds, buckets);
            }
            catch (Exception e)
            {
                Logger.Error(e, "Failed to inspect an audio file for a waveform.");
                return Task.FromResult(Array.Empty<double>());
            }

            if (cache.Count > max_cache_entries)
                cache.Clear();

            Task<double[]> peaksTask = cache.GetOrAdd(cacheKey, _ => analyseAsync(audioFilePath, ffmpegPath, startSeconds, fromEnd, durationSeconds, buckets));

            return cancellationToken.CanBeCanceled ? peaksTask.WaitAsync(cancellationToken) : peaksTask;
        }

        /// <summary>
        /// Creates a waveform that does not need the audio file. It is used while the audio of a video is not
        /// available yet, so the preview area keeps its shape.
        /// </summary>
        public static double[] CreateFallback(string seed, int buckets)
        {
            buckets = Math.Clamp(buckets, 8, MAX_BUCKETS);

            var random = new Random(string.IsNullOrEmpty(seed) ? 1 : seed.GetHashCode());
            var peaks = new double[buckets];

            for (int i = 0; i < buckets; i++)
            {
                double position = (double)i / buckets;

                // A soft envelope that is louder in the middle, with a fast random jitter on top of it.
                double envelope = 0.45 + (0.35 * Math.Sin(Math.PI * position));
                double jitter = 0.35 + (random.NextDouble() * 0.65);

                peaks[i] = Math.Clamp(envelope * jitter, 0.05, 1);
            }

            return peaks;
        }

        /// <summary>
        /// Resamples a waveform onto the given number of peaks.
        /// </summary>
        public static double[] Resample(IReadOnlyList<double> peaks, int buckets)
        {
            if (peaks == null || peaks.Count == 0 || buckets <= 0)
                return Array.Empty<double>();

            var result = new double[buckets];

            for (int i = 0; i < buckets; i++)
            {
                int from = (int)((long)i * peaks.Count / buckets);
                int to = (int)((long)(i + 1) * peaks.Count / buckets);

                if (to <= from)
                    to = from + 1;

                double max = 0;

                for (int j = from; j < to && j < peaks.Count; j++)
                    max = Math.Max(max, peaks[j]);

                result[i] = max;
            }

            return result;
        }

        private static async Task<double[]> analyseAsync(string audioFilePath, string ffmpegPath, double startSeconds, bool fromEnd, double durationSeconds, int buckets)
        {
            try
            {
                byte[] pcm = await decodePcmAsync(audioFilePath, ffmpegPath, startSeconds, fromEnd, durationSeconds).ConfigureAwait(false);

                if (pcm.Length < bytes_per_sample)
                    return Array.Empty<double>();

                return calculatePeaks(pcm, buckets, durationSeconds);
            }
            catch (Exception e)
            {
                Logger.Error(e, "Failed to analyse the waveform of an audio file.");
                return Array.Empty<double>();
            }
        }

        private static double[] calculatePeaks(byte[] pcm, int buckets, double requestedSeconds)
        {
            int sampleCount = pcm.Length / bytes_per_sample;
            var peaks = new double[buckets];
            double loudest = 0;

            // The file can end before the requested window does. The peaks then only fill the beginning of the
            // window, which keeps the waveform lined up with the time it is drawn on instead of stretching it.
            double actualSeconds = sampleCount / (double)sample_rate;
            int filled = requestedSeconds <= 0
                ? buckets
                : Math.Clamp((int)Math.Round(buckets * Math.Min(1, actualSeconds / requestedSeconds)), 1, buckets);

            for (int bucket = 0; bucket < filled; bucket++)
            {
                int from = (int)((long)bucket * sampleCount / filled);
                int to = (int)((long)(bucket + 1) * sampleCount / filled);

                if (to <= from)
                    to = from + 1;

                double max = 0;

                for (int sample = from; sample < to && sample < sampleCount; sample++)
                    max = Math.Max(max, Math.Abs(BitConverter.ToInt16(pcm, sample * bytes_per_sample)) / 32768d);

                peaks[bucket] = max;
                loudest = Math.Max(loudest, max);
            }

            if (loudest <= 0)
                return peaks;

            // Normalising makes quiet parts of a track visible without changing their relation to each other.
            for (int i = 0; i < peaks.Length; i++)
                peaks[i] = Math.Clamp(peaks[i] / loudest, 0, 1);

            return peaks;
        }

        private static async Task<byte[]> decodePcmAsync(string audioFilePath, string ffmpegPath, double startSeconds, bool fromEnd, double durationSeconds)
        {
            var startInfo = new ProcessStartInfo(ffmpegPath)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };

            startInfo.ArgumentList.Add("-hide_banner");
            startInfo.ArgumentList.Add("-loglevel");
            startInfo.ArgumentList.Add("error");
            startInfo.ArgumentList.Add("-nostdin");

            if (fromEnd)
            {
                // The window starts the given distance before the end and is decoded forwards from there, so the
                // part that was asked for is the part that is drawn even when the window reaches past the file end.
                startInfo.ArgumentList.Add("-sseof");
                startInfo.ArgumentList.Add((-Math.Max(0, startSeconds)).ToString(CultureInfo.InvariantCulture));
            }
            else if (startSeconds > 0)
            {
                startInfo.ArgumentList.Add("-ss");
                startInfo.ArgumentList.Add(startSeconds.ToString(CultureInfo.InvariantCulture));
            }

            startInfo.ArgumentList.Add("-i");
            startInfo.ArgumentList.Add(audioFilePath);
            startInfo.ArgumentList.Add("-t");
            startInfo.ArgumentList.Add(durationSeconds.ToString(CultureInfo.InvariantCulture));
            startInfo.ArgumentList.Add("-map");
            startInfo.ArgumentList.Add("0:a:0");
            startInfo.ArgumentList.Add("-ac");
            startInfo.ArgumentList.Add("1");
            startInfo.ArgumentList.Add("-ar");
            startInfo.ArgumentList.Add(sample_rate.ToString(CultureInfo.InvariantCulture));
            startInfo.ArgumentList.Add("-f");
            startInfo.ArgumentList.Add("s16le");
            startInfo.ArgumentList.Add("pipe:1");

            using (var process = Process.Start(startInfo))
            {
                if (process == null)
                    return Array.Empty<byte>();

                using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20)))
                {
                    try
                    {
                        Task<byte[]> outputTask = readAllBytesAsync(process.StandardOutput.BaseStream, timeout.Token);
                        Task<string> errorTask = process.StandardError.ReadToEndAsync();

                        await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);

                        byte[] output = await outputTask.ConfigureAwait(false);
                        await errorTask.ConfigureAwait(false);

                        return process.ExitCode == 0 ? output : Array.Empty<byte>();
                    }
                    catch (Exception e)
                    {
                        Logger.Error(e, "ffmpeg failed while decoding a waveform.");

                        try
                        {
                            process.Kill(true);
                        }
                        catch
                        {
                            // ignored
                        }

                        return Array.Empty<byte>();
                    }
                }
            }
        }

        private static async Task<byte[]> readAllBytesAsync(Stream stream, CancellationToken cancellationToken)
        {
            using (var memoryStream = new MemoryStream())
            {
                await stream.CopyToAsync(memoryStream, 81920, cancellationToken).ConfigureAwait(false);
                return memoryStream.ToArray();
            }
        }
    }
}
