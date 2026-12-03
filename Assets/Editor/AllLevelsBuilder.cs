using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Xunyi.EditorTools
{
    /// <summary>
    /// 一键构建《寻遗》完整四关与主菜单：
    /// URP 配置 → 水墨后处理层安装 → 第一~四关 → 主菜单 → Build Settings → 统一中文字体 → 打开第一关。
    /// </summary>
    public static class AllLevelsBuilder
    {
        [MenuItem("Tools/寻遗/一键构建全部关卡（1-4关+主菜单）", false, 0)]
        public static void BuildAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[AllLevelsBuilder] 正在 Play 模式（或切换中），请先停止运行再构建。");
                return;
            }

            Setup2022.EnsureUrp();
            InkPaintingInstaller.Install();

            Level1Builder.BuildInternal(reopenMenu: false);
            Level2Builder.BuildInternal();
            Level3Builder.BuildInternal();
            Level4Builder.BuildInternal();
            MainMenuBuilder.Build();

            LevelBuilderCommon.RegisterAllScenesInBuildSettings();
            FontPatcher.FixAll();

            if (File.Exists(LevelBuilderCommon.Level1ScenePath))
                EditorSceneManager.OpenScene(LevelBuilderCommon.Level1ScenePath, OpenSceneMode.Single);

            Debug.Log("[AllLevelsBuilder] 全部完成：主菜单 + 第一关（西安大雁塔·零穿模重构）+ 第二关（苏州沧浪亭·折纸桥）"
                + " + 第三关（敦煌莫高窟·流沙升降+折纸栈道）+ 第四关（紫禁太和殿·摆渡NPC+借景门），水墨后处理已接入。");
        }
    }
}
