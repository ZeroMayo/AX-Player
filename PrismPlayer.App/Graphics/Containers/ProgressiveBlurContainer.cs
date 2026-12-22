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
using osuTK;
using osuTK.Graphics;

namespace PrismPlayer.App.Graphics.Containers
{
    /// <summary>
    /// Blurs a drawable progressively at its top and bottom edges.
    /// </summary>
    public partial class ProgressiveBlurContainer : Container, IBufferedDrawable
    {
        private const float blurSigma = 10;
        private const int blurRadius = 30;

        private readonly BufferedDrawNodeSharedData sharedData = new(effectBufferCount: 2, textureFormat: TexturePixelFormat.R8G8B8A8Float, null, false, true);
        private IShader edgeBlurShader = null!;

        private float topBlurHeight = 76;
        private float bottomBlurHeight = 76;
        private float blurOpacity = 1;

        public float TopBlurHeight
        {
            get => topBlurHeight;
            set
            {
                value = Math.Max(0, value);
                if (topBlurHeight == value)
                    return;

                topBlurHeight = value;
                Invalidate(Invalidation.DrawNode);
            }
        }

        public float BottomBlurHeight
        {
            get => bottomBlurHeight;
            set
            {
                value = Math.Max(0, value);
                if (bottomBlurHeight == value)
                    return;

                bottomBlurHeight = value;
                Invalidate(Invalidation.DrawNode);
            }
        }

        /// <summary>
        /// The opacity of the progressive blur effect, from 0 (original image) to 1 (full blur).
        /// </summary>
        public float BlurOpacity
        {
            get => blurOpacity;
            set
            {
                value = Math.Clamp(value, 0, 1);
                if (blurOpacity == value)
                    return;

                blurOpacity = value;
                Invalidate(Invalidation.DrawNode);
            }
        }

        public IShader TextureShader { get; private set; } = null!;
        public Color4 BackgroundColour => new(0, 0, 0, 0);
        public DrawColourInfo? FrameBufferDrawColour => base.DrawColourInfo;
        public Vector2 FrameBufferScale => Vector2.One;

        [BackgroundDependencyLoader]
        private void load(ShaderManager shaders)
        {
            TextureShader = shaders.Load(VertexShaderDescriptor.TEXTURE_2, FragmentShaderDescriptor.TEXTURE);
            edgeBlurShader = shaders.Load(VertexShaderDescriptor.TEXTURE_2, "ScrollEdgeBlur");
        }

        protected override DrawNode CreateDrawNode() => new ProgressiveBlurDrawNode(this, sharedData);

        protected override void Update()
        {
            base.Update();
            Invalidate(Invalidation.DrawNode);
        }

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);
            sharedData.Dispose();
        }

        private class ProgressiveBlurDrawNode : BufferedDrawNode, ICompositeDrawNode
        {
            private readonly ProgressiveBlurContainer source;
            private readonly BufferedDrawNodeSharedData sharedData;
            private IUniformBuffer<BlurParameters>? parametersBuffer;
            private IShader shader = null!;
            private CompositeDrawableDrawNode child => (CompositeDrawableDrawNode)base.Child;

            public List<DrawNode>? Children
            {
                get => child.Children;
                set => child.Children = value;
            }

            public bool AddChildDrawNodes => RequiresRedraw;

            private float topBlurHeight;
            private float bottomBlurHeight;
            private float blurOpacity;

            public ProgressiveBlurDrawNode(ProgressiveBlurContainer source, BufferedDrawNodeSharedData sharedData)
                : base(source, new CompositeDrawableDrawNode(source), sharedData)
            {
                this.source = source;
                this.sharedData = sharedData;
            }

            public override void ApplyState()
            {
                base.ApplyState();
                shader = source.edgeBlurShader;
                topBlurHeight = source.TopBlurHeight;
                bottomBlurHeight = source.BottomBlurHeight;
                blurOpacity = source.BlurOpacity;
            }

            protected override void PopulateContents(IRenderer renderer)
            {
                base.PopulateContents(renderer);
                drawFrameBuffer(renderer, new Vector2(1, 0));
                drawFrameBuffer(renderer, new Vector2(0, 1));
            }

            private void drawFrameBuffer(IRenderer renderer, Vector2 blurDirection)
            {
                IFrameBuffer current = sharedData.CurrentEffectBuffer;
                IFrameBuffer target = sharedData.GetNextEffectBuffer();
                parametersBuffer ??= renderer.CreateUniformBuffer<BlurParameters>();
                parametersBuffer.Data = parametersBuffer.Data with
                {
                    TexSize = current.Size,
                    Radius = blurRadius,
                    Sigma = blurSigma,
                    BlurDirection = blurDirection,
                    StartEdgeSize = topBlurHeight,
                    EndEdgeSize = bottomBlurHeight,
                    Opacity = blurOpacity,
                    EdgeAxis = 1,
                };

                renderer.SetBlend(BlendingParameters.None);
                using (BindFrameBuffer(target))
                {
                    shader.BindUniformBlock("m_ScrollEdgeBlurParameters", parametersBuffer);
                    shader.Bind();
                    renderer.DrawFrameBuffer(current, new RectangleF(0, 0, current.Texture.Width, current.Texture.Height), ColourInfo.SingleColour(Color4.White));
                    shader.Unbind();
                }
            }

            protected override void DrawContents(IRenderer renderer)
                => renderer.DrawFrameBuffer(sharedData.CurrentEffectBuffer, DrawRectangle, DrawColourInfo.Colour);

            protected override void Dispose(bool isDisposing)
            {
                base.Dispose(isDisposing);
                parametersBuffer?.Dispose();
            }

            [StructLayout(LayoutKind.Sequential, Pack = 1)]
            private record struct BlurParameters
            {
                public UniformVector2 TexSize;
                public UniformInt Radius;
                public UniformFloat Sigma;
                public UniformVector2 BlurDirection;
                public UniformFloat StartEdgeSize;
                public UniformFloat EndEdgeSize;
                public UniformFloat Opacity;
                public UniformInt EdgeAxis;
                private readonly UniformPadding12 padding;
                private readonly UniformPadding12 padding2;
            }
        }
    }
}
