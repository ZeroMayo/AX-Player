// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Runtime.InteropServices;
using ManagedBass;
using osu.Framework.Audio.Mixing;

namespace AXPlayer.App.Audio
{
    /// <summary>
    /// Attaches the Smart Mix chain to a BASS mixer through a DSP callback, so every track routed to that
    /// mixer is shaped by the profile that is currently active.
    /// </summary>
    public sealed class SmartMixProcessor : IDisposable
    {
        private const int format_fallback_attempts = 32;

        private readonly AudioMixer mixer;
        private readonly DSPProcedure procedure;
        private readonly SmartMixEqualizer equalizer = new SmartMixEqualizer();

        private float[] sampleBuffer = Array.Empty<float>();
        private int sampleRate;
        private int channels;
        private bool formatKnown;
        private int formatFailureCount;

        private SmartMixSettingsState targetState = SmartMixSettingsState.Neutral;

        /// <summary>
        /// Whether the processor is currently attached to the mixer.
        /// </summary>
        public bool IsAttached { get; private set; }

        /// <summary>
        /// The state the processor is moving towards.
        /// </summary>
        public SmartMixSettingsState TargetState => targetState;

        /// <summary>
        /// Whether the processor is currently passing audio through unmodified.
        /// </summary>
        public bool IsNeutral => targetState.IsNeutral && equalizer.IsNeutral;

        public SmartMixProcessor(AudioMixer mixer)
        {
            this.mixer = mixer ?? throw new ArgumentNullException(nameof(mixer));
            procedure = new DSPProcedure(process);
        }

        /// <summary>
        /// Sets the parameters the processor moves towards.
        /// </summary>
        public void SetState(SmartMixSettingsState state)
        {
            targetState = state;
            equalizer.SetTarget(state);
        }

        /// <summary>
        /// Sets the processor to the given profile.
        /// </summary>
        public void SetProfile(SmartMixProfile profile) => SetState(profile.ToState());

        /// <summary>
        /// Sets the processor to a blend of two profiles. The weights are the gains of the two tracks, so the
        /// blended profile follows the equal-power crossfade envelope.
        /// </summary>
        public void SetBlend(SmartMixProfile outgoing, double outgoingWeight, SmartMixProfile incoming, double incomingWeight)
            => SetState(SmartMixSettingsState.Blend(outgoing, outgoingWeight, incoming, incomingWeight));

        /// <summary>
        /// Removes every effect from the audio.
        /// </summary>
        public void SetNeutral() => SetState(SmartMixSettingsState.Neutral);

        /// <summary>
        /// Adds the processor to the mixer, if it is not attached yet.
        /// </summary>
        public void Attach()
        {
            if (IsAttached)
                return;

            formatKnown = false;
            formatFailureCount = 0;
            equalizer.Reset();
            mixer.AddDSP(procedure, 2);
            IsAttached = true;
        }

        /// <summary>
        /// Removes the processor from the mixer, if it is attached. The configured state is kept.
        /// </summary>
        public void Detach()
        {
            if (!IsAttached)
                return;

            mixer.RemoveDSP(procedure);
            IsAttached = false;
            equalizer.Reset();
        }

        private unsafe void process(int handle, int channel, IntPtr buffer, int length, IntPtr user)
        {
            if (length <= 0)
                return;

            if (!formatKnown && !resolveFormat(handle))
                return;

            int sampleCount = length / sizeof(float);

            if (sampleCount <= 0)
                return;

            // A neutral processor is exactly an identity filter, so the whole block can be skipped.
            if (equalizer.IsNeutral && targetState.IsNeutral)
                return;

            if (sampleBuffer.Length < sampleCount)
                sampleBuffer = new float[sampleCount];

            Marshal.Copy(buffer, sampleBuffer, 0, sampleCount);
            equalizer.Process(sampleBuffer, sampleCount, channels, sampleRate);
            Marshal.Copy(sampleBuffer, 0, buffer, sampleCount);
        }

        private bool resolveFormat(int handle)
        {
            if (tryReadChannelFormat(handle))
                return true;

            // BASS can briefly report an invalid handle while devices are being initialised or freed.
            // Never let that escape the audio thread, and do not keep querying forever.
            if (++formatFailureCount < format_fallback_attempts)
                return false;

            return useKnownMixerFormat();
        }

        private bool tryReadChannelFormat(int handle)
        {
            try
            {
                ChannelInfo info = Bass.ChannelGetInfo(handle);

                if (info.Frequency <= 0 || info.Channels <= 0)
                    return false;

                sampleRate = info.Frequency;
                channels = info.Channels;
                formatKnown = true;
                return true;
            }
            catch (BassException)
            {
                return false;
            }
        }

        private bool useKnownMixerFormat()
        {
            // osu! mixers are always created with a fixed 44100 Hz, stereo format (see BassAudioMixer.createMixer).
            // Using that known format keeps the processor working even when BASS cannot report the channel info.
            sampleRate = 44100;
            channels = 2;
            formatKnown = true;
            return true;
        }

        public void Dispose() => Detach();
    }
}
