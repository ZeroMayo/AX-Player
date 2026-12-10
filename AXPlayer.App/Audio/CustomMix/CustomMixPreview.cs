// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Diagnostics;
using System.IO;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Audio.Track;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Audio;
using osu.Framework.Graphics.Containers;
using osu.Framework.Logging;

namespace AXPlayer.App.Audio.CustomMix
{
    /// <summary>
    /// Plays a custom mix transition on its own so the user can listen to it before saving it.
    /// </summary>
    /// <remarks>
    /// The preview loads the audio of both videos again and mixes them with the same curves the playback uses. The
    /// spectral effects are BASS effects of the shared track mixer, so the preview is meant to be heard while the
    /// video is paused; the editor pauses it for as long as a preview is running.
    /// </remarks>
    public partial class CustomMixPreview : CompositeDrawable
    {
        /// <summary>
        /// How long the incoming track keeps playing after the transition is over, in seconds.
        /// </summary>
        public const double TAIL_SECONDS = 1.5;

        /// <summary>
        /// How long the preview fades out at its end, in seconds.
        /// </summary>
        public const double FADE_OUT_SECONDS = 0.25;

        /// <summary>
        /// The shortest preview that can be played, in seconds.
        /// </summary>
        public const double MIN_PREVIEW_LENGTH = 0.5;

        /// <summary>
        /// How long the audio of a preview may take to load before it is given up on, in seconds.
        /// </summary>
        public const double LOAD_TIMEOUT_SECONDS = 5;

        /// <summary>
        /// Invoked when the preview starts (<c>true</c>) or stops (<c>false</c>).
        /// </summary>
        public Action<bool>? StateChanged;

        /// <summary>
        /// Invoked when the preview reached its end on its own.
        /// </summary>
        public Action? Completed;

        /// <summary>
        /// Invoked when the audio of the preview could not be loaded, so it cannot be played.
        /// </summary>
        public Action? Failed;

        [Resolved]
        private ITrackStore tracks { get; set; } = null!;

        [Resolved]
        private AudioManager audioManager { get; set; } = null!;

        private readonly Stopwatch loadStopwatch = new Stopwatch();

        /// <summary>
        /// The slowest playback speed the preview can be heard at.
        /// </summary>
        public const double MIN_PLAYBACK_SPEED = 0.1;

        /// <summary>
        /// The fastest playback speed the preview can be heard at.
        /// </summary>
        public const double MAX_PLAYBACK_SPEED = 8;

        /// <summary>
        /// The speed the videos are played at, applied to the preview tracks so the preview sounds like the playback.
        /// </summary>
        private readonly BindableDouble previewSpeed = new BindableDouble(1)
        {
            MinValue = MIN_PLAYBACK_SPEED,
            MaxValue = MAX_PLAYBACK_SPEED,
        };

        /// <summary>
        /// Whether <c>AXPlayerSetting.AdjustPitchOnSpeedChange</c> is set, which decides whether the speed of the
        /// preview tracks changes their tempo or their pitch.
        /// </summary>
        private bool preservePitch;

        /// <summary>
        /// The position of the incoming track when the transition ended, from which the tail is measured in track
        /// time. The preview therefore keeps its length in track seconds at every playback speed.
        /// </summary>
        private double tailStartPosition;

        private DrawableTrack? outgoing;
        private DrawableTrack? incoming;
        private CustomMixTransition? transition;
        private CustomMixPlan? plan;
        private CustomMixAudioProcessor? processor;
        private bool playing;
        private bool loading;
        private double pendingTailSilence;
        private bool pendingTrimSilence;

        /// <summary>
        /// The position of the outgoing track where the preview starts, in seconds. The position of the transition is
        /// measured from it, so the preview follows the audio instead of wall-clock time.
        /// </summary>
        private double previewStartPosition;

        private bool mixEnded;

        /// <summary>
        /// Whether a transition is being previewed, or its audio is being loaded for a preview.
        /// </summary>
        public bool IsPlaying => playing || loading;

        /// <summary>
        /// How far the preview has played, from <c>0</c> to <c>1</c>.
        /// </summary>
        public double Progress { get; private set; }

        /// <summary>
        /// How long the preview of the running transition is, in seconds.
        /// </summary>
        public double PreviewLength => plan == null ? 0 : GetPreviewLength(plan);

        /// <summary>
        /// How long the preview of the given plan runs, in seconds.
        /// </summary>
        /// <remarks>
        /// The preview starts where the transition starts and keeps playing for <see cref="TAIL_SECONDS"/> after the
        /// overlap ended, so the incoming track is heard settling instead of being cut off at the end of the fade.
        /// The lead time of the transition is not a limit here: the preview only plays its first seconds, so a
        /// transition that starts early is still previewed from its beginning.
        /// </remarks>
        public static double GetPreviewLength(CustomMixPlan plan)
        {
            if (plan == null)
                throw new ArgumentNullException(nameof(plan));

            return Math.Max(MIN_PREVIEW_LENGTH, plan.Duration + TAIL_SECONDS);
        }

        /// <summary>
        /// Plays the transition from the given audio files.
        /// </summary>
        /// <param name="value">The transition to preview.</param>
        /// <param name="outgoingAudioFile">The audio file of the outgoing video.</param>
        /// <param name="incomingAudioFile">The audio file of the incoming video.</param>
        /// <param name="outgoingTailSilence">
        /// The silence detected at the end of the outgoing video, in seconds. It is passed exactly like the playback
        /// passes it, so the preview describes the same part of the track that the real transition uses.
        /// </param>
        /// <param name="trimSilence">Whether the playback skips the silence at the end of the outgoing video.</param>
        /// <param name="playbackSpeed">The speed the video is played at, so the preview sounds like the playback.</param>
        /// <param name="preservePitch">
        /// Whether the pitch is preserved at that speed, exactly like <c>AXPlayerSetting.AdjustPitchOnSpeedChange</c>
        /// is applied to the video.
        /// </param>
        public void Start(CustomMixTransition value, string outgoingAudioFile, string incomingAudioFile, double outgoingTailSilence = 0, bool trimSilence = false,
                          double playbackSpeed = 1, bool preservePitch = false)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));

            // Restarting a preview must not report a stop to the editor, because the preview keeps playing.
            stopPreview(false);

            if (string.IsNullOrEmpty(outgoingAudioFile) || string.IsNullOrEmpty(incomingAudioFile))
                return;

            if (!File.Exists(outgoingAudioFile) || !File.Exists(incomingAudioFile))
                return;

            Track? outgoingTrack = null;
            Track? incomingTrack = null;

            try
            {
                outgoingTrack = tracks.GetFromStream(File.OpenRead(outgoingAudioFile), Path.GetFileName(outgoingAudioFile));
                incomingTrack = tracks.GetFromStream(File.OpenRead(incomingAudioFile), Path.GetFileName(incomingAudioFile));
            }
            catch (Exception e)
            {
                Logger.Error(e, "Failed to load the audio of a custom mix preview.");

                outgoingTrack?.Dispose();
                incomingTrack?.Dispose();
                return;
            }

            if (outgoingTrack == null || incomingTrack == null)
            {
                Logger.Log("The audio of a custom mix preview could not be read.");

                outgoingTrack?.Dispose();
                incomingTrack?.Dispose();
                return;
            }

            transition = value.Clone();

            // Both the speed and the pitch setting can change while the preview runs, so they are applied to the
            // tracks once they are loaded and again whenever the editor reports a change.
            previewSpeed.Value = ClampPlaybackSpeed(playbackSpeed);
            this.preservePitch = preservePitch;

            // The transition cannot be placed inside the outgoing video before the length of its audio is known,
            // and tracks prepare their stream on the audio thread, so playback is started once both are loaded
            // (see beginPlayback).
            plan = null;
            pendingTailSilence = Math.Max(0, outgoingTailSilence);
            pendingTrimSilence = trimSilence;

            var outgoingDrawable = new DrawableTrack(outgoingTrack) { Volume = { Value = 1 } };
            var incomingDrawable = new DrawableTrack(incomingTrack) { Volume = { Value = 0 } };

            outgoing = outgoingDrawable;
            incoming = incomingDrawable;

            AddInternal(outgoingDrawable);
            AddInternal(incomingDrawable);

            loading = true;
            Progress = 0;
            mixEnded = false;
            tailStartPosition = 0;
            loadStopwatch.Restart();
        }

        /// <summary>
        /// Applies the speed the videos are played at to the preview, so it is heard at the same speed as the video.
        /// </summary>
        /// <param name="speed">The playback speed of the video.</param>
        /// <param name="preservePitch">Whether the pitch is preserved at that speed.</param>
        public void SetPlaybackSpeed(double speed, bool preservePitch)
        {
            previewSpeed.Value = ClampPlaybackSpeed(speed);
            this.preservePitch = preservePitch;

            applyPlaybackSpeed();
        }

        /// <summary>
        /// Clamps a playback speed to the range the preview can be heard at.
        /// </summary>
        /// <param name="speed">The playback speed of the video.</param>
        public static double ClampPlaybackSpeed(double speed)
            => double.IsFinite(speed) ? Math.Clamp(speed, MIN_PLAYBACK_SPEED, MAX_PLAYBACK_SPEED) : 1;

        /// <summary>
        /// Adjusts both preview tracks to the playback speed. The pitch setting decides whether the speed changes the
        /// tempo of the tracks or keeps it and shifts their pitch instead, exactly like the video player does it.
        /// </summary>
        private void applyPlaybackSpeed()
        {
            AdjustableProperty applied = preservePitch ? AdjustableProperty.Frequency : AdjustableProperty.Tempo;
            AdjustableProperty removed = preservePitch ? AdjustableProperty.Tempo : AdjustableProperty.Frequency;

            foreach (DrawableTrack? track in new[] { outgoing, incoming })
            {
                if (track == null)
                    continue;

                track.RemoveAllAdjustments(removed);
                track.RemoveAllAdjustments(applied);

                // A track that is played at its normal speed needs no adjustment at all.
                if (Math.Abs(previewSpeed.Value - 1) > 0.0001)
                    track.AddAdjustment(applied, previewSpeed);
            }
        }

        /// <summary>
        /// Starts the playback of both tracks, which can only be done once their audio is ready.
        /// </summary>
        private void beginPlayback()
        {
            loading = false;
            loadStopwatch.Reset();

            if (outgoing == null || incoming == null || transition == null)
                return;

            double outgoingLength = outgoing.Length / 1000;
            double incomingLength = incoming.Length / 1000;

            if (outgoingLength <= 0 || incomingLength <= 0)
            {
                Logger.Log("The audio of a custom mix preview could not be read, so it is not played.");

                fail();
                return;
            }

            // Exactly the plan the playback creates for the boundary, so the preview and the real transition use the
            // same part of the outgoing track.
            plan = CustomMixPlan.FromTransition(transition, outgoingLength, pendingTailSilence, pendingTrimSilence);

            // Both tracks start at the moment the transition begins; the incoming track may start further inside
            // its own video when the user moved its start. The outgoing track starts at the same position the video
            // reaches when the playback begins the transition.
            previewStartPosition = Math.Clamp(outgoingLength - plan.OutgoingTailSilence - plan.StartLead, 0, outgoingLength);

            outgoing.Seek(previewStartPosition * 1000);
            incoming.Seek(Math.Clamp(plan.IncomingStartOffset, 0, incomingLength) * 1000);

            applyPlaybackSpeed();

            outgoing.Start();
            incoming.Start();

            playing = true;
            Progress = 0;
            mixEnded = false;
            tailStartPosition = 0;

            StateChanged?.Invoke(true);
        }

        /// <summary>
        /// Releases a preview that could not be played and tells the editor about it.
        /// </summary>
        private void fail()
        {
            stopPreview(false);
            Failed?.Invoke();
        }

        /// <summary>
        /// Stops the preview and releases its audio.
        /// </summary>
        public void Stop() => stopPreview(true);

        private void stopPreview(bool notify)
        {
            bool wasPlaying = playing;

            playing = false;
            loading = false;
            Progress = 0;
            loadStopwatch.Reset();
            tailStartPosition = 0;
            transition = null;
            plan = null;
            pendingTailSilence = 0;
            pendingTrimSilence = false;
            previewStartPosition = 0;
            mixEnded = false;

            release();
            processor?.Reset();

            if (wasPlaying && notify)
                StateChanged?.Invoke(false);
        }

        protected override void Update()
        {
            base.Update();

            if (loading)
            {
                if (outgoing is { TrackLoaded: true } && incoming is { TrackLoaded: true })
                {
                    beginPlayback();
                    return;
                }

                if (loadStopwatch.Elapsed.TotalSeconds >= LOAD_TIMEOUT_SECONDS)
                {
                    Logger.Log("The audio of a custom mix preview did not finish loading in time, so it is not played.");

                    fail();
                }

                return;
            }

            if (!playing || plan == null || transition == null || outgoing == null || incoming == null)
                return;

            double previewLength = GetPreviewLength(plan);

            // The playback derives the position inside the transition from the position of the outgoing audio, so the
            // preview does the same instead of counting wall-clock time. The audio starts a few milliseconds after it
            // is started, and measuring from it keeps the preview and the real transition sample-aligned.
            double elapsed = Math.Max(0, outgoing.CurrentTime / 1000 - previewStartPosition);

            // The playback ends the outgoing with the transition, so the preview marks the same point.
            if (!mixEnded && (elapsed >= plan.Duration || outgoing.HasCompleted))
            {
                mixEnded = true;
                tailStartPosition = incoming.CurrentTime / 1000;
            }

            if (!mixEnded)
            {
                double mixProgress = Math.Clamp(elapsed / Math.Max(0.1, plan.Duration), 0, 1);
                CustomMixMixState state = CustomMixEvaluator.Evaluate(transition, mixProgress);

                // The preview fades out instead of being cut off, which would sound like a click.
                double fadeOut = Math.Clamp((previewLength - elapsed) / FADE_OUT_SECONDS, 0, 1);

                outgoing.Volume.Value = state.OutgoingVolume * fadeOut;
                incoming.Volume.Value = state.IncomingVolume * fadeOut;

                applyEffects(state);

                Progress = Math.Clamp(elapsed / previewLength, 0, 1);
                return;
            }

            // The transition is over: the outgoing is dropped and the incoming keeps playing on its own, exactly like
            // the playback continues with the next video.
            double tailElapsed = Math.Max(0, incoming.CurrentTime / 1000 - tailStartPosition);
            double totalElapsed = plan.Duration + tailElapsed;

            CustomMixMixState endState = CustomMixEvaluator.Evaluate(transition, 1);

            // Only the video of the outgoing ends with the transition, so its audio keeps playing to its end with
            // the volume the curves leave it at, just like the playback continues it.
            outgoing.Volume.Value = endState.OutgoingVolume;
            incoming.Volume.Value = Math.Clamp((previewLength - totalElapsed) / FADE_OUT_SECONDS, 0, 1);

            // The playback drops the effects of the transition together with the outgoing track.
            applyEffects(CustomMixMixState.Neutral);

            Progress = Math.Clamp(totalElapsed / previewLength, 0, 1);

            if (tailElapsed < TAIL_SECONDS)
                return;

            // The preview ran to its end on its own, so the editor is told that it stopped just like the user
            // stopping it, but without a stop being requested.
            stopPreview(false);
            Progress = 1;

            StateChanged?.Invoke(false);
            Completed?.Invoke();
        }

        private void applyEffects(CustomMixMixState state)
        {
            processor ??= new CustomMixAudioProcessor(audioManager.TrackMixer);

            if (state.IsNeutral)
                processor.Reset();
            else
                processor.Apply(state);
        }

        protected override void Dispose(bool isDisposing)
        {
            if (isDisposing)
            {
                // The callbacks must not run while the preview is torn down together with the rest of the editor,
                // and its tracks are children of this drawable, so they are disposed together with it.
                loadStopwatch.Reset();
                tailStartPosition = 0;
                playing = false;
                loading = false;
                Progress = 0;
                transition = null;
                plan = null;
                mixEnded = false;
                previewStartPosition = 0;

                stopTracks();

                processor?.Dispose();
                processor = null;
            }

            base.Dispose(isDisposing);
        }

        /// <summary>
        /// Stops both tracks and lets them be removed from the drawable hierarchy, which disposes them.
        /// </summary>
        private void release()
        {
            if (outgoing != null)
            {
                DrawableTrack track = outgoing;
                outgoing = null;

                track.Stop();
                track.Expire();
            }

            if (incoming != null)
            {
                DrawableTrack track = incoming;
                incoming = null;

                track.Stop();
                track.Expire();
            }
        }

        /// <summary>
        /// Stops both tracks without expiring them, because the drawable hierarchy that holds them is being disposed.
        /// </summary>
        private void stopTracks()
        {
            outgoing?.Stop();
            incoming?.Stop();

            outgoing = null;
            incoming = null;
        }
    }
}
