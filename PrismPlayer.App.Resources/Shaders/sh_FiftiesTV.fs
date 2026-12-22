layout(std140, set = 0, binding = 0) uniform m_FiftiesTvParameters
{
    mediump vec2 g_TexSize;
    mediump float g_Strength;
    mediump float g_Curvature;
    mediump float g_Noise;
    mediump float g_Time;
};

layout(set = 1, binding = 0) uniform highp texture2D m_Texture;
layout(set = 1, binding = 1) uniform highp sampler m_Sampler;

layout(location = 0) out vec4 o_Colour;

const highp float PI = 3.14159265359;
const highp vec3 luma_weights = vec3(0.2126, 0.7152, 0.0722);

highp vec4 sampleTexture(highp vec2 uv)
{
    return texture(sampler2D(m_Texture, m_Sampler), clamp(uv, vec2(0.0), vec2(1.0)));
}

highp vec4 sampleBilinear(highp vec2 uv)
{
    highp vec2 position = clamp(uv, vec2(0.0), vec2(1.0)) * g_TexSize - 0.5;
    highp vec2 base = floor(position);
    highp vec2 fraction = position - base;
    highp vec2 max_base = g_TexSize - 1.0;

    highp vec2 p00 = clamp(base, vec2(0.0), max_base);
    highp vec2 p10 = clamp(base + vec2(1.0, 0.0), vec2(0.0), max_base);
    highp vec2 p01 = clamp(base + vec2(0.0, 1.0), vec2(0.0), max_base);
    highp vec2 p11 = clamp(base + vec2(1.0, 1.0), vec2(0.0), max_base);

    highp vec4 top = mix(sampleTexture((p00 + 0.5) / g_TexSize), sampleTexture((p10 + 0.5) / g_TexSize), fraction.x);
    highp vec4 bottom = mix(sampleTexture((p01 + 0.5) / g_TexSize), sampleTexture((p11 + 0.5) / g_TexSize), fraction.x);
    return mix(top, bottom, fraction.y);
}

highp float hash21(highp vec2 p)
{
    highp vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}

void main(void)
{
    highp vec2 uv = gl_FragCoord.xy / g_TexSize;
    highp vec4 source = sampleTexture(uv);

    if (g_Strength <= 0.0)
    {
        o_Colour = source;
        return;
    }

    highp float strength = clamp(g_Strength, 0.0, 1.0);
    highp vec2 centred = uv * 2.0 - 1.0;
    highp float radiusSquared = dot(centred, centred);

    // A compact, rounded tube with gentle barrel distortion.
    highp vec2 screen = abs(centred) - vec2(0.94);
    highp float cornerRadius = 0.13;
    highp float screenDistance = length(max(screen + cornerRadius, vec2(0.0))) + min(max(screen.x, screen.y), 0.0) - cornerRadius;
    highp float screenMask = 1.0 - smoothstep(-max(fwidth(screenDistance), 0.0001), max(fwidth(screenDistance), 0.0001), screenDistance);

    highp vec2 warped = centred * (1.0 + 0.09 * g_Curvature * strength * radiusSquared) * 0.5 + 0.5;
    highp vec2 texel = 1.0 / g_TexSize;

    // The picture has a little softness and the narrow tonal range of an early phosphor display.
    highp vec4 picture = sampleBilinear(warped);
    highp float luma = dot(picture.rgb, luma_weights);
    highp float monochrome = clamp((luma - 0.5) * 1.12 + 0.5, 0.0, 1.0);
    highp vec3 phosphor = mix(vec3(0.025, 0.03, 0.025), vec3(0.91, 0.94, 0.88), monochrome);

    highp float scanlinePhase = uv.y * g_TexSize.y * PI;
    highp float scanline = 0.86 + 0.14 * cos(scanlinePhase);
    highp float flicker = 0.985 + 0.015 * sin(g_Time * 8.0);
    phosphor *= scanline * flicker;

    // Faint analogue static and a soft glow towards the centre of the tube.
    highp vec2 noisePosition = floor(gl_FragCoord.xy) + floor(g_Time * 24.0) * vec2(17.0, 31.0);
    highp float grain = hash21(noisePosition) - 0.5;
    phosphor += grain * 0.10 * g_Noise * strength;
    highp float vignette = 1.0 - 0.28 * smoothstep(0.1, 1.5, radiusSquared);
    phosphor *= vignette;

    highp float contentEdge = min(min(warped.x, 1.0 - warped.x), min(warped.y, 1.0 - warped.y));
    highp float contentWidth = max(fwidth(contentEdge), max(texel.x, texel.y)) * 1.5;
    highp float contentMask = smoothstep(-contentWidth, contentWidth, contentEdge);
    highp float mask = screenMask * contentMask;
    highp vec3 colour = mix(picture.rgb, phosphor, strength);

    o_Colour = vec4(colour * mask, source.a);
}
