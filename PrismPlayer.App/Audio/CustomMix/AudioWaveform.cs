// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using osu.Framework.Audio.Track;
using osu.Framework.Logging;

namespace PrismPlayer.App.Audio.CustomMix
{
    /// <summary>
    /// A decoded track waveform and the time window the custom mix preview displays.
    /// </summary>
    public sealed class AudioWaveform
    {
        private const int max_cache_entries = 64;
        private static readonly ConcurrentDictionary<string, Task<AudioWaveform?>> cache = new ConcurrentDictionary<string, Task<AudioWaveform?>>();

        private AudioWaveform(Waveform waveform, double trackDuration, double windowStart, double windowDuration)
        {
            Waveform = waveform;
            TrackDuration = trackDuration;
            WindowStart = windowStart;
            WindowDuration = windowDuration;
        }

        public Waveform Waveform { get; }
        public double TrackDuration { get; }
        public double WindowStart { get; }
        public double WindowDuration { get; }

        /// <summary>
        /// Loads and analyses a track with osu.Framework's waveform decoder.
        /// </summary>
        /// <param name="audioFilePath">The audio file to read.</param>
        /// <param name="startSeconds">The start position in seconds, or the distance back from the end when <paramref name="fromEnd"/> is true.</param>
        /// <param name="fromEnd">Whether the start position is measured from the end of the file.</param>
        /// <param name="durationSeconds">The duration of the window shown by the preview.</param>
        /// <param name="cancellationToken">Cancels waiting for the analysis.</param>
        public static Task<AudioWaveform?> GetAsync(string audioFilePath, double startSeconds, bool fromEnd, double durationSeconds,
                                                    CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(audioFilePath) || !File.Exists(audioFilePath))
                return Task.FromResult<AudioWaveform?>(null);

            startSeconds = Math.Max(0, startSeconds);
            durationSeconds = Math.Max(0.1, durationSeconds);

            try
            {
                var info = new FileInfo(audioFilePath);
                string key = $"{info.FullName}|{info.Length}|{info.LastWriteTimeUtc.Ticks}|{startSeconds:0.###}|{fromEnd}|{durationSeconds:0.###}";

                if (cache.Count > max_cache_entries)
                    cache.Clear();

                Task<AudioWaveform?> task = cache.GetOrAdd(key, _ => analyseAsync(audioFilePath, startSeconds, fromEnd, durationSeconds));
                return cancellationToken.CanBeCanceled ? task.WaitAsync(cancellationToken) : task;
            }
            catch (Exception e)
            {
                Logger.Error(e, "Failed to inspect an audio file for a waveform.");
                return Task.FromResult<AudioWaveform?>(null);
            }
        }

        private static async Task<AudioWaveform?> analyseAsync(string audioFilePath, double startSeconds, bool fromEnd, double durationSeconds)
        {
            try
            {
                var waveform = new Waveform(File.OpenRead(audioFilePath));
                var points = await waveform.GetPointsAsync().ConfigureAwait(false);

                if (points.Length == 0)
                    return null;

                // Framework waveforms are sampled at the documented 1ms resolution.
                double trackDuration = points.Length / 1000d;
                double windowStart = fromEnd ? Math.Max(0, trackDuration - startSeconds) : startSeconds;
                return new AudioWaveform(waveform, trackDuration, windowStart, durationSeconds);
            }
            catch (Exception e)
            {
                Logger.Error(e, "Failed to analyse the waveform of an audio file.");
                return null;
            }
        }
    }
}
