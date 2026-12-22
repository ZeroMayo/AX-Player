// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Primitives;
using osu.Framework.Graphics.Rendering;
using osu.Framework.Graphics.Shaders;
using osu.Framework.Graphics.Shaders.Types;
using osu.Framework.Graphics.Sprites;
using osuTK;
using osuTK.Graphics;

namespace PrismPlayer.App.Graphics.UserInterface
{
    /// <summary>
    /// Draws its children but only shows them from <see cref="MaskStart"/> onwards, using a mask written in the
    /// <c>TrackMarkers</c> shader.
    /// </summary>
    /// <remarks>
    /// This is used to cut the SponsorBlock markers off at the playback position of the seek bar. Neither a clipped
    /// container nor drawing order alone is enough for that: the played half of the track is a translucent wave, so
    /// anything drawn underneath it shows through. The mask is drawn by the shader instead, with an anti-aliased edge.
    /// </remarks>
    public partial class TrackMarkerMask : Container, IBufferedDrawable
    {
        /// <summary>
        /// The position of the left edge of the mask, in pixels from the left of this drawable.
        /// </summary>
        public float MaskStart
        {
            get => maskStart;
            set
            {
                if (value.Equals(maskStart))
                    return;

                maskStart = value;
                Invalidate(Invalidation.DrawNode);
            }
        }

        private float maskStart;

        public IShader TextureShader { get; private set; } = null!;

        private IShader shader = null!;

        public Color4 BackgroundColour => Color4.Transparent;

        public Vector2 FrameBufferScale => Vector2.One;

        public DrawColourInfo? FrameBufferDrawColour => base.DrawColourInfo;

        protected BufferedDrawNodeSharedData SharedData { get; } = new(effectBufferCount: 1, textureFormat: TexturePixelFormat.R8G8B8A8Float, null, true, true);

        [BackgroundDependencyLoader]
        private void load(ShaderManager shaders)
        {
            TextureShader = shaders.Load(VertexShaderDescriptor.TEXTURE_2, FragmentShaderDescriptor.TEXTURE);
            shader = shaders.Load(VertexShaderDescriptor.TEXTURE_2, "TrackMarkers");
        }

        protected override DrawNode CreateDrawNode() => new TrackMarkerMaskDrawNode(this, SharedData);

        public override bool UpdateSubTreeMasking()
        {
            bool result = base.UpdateSubTreeMasking();
            Invalidate(Invalidation.DrawNode);
            return result;
        }

        protected override RectangleF ComputeChildMaskingBounds() => ScreenSpaceDrawQuad.AABBFloat;

        protected override void Update()
        {
            base.Update();

            // Only the position of the mask changes from frame to frame, so the draw node (which re-binds the uniforms
            // used to draw the frame buffer) is refreshed while the children are left alone.
            Invalidate(Invalidation.DrawNode);
        }

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);
            SharedData.Dispose();
        }

        // ICompositeDrawNode declares Children as nullable, which does not match how this node proxies the children of
        // its CompositeDrawableDrawNode. The repository's other buffered draw nodes do the same thing.
#nullable disable

        private class TrackMarkerMaskDrawNode : BufferedDrawNode, ICompositeDrawNode
        {
            protected new TrackMarkerMask Source => (TrackMarkerMask)base.Source;

            protected new CompositeDrawableDrawNode Child => (CompositeDrawableDrawNode)base.Child;

            public List<DrawNode> Children
            {
                get => Child.Children;
                set => Child.Children = value;
            }

            public bool AddChildDrawNodes => RequiresRedraw;

            private IShader shader = null!;
            private Vector2 maskEdge;

            public TrackMarkerMaskDrawNode(TrackMarkerMask source, BufferedDrawNodeSharedData sharedData)
                : base(source, new CompositeDrawableDrawNode(source), sharedData)
            {
            }

            private IUniformBuffer<TrackMarkerParameters> parametersBuffer;

            public override void ApplyState()
            {
                base.ApplyState();

                shader = Source.shader;

                // The shader only knows normalised texture coordinates, so the mask is described relative to the width
                // of the drawable: where it starts, and how wide one pixel is (for the anti-aliased edge).
                float width = Source.DrawWidth;

                maskEdge = width > 0
                    ? new Vector2(Math.Clamp(Source.maskStart / width, 0, 1), 1 / width)
                    : new Vector2(1, 1);
            }

            protected override void DrawContents(IRenderer renderer)
            {
                parametersBuffer ??= renderer.CreateUniformBuffer<TrackMarkerParameters>();

                parametersBuffer.Data = new TrackMarkerParameters
                {
                    MaskEdge = maskEdge,
                };

                shader.Bind();
                shader.BindUniformBlock("m_TrackMarkersParameters", parametersBuffer);

                base.DrawContents(renderer);

                shader.Unbind();
            }

            [StructLayout(LayoutKind.Sequential, Pack = 1)]
            private record struct TrackMarkerParameters
            {
                // std140 aligns the block to 16 bytes, so the vec2 has to be padded out to that.
                public UniformVector2 MaskEdge;
                private readonly UniformPadding8 pad;
            }

            protected override void Dispose(bool isDisposing)
            {
                base.Dispose(isDisposing);

                parametersBuffer?.Dispose();
            }
        }

#nullable restore
    }
}
