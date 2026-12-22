#ifndef TRACK_MARKERS_FS
#define TRACK_MARKERS_FS

// Cuts the SponsorBlock markers off at the playback position of the seek bar.
//
// The markers are drawn into their own layer, spanning the whole track. That layer is then drawn with this shader,
// which fades it out to the left of the playback position. Because the markers are never composited over the played
// half at all, they cannot bleed through the translucent wave that is drawn on top of it.
//
// This shader is self-contained: only v_TexCoord and the layer's own texture are used, so it does not depend on any of
// the framework's header files.

#undef HIGH_PRECISION_VERTEX
#define HIGH_PRECISION_VERTEX

layout(location = 2) in highp vec2 v_TexCoord;

layout(std140, set = 0, binding = 0) uniform m_TrackMarkersParameters
{
    // x: where the mask starts, as a fraction of the width of the drawable.
    // y: the width of the anti-aliased edge, as a fraction of the width of the drawable.
    highp vec2 g_MaskEdge;
};

// The layer that the markers were drawn into. The framework binds this when the frame buffer is drawn.
layout(set = 1, binding = 0) uniform texture2D m_Texture;
layout(set = 1, binding = 1) uniform sampler m_Sampler;

layout(location = 0) out vec4 o_Colour;

void main(void)
{
    // The edge is one pixel wide, so a zero width (an empty drawable) would divide by zero.
    highp float feather = max(g_MaskEdge.y, 0.000001);

    highp float mask = clamp((v_TexCoord.x - g_MaskEdge.x) / feather, 0.0, 1.0);

    // The framework blends premultiplied alpha, so scaling the whole colour by the mask fades the markers out instead
    // of replacing them with black.
    o_Colour = texture(sampler2D(m_Texture, m_Sampler), v_TexCoord) * mask;
}

#endif
