using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Xunyi.EditorTools
{
    /// <summary>
    /// WebGL 构建入口。既可以在编辑器菜单里点，也可以命令行批处理：
    ///
    ///   "E:\UNITY\Editor\Unity.exe" -batchmode -quit ^
    ///     -projectPath "E:\UNITY\寻遗" ^
    ///     -executeMethod Xunyi.EditorTools.WebGLBuilder.BuildWebGL ^
    ///     -logFile "E:\UNITY\寻遗\Builds\webgl-build.log"
    ///
    /// 产物：E:\UNITY\寻遗\Builds\WebGL（index.html 在根，适合直接做 GitHub Pages 源）
    /// </summary>
    public static class WebGLBuilder
    {
        private const string OutputDir = "Builds/WebGL";

        [MenuItem("Tools/寻遗/构建 WebGL")]
        public static void BuildWebGL()
        {
            // Gzip + 解压回退：wasm 从 20MB+ 压到 ~7MB，才能放进 jsDelivr（单文件上限 20MB）
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;   // 比 gzip 再小约 20%
            PlayerSettings.WebGL.decompressionFallback = true;

            // 9:16 竖屏：使用工程内自定义模板（默认模板是 960x600 横屏）
            PlayerSettings.WebGL.template = "PROJECT:XunyiPortrait";

            // 代码裁剪：减小 wasm 体积（运行时不依赖反射，可安全开启）
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.WebGL, ManagedStrippingLevel.High);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetIl2CppCompilerConfiguration(BuildTargetGroup.WebGL, Il2CppCompilerConfiguration.Release);

            AssetDatabase.SaveAssets();

            // 2) 切平台
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(
                    BuildTargetGroup.WebGL, BuildTarget.WebGL);
                if (!switched)
                {
                    Fail("切换到 WebGL 平台失败（可能未安装 WebGL Build Support 模块）。");
                    return;
                }
            }

            // 3) 收集 Build Settings 里的启用场景
            string[] scenes = Array.ConvertAll(
                Array.FindAll(EditorBuildSettings.scenes, s => s.enabled),
                s => s.path);

            if (scenes.Length == 0)
            {
                Fail("Build Settings 里没有启用任何场景。");
                return;
            }

            string fullOut = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), OutputDir));
            Directory.CreateDirectory(fullOut);

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = fullOut,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None,
            };

            Debug.Log("[WebGLBuilder] 开始构建 → " + fullOut + "，场景：" + string.Join(", ", scenes));

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                PatchIndexHtml(fullOut);
                Debug.Log("[WebGLBuilder] 构建成功："
                    + (summary.totalSize / 1024f / 1024f).ToString("F1") + " MB，"
                    + summary.totalTime.TotalSeconds.ToString("F0") + " 秒");
                EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError("[WebGLBuilder] 构建失败：" + summary.result
                    + "，错误数 " + summary.totalErrors);
                EditorApplication.Exit(1);
            }
        }

        // 构建产物里的 index.html 仍是模板占位符，这里写入 CDN 基地址
        private const string CdnBase = "https://gcore.jsdelivr.net/gh/deepseex/xunyi.unity@70ce3df64694dee9a0e2284bdde8d68bb836e4c2/Builds/WebGL";

        private static void PatchIndexHtml(string outDir)
        {
            string index = Path.Combine(outDir, "index.html");
            if (!File.Exists(index)) { Debug.LogWarning("[WebGLBuilder] 未找到 index.html，跳过基地址替换"); return; }
            string html = File.ReadAllText(index);
            if (!html.Contains("__BUILD_BASE__")) { Debug.Log("[WebGLBuilder] 占位符已被替换，跳过"); return; }
            File.WriteAllText(index, html.Replace("__BUILD_BASE__", CdnBase));
            Debug.Log("[WebGLBuilder] 已写入资源基地址：" + CdnBase);
        }

        private static void Fail(string message)
        {
            Debug.LogError("[WebGLBuilder] " + message);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            else EditorUtility.DisplayDialog("WebGL 构建", message, "好");
        }
    }
}
