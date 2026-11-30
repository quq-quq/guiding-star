using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace TanShadow.GuidingStar
{
    // Custom Pass «после постобработки» (AfterPostProcess): кадр уже в итоговом разрешении (в том числе после DLSS),
    // поэтому тонкая линия резкая, а затемнение не трогает звезду. Ставит GuidingStarSetup.
    [Serializable]
    public sealed class GuidingStarPass : CustomPass
    {
        RTHandle copy;
        GuidingStarRenderer renderer;
        Shader rendererShader;

        protected override void Setup(ScriptableRenderContext context, CommandBuffer cmd)
        {
            // Без динамического масштаба: копия покрывает буфер камеры при любом масштабе рендера.
            copy = RTHandles.Alloc(Vector2.one, TextureXR.slices, dimension: TextureXR.dimension,
                colorFormat: GraphicsFormat.R16G16B16A16_SFloat, useDynamicScale: false, name: "Guiding star frame copy");
        }

        protected override void Execute(CustomPassContext ctx)
        {
            var guide = GuidingStar.Active;
            if (guide == null || !guide.Visible) return;
            var camera = ctx.hdCamera.camera;
            if (camera.cameraType != CameraType.Game || camera != guide.ViewCamera) return;
            if (renderer == null || rendererShader != guide.Config.shader)
            {
                renderer?.Dispose();
                rendererShader = guide.Config.shader;
                renderer = new GuidingStarRenderer(rendererShader);
            }
            renderer.Render(ctx, copy, guide);
        }

        protected override void Cleanup()
        {
            renderer?.Dispose();
            renderer = null;
            copy?.Release();
        }
    }
}
