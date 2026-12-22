// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Graphics;

namespace PrismPlayer.App.Graphics.Shaders.New.FiftiesTV
{
    /// <summary>
    /// Recreates a 1950s monochrome television with a curved tube, soft phosphor,
    /// scanlines, gentle flicker and analogue static.
    /// </summary>
    public partial class FiftiesTvContainer : VideoNewShaderContainer
    {
        protected override string FragmentShader => "FiftiesTV";
        public override ShaderType Type => ShaderType.FiftiesTv;
        protected override DrawNode CreateShaderDrawNode() => new FiftiesTvDrawNode(this, SharedData);

        private float curvature = 0.35f;
        private float noise = 0.25f;
        private float elapsedTime;

        public float Curvature
        {
            get => curvature;
            set
            {
                if (value == curvature)
                    return;

                curvature = value;
                Invalidate(Invalidation.DrawNode);
            }
        }

        public float Noise
        {
            get => noise;
            set
            {
                if (value == noise)
                    return;

                noise = value;
                Invalidate(Invalidation.DrawNode);
            }
        }

        public float ElapsedTime => elapsedTime;

        protected override void Update()
        {
            elapsedTime = (float)((Time.Current / 1000.0) % 3600.0);
            base.Update();
        }
    }
}
