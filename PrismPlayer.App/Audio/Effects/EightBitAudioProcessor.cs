// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;

namespace PrismPlayer.App.Audio.Effects
{
    internal sealed class EightBitAudioProcessor
    {
        private readonly float[] heldSamples = new float[2];
        private double phase;

        public void Process(float[] samples, int bitDepth, float downsampleRatio)
        {
            bitDepth = Math.Clamp(bitDepth, 4, 8);
            downsampleRatio = Math.Clamp(downsampleRatio, 0.1f, 1f);

            int negativeLevels = 1 << (bitDepth - 1);
            int positiveLevels = negativeLevels - 1;

            for (int i = 0; i < samples.Length; i += 2)
            {
                bool refresh = phase <= 0;

                if (refresh)
                {
                    heldSamples[0] = quantize(samples[i], negativeLevels, positiveLevels);

                    if (i + 1 < samples.Length)
                        heldSamples[1] = quantize(samples[i + 1], negativeLevels, positiveLevels);
                }

                samples[i] = heldSamples[0];

                if (i + 1 < samples.Length)
                    samples[i + 1] = heldSamples[1];

                phase += downsampleRatio;
                if (phase >= 1)
                    phase -= 1;
            }
        }

        private static float quantize(float sample, int negativeLevels, int positiveLevels)
        {
            sample = Math.Clamp(sample, -1f, 1f);

            if (sample < 0)
                return MathF.Round(sample * negativeLevels) / negativeLevels;

            return MathF.Round(sample * positiveLevels) / positiveLevels;
        }
    }
}
