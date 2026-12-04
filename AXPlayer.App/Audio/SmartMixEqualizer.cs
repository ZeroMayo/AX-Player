// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;

namespace AXPlayer.App.Audio
{
    /// <summary>
    /// Applies a <see cref="SmartMixSettingsState"/> to interleaved 32-bit float samples. The chain is
    /// gain, low shelf, high shelf, high-pass and low-pass, in that order, and every parameter is smoothed
    /// so changing a profile while audio is playing does not produce zipper noise.
    /// </summary>
    public sealed class SmartMixEqualizer
    {
        /// <summary>
        /// How quickly the parameters follow their targets, per block. Keeps profile changes click free.
        /// </summary>
        private const double smoothing_factor = 0.25;

        private const double settled_volume = 0.0005;
        private const double settled_gain_db = 0.002;
        private const double settled_frequency = 0.05;

        private const double coefficient_update_threshold_db = 0.0005;
        private const double coefficient_update_threshold_frequency = 0.01;

        private const double active_gain_db = 0.001;

        private double targetVolumeGain = 1;
        private double targetLowShelfDb;
        private double targetHighShelfDb;
        private double targetHighPassFrequency = SmartMixProfile.HIGH_PASS_MIN_FREQUENCY;
        private double targetLowPassFrequency = SmartMixProfile.LOW_PASS_MAX_FREQUENCY;
        private bool targetHighPassActive;
        private bool targetLowPassActive;

        private double currentVolumeGain = 1;
        private double currentLowShelfDb;
        private double currentHighShelfDb;
        private double currentHighPassFrequency = SmartMixProfile.HIGH_PASS_MIN_FREQUENCY;
        private double currentLowPassFrequency = SmartMixProfile.LOW_PASS_MAX_FREQUENCY;

        private double appliedLowShelfDb = double.NaN;
        private double appliedHighShelfDb = double.NaN;
        private double appliedHighPassFrequency = double.NaN;
        private double appliedLowPassFrequency = double.NaN;
        private double coefficientSampleRate = double.NaN;

        private BiquadState[] lowShelfState = Array.Empty<BiquadState>();
        private BiquadState[] highShelfState = Array.Empty<BiquadState>();
        private BiquadState[] highPassState = Array.Empty<BiquadState>();
        private BiquadState[] lowPassState = Array.Empty<BiquadState>();
        private int stateChannels;

        /// <summary>
        /// Whether the equalizer is currently passing samples through unmodified.
        /// </summary>
        public bool IsNeutral { get; private set; } = true;

        /// <summary>
        /// Sets the parameters the equalizer moves towards.
        /// </summary>
        public void SetTarget(SmartMixSettingsState state)
        {
            targetVolumeGain = Math.Clamp(state.VolumeGain, 0, 8);
            targetLowShelfDb = Math.Clamp(state.LowShelfGainDb, -24, 24);
            targetHighShelfDb = Math.Clamp(state.HighShelfGainDb, -24, 24);
            // Inactive filters keep sweeping towards their transparent endpoints instead of being cut off,
            // so releasing a filter never produces a click.
            targetHighPassFrequency = state.HighPassFrequency;
            targetLowPassFrequency = state.LowPassFrequency;
            targetHighPassActive = state.HighPassActive;
            targetLowPassActive = state.LowPassActive;
        }

        /// <summary>
        /// Jumps to the current targets and clears every filter history.
        /// </summary>
        public void Reset()
        {
            currentVolumeGain = targetVolumeGain;
            currentLowShelfDb = targetLowShelfDb;
            currentHighShelfDb = targetHighShelfDb;
            currentHighPassFrequency = targetHighPassFrequency;
            currentLowPassFrequency = targetLowPassFrequency;

            appliedLowShelfDb = double.NaN;
            appliedHighShelfDb = double.NaN;
            appliedHighPassFrequency = double.NaN;
            appliedLowPassFrequency = double.NaN;

            clearState();
        }

        /// <summary>
        /// Processes a block of interleaved samples in place.
        /// </summary>
        public void Process(float[] buffer, int sampleCount, int channels, int sampleRate)
        {
            if (buffer == null)
                throw new ArgumentNullException(nameof(buffer));

            if (sampleCount <= 0 || channels <= 0 || sampleRate <= 0)
                return;

            sampleCount = Math.Min(sampleCount, buffer.Length);

            smoothParameters();

            bool lowShelfActive = Math.Abs(currentLowShelfDb) > active_gain_db;
            bool highShelfActive = Math.Abs(currentHighShelfDb) > active_gain_db;

            // Keep a filter engaged until it has swept back to its transparent endpoint.
            bool highPassActive = targetHighPassActive || currentHighPassFrequency > SmartMixProfile.HIGH_PASS_MIN_FREQUENCY + settled_frequency;
            bool lowPassActive = targetLowPassActive || currentLowPassFrequency < SmartMixProfile.LOW_PASS_MAX_FREQUENCY - settled_frequency;

            bool isNeutral = !lowShelfActive
                             && !highShelfActive
                             && !highPassActive
                             && !lowPassActive
                             && Math.Abs(currentVolumeGain - 1) < settled_volume;

            if (isNeutral)
            {
                if (!IsNeutral)
                {
                    // Drop the history of the previous response so re-engaging does not start with stale samples.
                    IsNeutral = true;
                    clearState();
                }

                return;
            }

            IsNeutral = false;

            ensureState(channels);
            updateCoefficients(sampleRate, lowShelfActive, highShelfActive, highPassActive, lowPassActive);

            int frames = sampleCount / channels;
            double volumeGain = currentVolumeGain;

            for (int frame = 0; frame < frames; frame++)
            {
                int sampleOffset = frame * channels;

                for (int channel = 0; channel < channels; channel++)
                {
                    double sample = buffer[sampleOffset + channel] * volumeGain;

                    if (lowShelfActive)
                        sample = lowShelfState[channel].Process(sample);

                    if (highShelfActive)
                        sample = highShelfState[channel].Process(sample);

                    if (highPassActive)
                        sample = highPassState[channel].Process(sample);

                    if (lowPassActive)
                        sample = lowPassState[channel].Process(sample);

                    buffer[sampleOffset + channel] = (float)sample;
                }
            }
        }

        private void smoothParameters()
        {
            currentVolumeGain = smooth(currentVolumeGain, targetVolumeGain, settled_volume);
            currentLowShelfDb = smooth(currentLowShelfDb, targetLowShelfDb, settled_gain_db);
            currentHighShelfDb = smooth(currentHighShelfDb, targetHighShelfDb, settled_gain_db);
            currentHighPassFrequency = smooth(currentHighPassFrequency, targetHighPassFrequency, settled_frequency);
            currentLowPassFrequency = smooth(currentLowPassFrequency, targetLowPassFrequency, settled_frequency);
        }

        private static double smooth(double current, double target, double settledThreshold)
        {
            if (current == target)
                return current;

            double next = current + (target - current) * smoothing_factor;

            return Math.Abs(target - next) < settledThreshold ? target : next;
        }

        private void ensureState(int channels)
        {
            if (stateChannels == channels)
                return;

            stateChannels = channels;
            lowShelfState = new BiquadState[channels];
            highShelfState = new BiquadState[channels];
            highPassState = new BiquadState[channels];
            lowPassState = new BiquadState[channels];
        }

        private void clearState()
        {
            for (int channel = 0; channel < lowShelfState.Length; channel++)
            {
                lowShelfState[channel].Clear();
                highShelfState[channel].Clear();
                highPassState[channel].Clear();
                lowPassState[channel].Clear();
            }
        }

        private void updateCoefficients(double sampleRate, bool lowShelfActive, bool highShelfActive, bool highPassActive, bool lowPassActive)
        {
            if (coefficientSampleRate != sampleRate)
            {
                coefficientSampleRate = sampleRate;
                appliedLowShelfDb = double.NaN;
                appliedHighShelfDb = double.NaN;
                appliedHighPassFrequency = double.NaN;
                appliedLowPassFrequency = double.NaN;
            }

            if (lowShelfActive && (double.IsNaN(appliedLowShelfDb) || Math.Abs(appliedLowShelfDb - currentLowShelfDb) > coefficient_update_threshold_db))
            {
                SmartMixBiquad biquad = SmartMixCurve.LowShelf(SmartMixProfile.LOW_SHELF_FREQUENCY, currentLowShelfDb, SmartMixProfile.SHELF_Q, sampleRate);

                for (int channel = 0; channel < stateChannels; channel++)
                    lowShelfState[channel].SetCoefficients(biquad);

                appliedLowShelfDb = currentLowShelfDb;
            }

            if (highShelfActive && (double.IsNaN(appliedHighShelfDb) || Math.Abs(appliedHighShelfDb - currentHighShelfDb) > coefficient_update_threshold_db))
            {
                SmartMixBiquad biquad = SmartMixCurve.HighShelf(SmartMixProfile.HIGH_SHELF_FREQUENCY, currentHighShelfDb, SmartMixProfile.SHELF_Q, sampleRate);

                for (int channel = 0; channel < stateChannels; channel++)
                    highShelfState[channel].SetCoefficients(biquad);

                appliedHighShelfDb = currentHighShelfDb;
            }

            if (highPassActive && (double.IsNaN(appliedHighPassFrequency) || Math.Abs(appliedHighPassFrequency - currentHighPassFrequency) > coefficient_update_threshold_frequency))
            {
                SmartMixBiquad biquad = SmartMixCurve.HighPass(currentHighPassFrequency, SmartMixProfile.FILTER_Q, sampleRate);

                for (int channel = 0; channel < stateChannels; channel++)
                    highPassState[channel].SetCoefficients(biquad);

                appliedHighPassFrequency = currentHighPassFrequency;
            }

            if (lowPassActive && (double.IsNaN(appliedLowPassFrequency) || Math.Abs(appliedLowPassFrequency - currentLowPassFrequency) > coefficient_update_threshold_frequency))
            {
                SmartMixBiquad biquad = SmartMixCurve.LowPass(currentLowPassFrequency, SmartMixProfile.FILTER_Q, sampleRate);

                for (int channel = 0; channel < stateChannels; channel++)
                    lowPassState[channel].SetCoefficients(biquad);

                appliedLowPassFrequency = currentLowPassFrequency;
            }
        }

        private struct BiquadState
        {
            private double b0, b1, b2, a1, a2;
            private double x1, x2, y1, y2;

            public void SetCoefficients(SmartMixBiquad biquad)
            {
                if (biquad.A0 == 0)
                {
                    b0 = 1;
                    b1 = b2 = a1 = a2 = 0;
                    return;
                }

                b0 = biquad.B0 / biquad.A0;
                b1 = biquad.B1 / biquad.A0;
                b2 = biquad.B2 / biquad.A0;
                a1 = biquad.A1 / biquad.A0;
                a2 = biquad.A2 / biquad.A0;
            }

            public double Process(double sample)
            {
                double output = b0 * sample + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;

                x2 = x1;
                x1 = sample;
                y2 = y1;
                y1 = output;

                return output;
            }

            public void Clear()
            {
                x1 = x2 = y1 = y2 = 0;
            }
        }
    }
}
