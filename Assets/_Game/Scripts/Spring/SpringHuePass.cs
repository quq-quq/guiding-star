using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace TanShadow.Spring
{
    [Serializable]
    public sealed class SpringHuePass : CustomPass
    {
        [SerializeField] Shader hueShader;
        [SerializeField] SpringEnvironmentStyle style;
        [SerializeField] bool applyTonesToUnstyledMaterials;
        Material material;
        RTHandle source;

        public void Configure(SpringEnvironmentStyle controls, Shader shader)
        {
            style = controls;
            hueShader = shader;
        }

        protected override void Setup(ScriptableRenderContext context, CommandBuffer cmd)
        {
            if (!hueShader || !hueShader.isSupported || hueShader.passCount < 2) return;
            material = CoreUtils.CreateEngineMaterial(hueShader);
            // Без динамического масштаба: копия всегда покрывает весь буфер камеры. С DLSS буфер после
            // постобработки полноразмерный, а масштабируемая копия была бы меньше — кадр съезжал в угол.
            source = RTHandles.Alloc(Vector2.one, TextureXR.slices, dimension: TextureXR.dimension,
                colorFormat: GraphicsFormat.R16G16B16A16_SFloat, useDynamicScale: false, name: "Spring color before hue grading");
        }

        protected override void Execute(CustomPassContext ctx)
        {
            var camera = ctx.hdCamera.camera;
            if (!material || !style || !style.isActiveAndEnabled ||
                UnityEngine.SceneManagement.SceneManager.GetActiveScene() != style.gameObject.scene)
                return;
            if (camera.cameraType != CameraType.Game && camera.cameraType != CameraType.SceneView)
                return;
            ctx.propertyBlock.SetTexture("_SpringHueCopySource", ctx.cameraColorBuffer);
            HDUtils.DrawFullScreen(ctx.cmd, material, source, ctx.propertyBlock, 1);
            ctx.propertyBlock.SetTexture("_SpringHueSource", source);
            ctx.propertyBlock.SetFloat("_SpringApplySceneTones", applyTonesToUnstyledMaterials ? 1f : 0f);
            HDUtils.DrawFullScreen(ctx.cmd, material, ctx.cameraColorBuffer, ctx.propertyBlock, 0);
        }

        protected override void Cleanup()
        {
            source?.Release();
            CoreUtils.Destroy(material);
        }
    }
}
