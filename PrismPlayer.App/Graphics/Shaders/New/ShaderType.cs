// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

namespace PrismPlayer.App.Graphics.Shaders.New
{
    public enum ShaderType
    {
        Bloom,
        Greyscale,
        Invert,

        [ShaderStrength(1, Max = 20f, Step = 1f)]
        Chromatic,
        Mosaic,
        Noise,
        Vignette,
        Retro,
        HueShift,

        [ShaderStrength(1, ParamName = "X Strength", Tooltip = "The strength of the glitch effect on the x-axis.")]
        [ShaderStrength(2, ParamName = "Y Strength", Tooltip = "The strength of the glitch effect on the y-axis.")]
        [ShaderStrength(3, ParamName = "Block Size", Tooltip = "The size of the glitch blocks.")]
        Glitch,

        [ShaderStrength(1)]
        [ShaderStrength(2, Max = 16f, Step = 1f, ParamName = "Splits X", Tooltip = "Amount of splits on X axis.", Single = true)]
        [ShaderStrength(3, Max = 16f, Step = 1f, ParamName = "Splits Y", Tooltip = "Amount of splits on Y axis.", Single = true)]
        SplitScreen,

        [ShaderStrength(1, Min = -1f)]
        FishEye,

        [ShaderStrength(1)]
        [ShaderStrength(2, ParamName = "Scale", Tooltip = "Scale factor of each consecutive reflection.")]
        Reflections,

        CRT,

        [ShaderStrength(1, ParamName = "Intensity", Tooltip = "How strongly the 80s television effect is applied.")]
        [ShaderStrength(2, ParamName = "Curvature", Tooltip = "How strongly the picture is bent towards the edges of the tube.")]
        [ShaderStrength(3, ParamName = "Noise", Tooltip = "The amount of tape grain and tracking noise.")]
        RetroTv,

        [ShaderStrength(1, ParamName = "Intensity", Tooltip = "How strongly the 50s television effect is applied.")]
        [ShaderStrength(2, ParamName = "Curvature", Tooltip = "How strongly the picture is bent towards the edges of the tube.")]
        [ShaderStrength(3, ParamName = "Noise", Tooltip = "The amount of analogue static.")]
        FiftiesTv,

        [ShaderStrength(1, ParamName = "Interpolation", Tooltip = "How strongly the previous frame is blended into the current frame.")]
        Interpolation,

        [ShaderStrength(1, ParamName = "Motion blur", Tooltip = "How far moving content is smeared across a frame.")]
        MotionBlur,
    }
}
