using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Xunyi.Rendering
{
    /// <summary>全屏水墨后处理 Pass：采样相机颜色/深度/法线做边缘检测与墨色映射后合成回相机颜色。</summary>
    public sealed class InkPaintingPass : ScriptableRenderPass
    {
        private const string TempName = "_InkPaintingTemp";

        private readonly Material _material;
        private readonly int _tempId = Shader.PropertyToID(TempName);

        public InkPaintingPass(Material material)
        {
            _material = material;
            renderPassEvent = RenderPassEvent.AfterRenderingTransparents;
            ConfigureInput(ScriptableRenderPassInput.Color | ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal);
        }

        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            if (_material == null) return;

            CommandBuffer cmd = CommandBufferPool.Get("Xunyi Ink Painting");
            RenderTextureDescriptor desc = renderingData.cameraData.cameraTargetDescriptor;
            desc.depthBufferBits = 0;

            RenderTargetIdentifier source = renderingData.cameraData.renderer.cameraColorTargetHandle;

            cmd.GetTemporaryRT(_tempId, desc);
            cmd.Blit(source, _tempId, _material, 0);
            cmd.Blit(_tempId, source);
            // FXAA 收尾：压掉勾线/远山的锯齿
            cmd.Blit(source, _tempId, _material, 1);
            cmd.Blit(_tempId, source);
            cmd.ReleaseTemporaryRT(_tempId);

            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }
    }
}
