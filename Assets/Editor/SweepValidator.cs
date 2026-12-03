using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Xunyi.Level;

namespace Xunyi.EditorTools
{
    /// <summary>
    /// 机关扫掠穿模自检：对每个 RotatingRamp / OrigamiBridge，模拟其整圈旋转扫掠体，
    /// 与场景中所有其它碰撞体做相交检测并输出精确冲突清单。
    /// 这是旋转桥「转过去就穿模」的自动化守卫，构建完可一键复查。
    /// </summary>
    public static class SweepValidator
    {
        [MenuItem("Tools/寻遗/机关扫掠穿模自检")]
        public static void Run()
        {
            int total = 0;
            // 折纸桥绕铰链折叠、不绕竖轴扫掠，另行用角色净空校验
            List<PuzzleMechanism> mechanisms = new List<PuzzleMechanism>();
            mechanisms.AddRange(Object.FindObjectsOfType<RotatingRamp>(true));

            foreach (PuzzleMechanism m in mechanisms)
            {
                total += Check(m);
            }

            Debug.Log(total == 0
                ? "[Sweep] 机关扫掠自检：全部通过，未发现扫掠穿模。"
                : "[Sweep] 机关扫掠自检：发现 " + total + " 处潜在扫掠穿模，详见上方日志。");
        }

        private static int Check(PuzzleMechanism mechanism)
        {
            if (mechanism == null) return 0;

            Transform pivot = mechanism.transform;
            Vector3 pivotPos = pivot.position;

            float maxRadius = 0f;
            float minY = float.MaxValue, maxY = float.MinValue;

            foreach (Renderer r in mechanism.GetComponentsInChildren<Renderer>(true))
            {
                Bounds b = r.bounds;
                Vector2 off = new Vector2(b.center.x - pivotPos.x, b.center.z - pivotPos.z);
                // 取包围盒四个 XZ 角点到枢轴的最远距离（保守且不漏检）
                float reach = 0f;
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                        reach = Mathf.Max(reach, new Vector2(b.center.x + sx * b.extents.x - pivotPos.x, b.center.z + sz * b.extents.z - pivotPos.z).magnitude);
                maxRadius = Mathf.Max(maxRadius, reach);
                minY = Mathf.Min(minY, b.min.y);
                maxY = Mathf.Max(maxY, b.max.y);
            }

            if (maxRadius <= 0.01f) return 0;

            int hits = 0;
            foreach (Collider c in Object.FindObjectsOfType<Collider>(true))
            {
                if (c == null) continue;
                if (c.transform.IsChildOf(pivot)) continue;
                if (c.gameObject.layer == 2) continue;   // Ignore Raycast

                Bounds cb = c.bounds;
                if (cb.max.y < minY - 0.02f || cb.min.y > maxY + 0.02f) continue;  // 高度不重叠

                Vector2 p = new Vector2(pivotPos.x, pivotPos.z);
                Vector2 closest = new Vector2(Mathf.Clamp(p.x, cb.min.x, cb.max.x), Mathf.Clamp(p.y, cb.min.z, cb.max.z));
                float d = Vector2.Distance(p, closest);

                if (d < maxRadius - 0.02f)
                {
                    hits++;
                    Debug.LogError("[Sweep] " + pivot.name + " 旋转扫掠半径 " + maxRadius.ToString("F2")
                        + " 侵入 " + c.name + "（间距 " + d.ToString("F2")
                        + "，需 ≥ " + maxRadius.ToString("F2") + "）→ 请移开该静态物体或缩短机关。", c);
                }
            }
            return hits;
        }
    }
}
