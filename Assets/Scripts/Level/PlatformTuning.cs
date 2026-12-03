using UnityEngine;

namespace Xunyi.Level
{
    /// <summary>
    /// 平台自适应：WebGL/手机端降低渲染开销，消除角色移动卡顿。
    /// 用 RuntimeInitializeOnLoadMethod，不需要在任何场景里挂载。
    /// </summary>
    public static class PlatformTuning
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Apply()
        {
            bool webgl = Application.platform == RuntimePlatform.WebGLPlayer;
            bool mobile = Application.isMobilePlatform;
            if (!webgl && !mobile) return;

            // 关掉垂直同步并锁定 60：避免浏览器 vsync 抖动放大掉帧
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;

            // 移动端 GPU 上 4x MSAA 代价极高（尤其配合全屏后处理），直接关掉
            Camera[] cams = Object.FindObjectsOfType<Camera>(true);
            for (int i = 0; i < cams.Length; i++)
            {
                if (cams[i] == null) continue;
                cams[i].allowMSAA = false;
            }

            // 后处理 Bloom 在移动端降一档（通过关闭 HDR 降低带宽）
            if (webgl)
            {
                for (int i = 0; i < cams.Length; i++)
                    if (cams[i] != null) cams[i].allowHDR = false;
            }
        }
    }
}
