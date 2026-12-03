using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Xunyi.Rendering;

namespace Xunyi.EditorTools
{
    /// <summary>
    /// 水墨后处理安装器：把 InkPaintingRendererFeature 以「可切换后处理层」接入 URP 的两套渲染器
    /// （Mobile_Renderer / PC_Renderer），并把 Hidden/Xunyi/InkPainting 加入 Always Included Shaders，
    /// 保证打包后着色器不被剔除。整个过程不修改任何现有材质。
    /// </summary>
    public static class InkPaintingInstaller
    {
        private static readonly string[] RendererPaths =
        {
            "Assets/Settings/Mobile_Renderer.asset",
            "Assets/Settings/PC_Renderer.asset",
        };

        [MenuItem("Tools/寻遗/安装水墨后处理层")]
        public static void Install()
        {
            EnsureShaderFile();
            int installed = 0;
            foreach (string path in RendererPaths)
            {
                ScriptableRendererData data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(path);
                if (data == null) continue;
                if (AddFeature(data)) installed++;
            }

            AddAlwaysIncludedShader(InkPaintingRendererFeature.ShaderName);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[InkPaintingInstaller] 水墨后处理层安装完成，新增渲染器：" + installed
                + "，着色器已加入 Always Included Shaders。按 F3 或 HUD「水墨」按钮可随时切换。");
        }

        private static void EnsureShaderFile()
        {
            string path = "Assets/Art/Shaders/InkPainting.shader";
            if (File.Exists(path)) return;
            Debug.LogError("[InkPaintingInstaller] 缺少着色器：" + path);
        }

        private static bool AddFeature(ScriptableRendererData data)
        {
            SerializedObject so = new SerializedObject(data);
            SerializedProperty list = so.FindProperty("m_RendererFeatures");
            SerializedProperty map = so.FindProperty("m_RendererFeatureMap");
            if (list == null || map == null) return false;

            for (int i = 0; i < list.arraySize; i++)
            {
                Object existing = list.GetArrayElementAtIndex(i).objectReferenceValue;
                if (existing is InkPaintingRendererFeature) return false;
            }

            InkPaintingRendererFeature feature = ScriptableObject.CreateInstance<InkPaintingRendererFeature>();
            feature.name = "Xunyi Ink Painting";
            AssetDatabase.AddObjectToAsset(feature, data);

            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId);

            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = feature;

            map.arraySize++;
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            return true;
        }

        private static void AddAlwaysIncludedShader(string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError("[InkPaintingInstaller] 找不到着色器：" + shaderName);
                return;
            }

            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (assets == null || assets.Length == 0) return;

            SerializedObject so = new SerializedObject(assets[0]);
            SerializedProperty arr = so.FindProperty("m_AlwaysIncludedShaders");
            if (arr == null) return;

            for (int i = 0; i < arr.arraySize; i++)
                if (arr.GetArrayElementAtIndex(i).objectReferenceValue == shader) return;

            arr.arraySize++;
            arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = shader;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>一键恢复：移除水墨后处理层（改回纯原渲染，逻辑零影响）。</summary>
        [MenuItem("Tools/寻遗/移除水墨后处理层")]
        public static void Remove()
        {
            foreach (string path in RendererPaths)
            {
                ScriptableRendererData data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(path);
                if (data == null) continue;

                SerializedObject so = new SerializedObject(data);
                SerializedProperty list = so.FindProperty("m_RendererFeatures");
                SerializedProperty map = so.FindProperty("m_RendererFeatureMap");
                if (list == null) continue;

                for (int i = list.arraySize - 1; i >= 0; i--)
                {
                    Object existing = list.GetArrayElementAtIndex(i).objectReferenceValue;
                    if (!(existing is InkPaintingRendererFeature)) continue;

                    ScriptableRendererFeature feature = (ScriptableRendererFeature)existing;
                    list.DeleteArrayElementAtIndex(i);
                    if (map != null && i < map.arraySize) map.DeleteArrayElementAtIndex(i);
                    Object.DestroyImmediate(feature, true);
                }

                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(data);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[InkPaintingInstaller] 已移除水墨后处理层，恢复原渲染。");
        }
    }
}
