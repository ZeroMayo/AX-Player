// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using PrismPlayer.App.Config;
using PrismPlayer.App.Graphics.Caption;
using NUnit.Framework;
using osu.Framework.Graphics.Sprites;

namespace PrismPlayer.App.Tests.Graphics
{
    [TestFixture]
    public class TestCaptionFontResolver
    {
        [Test]
        public void CustomFamilyTakesPrecedence()
        {
            FontUsage font = CaptionFontResolver.Resolve(CaptionFonts.Rubik, "MyFont");

            Assert.That(font.Family, Is.EqualTo("MyFont"));
            Assert.That(font.Weight, Is.EqualTo("Regular"));
        }

        [Test]
        public void BuiltInFontWithBoldInstanceUsesBold()
        {
            FontUsage font = CaptionFontResolver.Resolve(CaptionFonts.Rubik, null);

            Assert.That(font.Family, Is.EqualTo("Rubik"));
            Assert.That(font.Weight, Is.EqualTo("Bold"));
        }

        [Test]
        public void BuiltInFontWithoutBoldInstanceStaysRegular()
        {
            FontUsage font = CaptionFontResolver.Resolve(CaptionFonts.Hippie, null);

            Assert.That(font.Family, Is.EqualTo("Hippie"));
            Assert.That(font.Weight, Is.EqualTo("Regular"));
        }

        [Test]
        public void BoldCanBeDisabled()
        {
            FontUsage font = CaptionFontResolver.Resolve(CaptionFonts.Rubik, null, false);

            Assert.That(font.Weight, Is.EqualTo("Regular"));
        }
    }
}
