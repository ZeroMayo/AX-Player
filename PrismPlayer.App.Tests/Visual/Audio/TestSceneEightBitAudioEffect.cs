// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using PrismPlayer.App.Audio.Effects;
using NUnit.Framework;

namespace PrismPlayer.App.Tests.Visual.Audio
{
    [TestFixture]
    public partial class TestSceneEightBitAudioEffect : AXPlayerTestScene
    {
        [Test]
        public void TestEightBitQuantizationUsesSignedPcmLevels()
        {
            float[] samples = { 0.5f, -0.5f, 1.2f, -1.2f };

            new EightBitAudioProcessor().Process(samples, 8, 1f);

            Assert.That(samples[0], Is.EqualTo(64f / 127f));
            Assert.That(samples[1], Is.EqualTo(-0.5f));
            Assert.That(samples[2], Is.EqualTo(1f));
            Assert.That(samples[3], Is.EqualTo(-1f));
        }

        [Test]
        public void TestDownsamplingHoldsStereoFramesAcrossBuffers()
        {
            var processor = new EightBitAudioProcessor();
            float[] firstBuffer = { 1f, 1f };
            float[] secondBuffer = { -1f, -1f, 0f, 0f };

            processor.Process(firstBuffer, 8, 0.5f);
            processor.Process(secondBuffer, 8, 0.5f);

            Assert.That(firstBuffer, Is.EqualTo(new[] { 1f, 1f }));
            Assert.That(secondBuffer, Is.EqualTo(new[] { 1f, 1f, 0f, 0f }));
        }
    }
}
