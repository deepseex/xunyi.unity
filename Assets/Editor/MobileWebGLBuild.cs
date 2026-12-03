using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Xunyi.EditorTools
{
    /// <summary>
    /// 手机端一键出包：重建 1/2/4 关与主菜单（第三关场景刻意不动，保留手工修正），然后打 WebGL。
    /// 批处理调用：Unity.exe -batchmode -quit -projectPath ... -executeMethod Xunyi.EditorTools.MobileWebGLBuild.Run
    /// </summary>
    public static class MobileWebGLBuild
    {
        public static void Run()
        {
            Debug.Log("[MobileWebGLBuild] 开始：URP + 水墨层 + 1/2/4 关 + 主菜单 + WebGL");

            Setup2022.EnsureUrp();
            InkPaintingInstaller.Install();

            Level1Builder.BuildInternal(reopenMenu: false);
            Level2Builder.BuildInternal();
            Level3Builder.BuildInternal();   // 重建 L3：场景与构建器保持一致（崖壁已移至关卡后方）
            Level4Builder.BuildInternal();
            MainMenuBuilder.Build();

            LevelBuilderCommon.RegisterAllScenesInBuildSettings();
            FontPatcher.FixAll();

            WebGLBuilder.BuildWebGL();
            Debug.Log("[MobileWebGLBuild] 全部完成");
        }
    }
}
