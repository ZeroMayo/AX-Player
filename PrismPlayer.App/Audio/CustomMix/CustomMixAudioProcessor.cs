// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using ManagedBass.Fx;
using osu.Framework.Audio.Mixing;

namespace PrismPlayer.App.Audio.CustomMix
{
    /// <summary>
    /// Applies the spectral effects of a custom mix transition to the mixer both videos play on.
    /// </summary>
    /// <remarks>
    /// The volume curves of a transition are applied per player, because osu! only exposes the volume of a single
    /// track. Filters and the reverb are BASS effects that apply to a whole mixer, so this processor attaches them
    /// while a transition is running and removes them again as soon as the values returned to neutral, which keeps
    /// the audio untouched outside of a custom mix transition.
    /// </remarks>
    public sealed class CustomMixAudioProcessor : IDisposable
    {
        private readonly AudioMixer mixer;

        private readonly BQFParameters lowPass = new BQFParameters { lFilter = BQFType.LowPass, fBandwidth = 0, fQ = 0.7f };
        private readonly BQFParameters highPass = new BQFParameters { lFilter = BQFType.HighPass, fBandwidth = 0, fQ = 0.7f };
        private readonly BQFParameters bassShelf = new BQFParameters
        {
            lFilter = BQFType.LowShelf,
            fCenter = (float)CustomMixEffectRanges.BASS_SHELF_FREQUENCY,
            fBandwidth = 0,
            fQ = 0.7f,
        };

        private readonly ReverbParameters reverb = new ReverbParameters
        {
            fRoomSize = 0.5f,
            fDamp = 0.5f,
            fWidth = 1f,
        };

        private bool lowPassAttached;
        private bool highPassAttached;
        private bool bassShelfAttached;
        private bool reverbAttached;

        private int lastLowPassCutoff = -1;
        private int lastHighPassCutoff = -1;
        private float lastBassGain = float.NaN;
        private float lastReverbWetMix = float.NaN;

        public CustomMixAudioProcessor(AudioMixer mixer)
        {
            this.mixer = mixer ?? throw new ArgumentNullException(nameof(mixer));
        }

        /// <summary>
        /// Applies the given state to the mixer. This must be called from the update thread.
        /// </summary>
        public void Apply(CustomMixMixState state)
        {
            applyLowPass((int)Math.Round(state.LowPassCutoff));
            applyHighPass((int)Math.Round(state.HighPassCutoff));
            applyBass(state.BassGain);
            applyReverb(state.ReverbWetMix);
        }

        /// <summary>
        /// Removes every effect from the mixer, restoring the untouched audio.
        /// </summary>
        public void Reset()
        {
            detachLowPass();
            detachHighPass();
            detachBass();
            detachReverb();
        }

        private void applyLowPass(int cutoff)
        {
            cutoff = Math.Clamp(cutoff, (int)CustomMixEffectRanges.MIN_FREQUENCY, (int)CustomMixEffectRanges.MAX_FREQUENCY);

            // A cutoff at the top of the range lets everything through, so the effect is not needed at all.
            if (cutoff >= CustomMixEffectRanges.MAX_FREQUENCY)
            {
                detachLowPass();
                return;
            }

            if (cutoff == lastLowPassCutoff && lowPassAttached)
                return;

            lastLowPassCutoff = cutoff;
            lowPass.fCenter = cutoff;

            if (lowPassAttached)
                mixer.UpdateEffect(lowPass);
            else
            {
                mixer.AddEffect(lowPass);
                lowPassAttached = true;
            }
        }

        private void applyHighPass(int cutoff)
        {
            cutoff = Math.Clamp(cutoff, (int)CustomMixEffectRanges.MIN_FREQUENCY, (int)CustomMixEffectRanges.MAX_FREQUENCY);

            // A cutoff at the bottom of the range lets everything through, so the effect is not needed at all.
            if (cutoff <= CustomMixEffectRanges.MIN_FREQUENCY)
            {
                detachHighPass();
                return;
            }

            if (cutoff == lastHighPassCutoff && highPassAttached)
                return;

            lastHighPassCutoff = cutoff;
            highPass.fCenter = cutoff;

            if (highPassAttached)
                mixer.UpdateEffect(highPass);
            else
            {
                mixer.AddEffect(highPass);
                highPassAttached = true;
            }
        }

        private void applyBass(double gainDb)
        {
            float gain = (float)Math.Clamp(gainDb, CustomMixEffectRanges.MIN_BASS_GAIN, CustomMixEffectRanges.MAX_BASS_GAIN);

            // A gain of zero decibels does not change the audio.
            if (Math.Abs(gain) < 0.05f)
            {
                detachBass();
                return;
            }

            if (Math.Abs(gain - lastBassGain) < 0.05f && bassShelfAttached)
                return;

            lastBassGain = gain;
            bassShelf.fGain = gain;

            if (bassShelfAttached)
                mixer.UpdateEffect(bassShelf);
            else
            {
                mixer.AddEffect(bassShelf);
                bassShelfAttached = true;
            }
        }

        private void applyReverb(double wetMix)
        {
            float wet = (float)Math.Clamp(wetMix, 0, 1);

            // A dry mix is the audio without any reverb.
            if (wet <= 0.001f)
            {
                detachReverb();
                return;
            }

            if (Math.Abs(wet - lastReverbWetMix) < 0.001f && reverbAttached)
                return;

            lastReverbWetMix = wet;
            reverb.fWetMix = wet;

            if (reverbAttached)
                mixer.UpdateEffect(reverb);
            else
            {
                mixer.AddEffect(reverb);
                reverbAttached = true;
            }
        }

        private void detachLowPass()
        {
            if (!lowPassAttached)
                return;

            mixer.RemoveEffect(lowPass);
            lowPassAttached = false;
            lastLowPassCutoff = -1;
        }

        private void detachHighPass()
        {
            if (!highPassAttached)
                return;

            mixer.RemoveEffect(highPass);
            highPassAttached = false;
            lastHighPassCutoff = -1;
        }

        private void detachBass()
        {
            if (!bassShelfAttached)
                return;

            mixer.RemoveEffect(bassShelf);
            bassShelfAttached = false;
            lastBassGain = float.NaN;
        }

        private void detachReverb()
        {
            if (!reverbAttached)
                return;

            mixer.RemoveEffect(reverb);
            reverbAttached = false;
            lastReverbWetMix = float.NaN;
        }

        public void Dispose() => Reset();
    }
}
