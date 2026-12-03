using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Xunyi.Level;

namespace Xunyi.Rendering
{
    /// <summary>
    /// 水墨国风后处理渲染特性（挂在 URP 的 UniversalRendererData → Renderer Features 中）。
    /// 以「可切换后处理层」接入，不替换任何现有材质；三层画面：
    ///   勾线（深度+法线 Sobel 边缘）+ 墨色浓淡（亮度分阶 + 焦墨/淡墨基调）+ 宣纸留白（程序化纸纹 + 墨晕）。
    /// 运行时由 InkPaintingToggle 统一驱动参数并可一键切回原渲染。
    /// </summary>
    public sealed class InkPaintingRendererFeature : ScriptableRendererFeature
    {
        public const string ShaderName = "Hidden/Xunyi/InkPainting";

        [System.Serializable]
        public sealed class InkSettings
        {
            [Tooltip("总强度：0 = 原画面，1 = 完全水墨")]
            [Range(0f, 1f)] public float strength = 0.8f;
            [Range(0f, 1f)] public float lineStrength = 0.85f;
            [Range(0.5f, 4f)] public float lineThickness = 1.4f;
            [Range(0f, 1f)] public float inkWash = 0.7f;
            [Range(0f, 1f)] public float paperTexture = 0.35f;
            [Range(2f, 6f)] public float washSteps = 4f;
            public Color inkColor = new Color(0.14f, 0.13f, 0.13f, 1f);
            public Color paperColor = new Color(0.96f, 0.94f, 0.89f, 1f);
        }

        public InkSettings settings = new InkSettings();

        private InkPaintingPass _pass;
        private Material _material;

        public override void Create()
        {
            EnsureMaterial();
            _pass = new InkPaintingPass(_material);
        }

        private static bool _warned;

        private void EnsureMaterial()
        {
            if (_material != null) return;
            Shader shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                if (!_warned) { Debug.LogWarning("[Ink] 找不到水墨 shader，已跳过水墨层（原画质渲染）。"); _warned = true; }
                return;
            }
            if (!shader.isSupported)
            {
                if (!_warned) { Debug.LogWarning("[Ink] 水墨 shader 在当前平台不受支持，已跳过水墨层。"); _warned = true; }
                return;
            }
            _material = CoreUtils.CreateEngineMaterial(shader);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            EnsureMaterial();
            if (_material == null) return;
            if (_material.shader == null || !_material.shader.isSupported) return;   // shader 坏了就整层跳过，绝不刷洋红
            if (_pass == null) _pass = new InkPaintingPass(_material);
            if (!InkPaintingToggle.IsActive) return;
            renderer.EnqueuePass(_pass);
        }

        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(_material);
            _material = null;
            _pass = null;
        }
    }
}
