using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Xunyi.Audio;
using Xunyi.Level;
using Xunyi.UI;

namespace Xunyi.EditorTools
{
    /// <summary>
    /// 关卡编辑器共享工具库：URP 材质、用户小人模型、莲花路标、祥云、渐变天幕、
    /// 国风 HUD/开场/通关卷轴、水墨开关、折纸桥、摆渡 NPC、升降平面、借景门、石阶与构建期物理校验。
    /// </summary>
    public static class LevelBuilderCommon
    {
        public const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
        public const string Level1ScenePath = "Assets/Scenes/Level1.unity";
        public const string Level2ScenePath = "Assets/Scenes/Level2.unity";
        public const string Level3ScenePath = "Assets/Scenes/Level3.unity";
        public const string Level4ScenePath = "Assets/Scenes/Level4.unity";

        public const string ArtFolder = "Assets/Art/UI";
        public const string AudioFolder = "Assets/Audio";
        public const string MeshFolder = "Assets/Meshes";
        public const string FontPath = "Assets/Fonts/XunyiXing.otf";   // 华文行楷子集
        private const string BgmPath = AudioFolder + "/背景音乐.mp3";
        private const string BgmSource = @"E:\UNITY\寻遗\音乐\背景音乐.mp3";
        private const string CustomDollFbxPath = "Assets/Art/Character/低多边形娃娃3d模型.fbx";
        private const string CustomDollTexPath = "Assets/Art/Character/低多边形娃娃3d模型.fbm/低多边形娃娃3d模型_basecolor.jpg";
        private const string CustomDollMatPath = "Assets/Materials/CharacterDoll_URP.mat";

        /// <summary>每关独立可调的水墨视觉参数。</summary>
        public struct InkStyle
        {
            public float strength, lineStrength, lineThickness, wash, paper, contrast, whiteSpace, vignette, steps;
            public Color ink, paperColor;

            // 焦墨：重勾线、低覆膜，墨当骨架不蒙画面
            public static InkStyle JiaoMo() => new InkStyle
            {
                strength = 0.62f, lineStrength = 1.0f, lineThickness = 1.6f, wash = 0.42f, paper = 0.22f,
                contrast = 1.34f, whiteSpace = 0.62f, vignette = 0.55f, steps = 5f,
                ink = new Color(0.06f, 0.055f, 0.05f), paperColor = new Color(0.985f, 0.965f, 0.90f)
            };

            // 淡墨：清淡透亮，留白最多
            public static InkStyle DanMo() => new InkStyle
            {
                strength = 0.50f, lineStrength = 0.72f, lineThickness = 1.2f, wash = 0.30f, paper = 0.34f,
                contrast = 1.28f, whiteSpace = 0.70f, vignette = 0.45f, steps = 6f,
                ink = new Color(0.11f, 0.13f, 0.14f), paperColor = new Color(0.96f, 0.98f, 0.94f)
            };

            // 赭墨：暖调沙金
            public static InkStyle ZheMo() => new InkStyle
            {
                strength = 0.56f, lineStrength = 0.88f, lineThickness = 1.4f, wash = 0.36f, paper = 0.28f,
                contrast = 1.32f, whiteSpace = 0.66f, vignette = 0.52f, steps = 5f,
                ink = new Color(0.17f, 0.09f, 0.06f), paperColor = new Color(0.99f, 0.93f, 0.80f)
            };

            // 金墨：宫墙朱砂配重墨
            public static InkStyle JinMo() => new InkStyle
            {
                strength = 0.64f, lineStrength = 1.0f, lineThickness = 1.7f, wash = 0.40f, paper = 0.20f,
                contrast = 1.38f, whiteSpace = 0.58f, vignette = 0.60f, steps = 5f,
                ink = new Color(0.10f, 0.05f, 0.045f), paperColor = new Color(0.98f, 0.93f, 0.80f)
            };
        }

        public static void EnsureBaseFolders(string matSubFolder)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
            if (!AssetDatabase.IsValidFolder(ArtFolder)) AssetDatabase.CreateFolder("Assets/Art", "UI");
            if (!AssetDatabase.IsValidFolder("Assets/Art/Shaders")) AssetDatabase.CreateFolder("Assets/Art", "Shaders");
            if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
            if (!string.IsNullOrEmpty(matSubFolder) && !AssetDatabase.IsValidFolder("Assets/Materials/" + matSubFolder))
                AssetDatabase.CreateFolder("Assets/Materials", matSubFolder);
            if (!AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.CreateFolder("Assets", "Meshes");
            if (!AssetDatabase.IsValidFolder(AudioFolder)) AssetDatabase.CreateFolder("Assets", "Audio");
            if (!AssetDatabase.IsValidFolder("Assets/Scripts/Rendering")) AssetDatabase.CreateFolder("Assets/Scripts", "Rendering");
        }

        public static Material GetMaterial(string subFolder, string name, string hex, float smoothness = 0.12f)
        {
            string folder = string.IsNullOrEmpty(subFolder) ? "Assets/Materials" : "Assets/Materials/" + subFolder;
            string path = folder + "/" + name + ".mat";

            Color color;
            ColorUtility.TryParseHtmlString(hex, out color);

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------------------------------------------------------------- 基础几何

        public static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, bool local = false)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            if (local) go.transform.localPosition = pos;
            else go.transform.position = pos;
            go.transform.localScale = size;

            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);

            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        public static GameObject Cylinder(Transform parent, string name, Vector3 pos, float diameter, float height, Material mat, bool local = false)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            if (local) go.transform.localPosition = pos;
            else go.transform.position = pos;
            go.transform.localScale = new Vector3(diameter, height * 0.5f, diameter);

            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);

            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        public static GameObject Sphere(Transform parent, string name, Vector3 pos, float diameter, Material mat, bool local = false)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            if (local) go.transform.localPosition = pos;
            else go.transform.position = pos;
            go.transform.localScale = Vector3.one * diameter;

            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);

            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        public static Transform MakeNode(Transform parent, string name, Vector3 pos, bool local = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            if (local) go.transform.localPosition = pos;
            else go.transform.position = pos;
            return go.transform;
        }

        // ---------------------------------------------------------------- 角色

        /// <summary>使用用户专门制作的小人 FBX：按包围盒等比缩放、脚底贴地、URP 材质防粉，并配置碰撞体积。</summary>
        public static GameObject BuildTraveler(Transform parent, Vector3 worldPos, float targetHeight,
            Material fallbackWhite, Material fallbackAccent, Material fallbackHat,
            out float bodyRadius, out float bodyHeight)
        {
            GameObject player = new GameObject("Player");
            player.transform.SetParent(parent, false);
            player.transform.position = worldPos;

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(player.transform, false);
            // 娃娃 FBX 原生朝向与行进方向相差 90°，在 Visual 上统一校正（行走摇摆会以此为基准叠加）
            visual.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            bodyRadius = targetHeight * 0.23f;
            bodyHeight = targetHeight;

            GameObject fbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CustomDollFbxPath);
            if (fbxPrefab != null)
            {
                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbxPrefab);
                model.name = "CharacterDoll";
                model.transform.SetParent(visual.transform, false);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = Vector3.one;

                foreach (Collider c in model.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);

                Material dollMat = GetCustomDollMaterial();
                Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
                if (dollMat != null)
                    foreach (Renderer r in renderers) r.sharedMaterial = dollMat;

                if (renderers.Length > 0)
                {
                    Bounds b = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);

                    float rawHeight = Mathf.Max(0.001f, b.size.y);
                    float scale = targetHeight / rawHeight;
                    model.transform.localScale = Vector3.one * scale;

                    Vector3 offset = new Vector3(worldPos.x - b.center.x, worldPos.y - b.min.y, worldPos.z - b.center.z) * scale;
                    model.transform.localPosition = offset;

                    // FBX 实测宽 40% / 深 49%，取包络半径作为碰撞半径
                    bodyRadius = Mathf.Max(b.size.x, b.size.z) * 0.5f * scale;
                }
                return player;
            }

            float s = targetHeight / 1.32f;
            visual.transform.localScale = Vector3.one * s;
            Sphere(visual.transform, "Head", new Vector3(0f, 1.11f, 0f), 0.42f, fallbackWhite, local: true);
            Mesh coneMesh = GetConeMesh("PlayerCone", 0.16f, 0.92f, 24);
            GameObject body = new GameObject("Body");
            body.transform.SetParent(visual.transform, false);
            body.AddComponent<MeshFilter>().sharedMesh = coneMesh;
            body.AddComponent<MeshRenderer>().sharedMaterial = fallbackWhite;
            return player;
        }

        private static Material GetCustomDollMaterial()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(CustomDollMatPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, CustomDollMatPath);
            }
            else
            {
                mat.shader = shader;
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(CustomDollTexPath);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.16f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static Mesh GetConeMesh(string meshName, float radius, float height, int segments)
        {
            string path = MeshFolder + "/" + meshName + ".asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;

            List<Vector3> vertices = new List<Vector3>();
            List<int> triangles = new List<int>();
            vertices.Add(new Vector3(0f, height, 0f));
            vertices.Add(Vector3.zero);

            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.PI * 2f * i / segments;
                vertices.Add(new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }

            const int ringStart = 2;
            for (int i = 0; i < segments; i++)
            {
                int a = ringStart + i;
                int b = ringStart + i + 1;
                triangles.Add(0); triangles.Add(b); triangles.Add(a);
                triangles.Add(1); triangles.Add(a); triangles.Add(b);
            }

            Mesh mesh = new Mesh { name = meshName };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        // ---------------------------------------------------------------- 装饰

        public static PathLinkIndicator BuildLotusIndicator(Transform parent, string name, Vector3 worldPos,
            float scale, Material baseMat, Material glowMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            Cylinder(root.transform, "Pedestal", new Vector3(0f, 0.22f * scale, 0f), 0.78f * scale, 0.44f * scale, baseMat, local: true);

            GameObject orbRoot = new GameObject("OrbVisual");
            orbRoot.transform.SetParent(root.transform, false);
            orbRoot.transform.localPosition = new Vector3(0f, 0.98f * scale, 0f);

            GameObject crystal = Box(orbRoot.transform, "Crystal", Vector3.zero, Vector3.one * (0.52f * scale), glowMat, local: true);
            crystal.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);

            GameObject ring = Cylinder(orbRoot.transform, "Halo", Vector3.zero, 0.94f * scale, 0.09f * scale, glowMat, local: true);

            PathLinkIndicator indicator = root.AddComponent<PathLinkIndicator>();
            SetRefArray(indicator, "_targets", new Object[] { crystal.GetComponent<Renderer>(), ring.GetComponent<Renderer>() });
            SetRef(indicator, "_floatVisual", orbRoot.transform);
            return indicator;
        }

        public static void BuildCloudCluster(Transform parent, string name, Vector3 pos, float scale, Material cloudMat, float phase)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            Box(go.transform, "C1", Vector3.zero, new Vector3(7.4f, 1.15f, 2.5f) * scale, cloudMat, local: true);
            Box(go.transform, "C2", new Vector3(-2.6f, 0.58f, 0.3f) * scale, new Vector3(3.9f, 0.92f, 2.1f) * scale, cloudMat, local: true);
            Box(go.transform, "C3", new Vector3(2.3f, 0.48f, -0.25f) * scale, new Vector3(4.1f, 0.88f, 2.0f) * scale, cloudMat, local: true);

            AmbientFloat af = go.AddComponent<AmbientFloat>();
            af.Configure(new Vector3(0.6f * scale, 0.4f * scale, 0f), 0.52f, Vector3.zero, phase);
        }

        public static void BuildGoalShrine(Transform parent, Vector3 worldPos, float scale, Material goldMat, Material accentMat)
        {
            GameObject go = new GameObject("Goal_Shrine");
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;

            Cylinder(go.transform, "LotusBase", new Vector3(0f, 0.14f * scale, 0f), 2.8f * scale, 0.28f * scale, goldMat, local: true);
            Cylinder(go.transform, "LotusInner", new Vector3(0f, 0.30f * scale, 0f), 1.9f * scale, 0.18f * scale, accentMat, local: true);

            GameObject floatingSeal = new GameObject("GoalSeal");
            floatingSeal.transform.SetParent(go.transform, false);
            floatingSeal.transform.localPosition = new Vector3(0f, 3.4f * scale, 0f);

            GameObject gem = Box(floatingSeal.transform, "JadeSeal", Vector3.zero, Vector3.one * (1.05f * scale), goldMat, local: true);
            gem.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            AmbientFloat af = floatingSeal.AddComponent<AmbientFloat>();
            af.Configure(new Vector3(0f, 0.36f * scale, 0f), 1.6f, new Vector3(0f, 36f, 0f), 0f);
        }

        // ---------------------------------------------------------------- 新机制

        /// <summary>折纸式三维展开桥：合拢时手风琴式来回折叠，轻点逐段展开成直桥。</summary>
        public static OrigamiBridge BuildOrigamiBridge(Transform parent, string name, Vector3 rootPos, float yawDeg,
            int segmentCount, float segmentLength, float width, Material deckMat, Material hingeMat, Material goldMat,
            out Transform[] pathNodes, bool startUnfolded = false)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = rootPos;
            root.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            Transform[] segments = new Transform[segmentCount];
            pathNodes = new Transform[segmentCount];
            Transform attach = root.transform;

            for (int i = 0; i < segmentCount; i++)
            {
                GameObject seg = new GameObject("Fold_" + i);
                seg.transform.SetParent(attach, false);
                seg.transform.localPosition = (i == 0) ? Vector3.zero : new Vector3(segmentLength, 0f, 0f);
                segments[i] = seg.transform;

                Box(seg.transform, "Deck", new Vector3(segmentLength * 0.5f, 0f, 0f),
                    new Vector3(segmentLength * 0.97f, 0.20f, width), deckMat, local: true);
                Box(seg.transform, "SideL", new Vector3(segmentLength * 0.5f, 0.16f, -width * 0.5f + 0.09f),
                    new Vector3(segmentLength * 0.94f, 0.16f, 0.16f), hingeMat, local: true);
                Box(seg.transform, "SideR", new Vector3(segmentLength * 0.5f, 0.16f, width * 0.5f - 0.09f),
                    new Vector3(segmentLength * 0.94f, 0.16f, 0.16f), hingeMat, local: true);

                Cylinder(seg.transform, "Hinge", Vector3.zero, 0.30f, width * 0.96f, goldMat, local: true)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

                pathNodes[i] = MakeNode(seg.transform, "P_" + i, new Vector3(segmentLength, 0.16f, 0f), local: true);
                attach = seg.transform;
            }

            // 鎏金桥钮：任何折叠状态都高出桥面，保证轻松点选
            Cylinder(root.transform, "Knob", new Vector3(0f, 1.0f, 0f), 1.0f, 0.6f, goldMat, local: true).AddComponent<BoxCollider>();

            AddBoxCollidersToChildren(root.transform, new[] { "Deck" });

            OrigamiBridge bridge = root.AddComponent<OrigamiBridge>();
            bridge.Configure(segments, startUnfolded);
            return bridge;
        }

        /// <summary>协同解谜 NPC：蓑笠翁摆渡船（往返两岸，需要行者配合呼船与登船时机）。</summary>
        public static ShuttleNpc BuildShuttleRaft(Transform parent, string name, Vector3 nearPos, Vector3 farPos,
            Material deckMat, Material accentMat, Material goldMat, out Transform boardNode, int[] callIndices)
        {
            GameObject raftGo = new GameObject(name);
            raftGo.transform.SetParent(parent, false);
            raftGo.transform.position = farPos;

            Box(raftGo.transform, "RaftDeck", Vector3.zero, new Vector3(7.2f, 0.34f, 4.2f), deckMat, local: true);
            for (int i = -2; i <= 2; i++)
                Box(raftGo.transform, "Plank_" + (i + 2), new Vector3(i * 1.4f, 0.20f, 0f), new Vector3(1.2f, 0.14f, 4.1f), accentMat, local: true);
            Box(raftGo.transform, "Bow", new Vector3(3.9f, 0.16f, 0f), new Vector3(1.1f, 0.22f, 3.4f), goldMat, local: true);

            // 蓑笠翁：斗笠 + 长袍 + 竹篙
            GameObject boatman = new GameObject("Boatman");
            boatman.transform.SetParent(raftGo.transform, false);
            boatman.transform.localPosition = new Vector3(-2.2f, 0.17f, 0f);
            Sphere(boatman.transform, "Head", new Vector3(0f, 1.30f, 0f), 0.46f, accentMat, local: true);
            Mesh cone = GetConeMesh("BoatmanRobe", 0.40f, 1.15f, 16);
            GameObject robe = new GameObject("Robe");
            robe.transform.SetParent(boatman.transform, false);
            robe.AddComponent<MeshFilter>().sharedMesh = cone;
            robe.AddComponent<MeshRenderer>().sharedMaterial = accentMat;
            Cylinder(boatman.transform, "Pole", new Vector3(0.75f, 1.0f, 0.2f), 0.10f, 3.4f, goldMat, local: true)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 16f);

            // 船面落脚点（行者登船后随船移动）
            boardNode = MakeNode(raftGo.transform, "RaftBoardNode", new Vector3(0f, 0.22f, 0f), local: true);

            Transform nearGo = MakeNode(parent, name + "_NearPoint", nearPos);
            Transform farGo = MakeNode(parent, name + "_FarPoint", farPos);

            AddBoxCollidersToChildren(raftGo.transform, new[] { "RaftDeck" });

            ShuttleNpc shuttle = raftGo.AddComponent<ShuttleNpc>();
            SetRef(shuttle, "_raft", raftGo.transform);
            SetRef(shuttle, "_nearPoint", nearGo.transform);
            SetRef(shuttle, "_farPoint", farGo.transform);
            SetIntArray(shuttle, "_callNodeIndices", callIndices);
            return shuttle;
        }

        /// <summary>可移动平面机关（荷塘水位 / 鸣沙流沙）：托着浮台在低位与高位之间升降。</summary>
        public static LiftPlane BuildLiftPlane(Transform parent, string name, Vector3 center, float lowY, float highY,
            Vector3 surfaceSize, Material surfaceMat, Material stoneMat, Material goldMat,
            out Transform boardNode, bool startHigh = false, int stepCount = 3)
        {
            GameObject planeGo = new GameObject(name);
            planeGo.transform.SetParent(parent, false);
            planeGo.transform.position = new Vector3(center.x, startHigh ? highY : lowY, center.z);

            // 井筒与四角导柱：让升降台看起来“立在井上”，而不是悬空乱飘
            Cylinder(parent, name + "_Shaft", new Vector3(center.x, (lowY - 0.6f) * 0.5f, center.z),
                2.6f, lowY + 0.6f, stoneMat);
            float poleY0 = -0.6f, poleY1 = Mathf.Max(highY, lowY) + 0.4f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Cylinder(parent, name + "_Guide_" + sx + "_" + sz,
                        new Vector3(center.x + sx * surfaceSize.x * 0.46f, (poleY0 + poleY1) * 0.5f, center.z + sz * surfaceSize.z * 0.46f),
                        0.34f, poleY1 - poleY0, goldMat);
                }
            }

            Box(planeGo.transform, "Surface", Vector3.zero,
                new Vector3(surfaceSize.x, 0.36f, surfaceSize.z), surfaceMat, local: true);

            // 四周细护栏（低于踏面行走高度，绝不妨碍通行）
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Cylinder(planeGo.transform, "Post_" + sx + "_" + sz,
                        new Vector3(sx * surfaceSize.x * 0.46f, 0.34f, sz * surfaceSize.z * 0.46f),
                        0.22f, 0.68f, goldMat, local: true);
                }
            }

            Cylinder(planeGo.transform, "GoldRune", new Vector3(0f, 0.40f, 0f), 1.5f, 0.10f, goldMat, local: true);
            AddBoxCollidersToChildren(planeGo.transform, new[] { "Surface" });

            boardNode = MakeNode(planeGo.transform, "PlaneNode", new Vector3(0f, 0.18f, 0f), local: true);

            LiftPlane lift = planeGo.AddComponent<LiftPlane>();
            lift.Configure(planeGo.transform, lowY, highY, startHigh);
            return lift;
        }

        /// <summary>
        /// 旋转平桥（绕竖轴，桥面以枢轴为中心对称）。路径节点是桥的子物体，随桥一起转；
        /// 两侧落脚台的近边应距枢轴 ≥ halfLength + 0.5，且扫掠圆内不得有其它静态几何。
        /// </summary>
        public static RotatingRamp BuildSwingBridge(Transform parent, string name, Vector3 pivot, float halfLength, float width,
            float startAngle, float targetAngle, Material deckMat, Material railMat, Material goldMat, out Transform[] nodes)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pivot;

            Box(go.transform, "Deck", Vector3.zero, new Vector3(halfLength * 2f, 0.8f, width), deckMat, local: true);
            for (int s = -1; s <= 1; s += 2)
                Box(go.transform, "Rail_" + s, new Vector3(0f, 0.52f, s * (width * 0.5f - 0.14f)),
                    new Vector3(halfLength * 2f - 0.5f, 0.36f, 0.22f), railMat, local: true);
            Box(go.transform, "Beam", Vector3.zero, new Vector3(halfLength * 2f - 0.3f, 0.18f, 0.5f), goldMat, local: true);
            Cylinder(go.transform, "Pier", new Vector3(0f, -pivot.y * 0.5f - 0.4f, 0f), 1.6f, pivot.y, railMat, local: true);

            nodes = new Transform[5];
            for (int i = 0; i < 5; i++)
            {
                float x = Mathf.Lerp(-halfLength + 0.5f, halfLength - 0.5f, i / 4f);
                nodes[i] = MakeNode(go.transform, "P_" + i, new Vector3(x, 0.46f, 0f), local: true);
            }

            AddClickPad(go.transform, Vector3.zero, new Vector3(halfLength * 2f + 1.4f, 2.6f, width + 1.8f));

            AddBoxCollidersToChildren(go.transform, new[] { "Deck" });

            RotatingRamp ramp = go.AddComponent<RotatingRamp>();
            ramp.Configure(startAngle, targetAngle, 45f, Vector3.up, new[] { targetAngle + 180f });
            SetFloat(ramp, "_tolerance", 4f);
            EditorUtility.SetDirty(ramp);
            return ramp;
        }

        /// <summary>旋转斜臂：从枢轴附近向外抬升，低位台面须低于臂底 0.1 以上，高位台近边距枢轴 ≥ 臂长 + 0.6。</summary>
        public static RotatingRamp BuildSlopeSwingArm(Transform parent, string name, Vector3 pivot, float length, float rise,
            float width, float startAngle, float targetAngle, Material deckMat, Material railMat, Material goldMat, out Transform[] nodes)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pivot;

            const float x0 = 0.6f;
            Vector2 a = new Vector2(x0, 0.45f), b = new Vector2(length, rise + 0.45f);
            Vector2 mid = (a + b) * 0.5f;
            float len = Vector2.Distance(a, b);
            float ang = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;

            GameObject deck = Box(go.transform, "Deck", new Vector3(mid.x, mid.y, 0f), new Vector3(len, 0.5f, width), deckMat, local: true);
            deck.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
            for (int s = -1; s <= 1; s += 2)
            {
                GameObject rail = Box(go.transform, "Rail_" + s, new Vector3(mid.x, mid.y + 0.42f, s * (width * 0.5f - 0.14f)),
                    new Vector3(len - 0.3f, 0.32f, 0.2f), railMat, local: true);
                rail.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
            }
            Cylinder(go.transform, "Pier", new Vector3(0f, 0.2f, 0f), 1.0f, 0.8f, goldMat, local: true);
            Cylinder(go.transform, "Post", new Vector3(0f, -pivot.y * 0.5f + 0.2f, 0f), 1.1f, pivot.y, railMat, local: true);

            nodes = new Transform[5];
            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f;
                Vector2 p = Vector2.Lerp(a, b, t);
                nodes[i] = MakeNode(go.transform, "P_" + i, new Vector3(p.x, p.y + 0.34f, 0f), local: true);
            }

            deck.AddComponent<BoxCollider>();

            RotatingRamp ramp = go.AddComponent<RotatingRamp>();
            ramp.Configure(startAngle, targetAngle, 45f, Vector3.up, null);
            SetFloat(ramp, "_tolerance", 4f);
            EditorUtility.SetDirty(ramp);
            return ramp;
        }

        /// <summary>借景视错觉门：只有镜头转到指定方位角时，画面里的月洞门才真正接通。</summary>
        public static PerspectiveGate BuildPerspectiveGate(Transform parent, string name, Vector3 center, float yawDeg,
            float radius, Material wallMat, Material tileMat, Material goldMat, float visualYawDeg = float.NaN)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = center;
            // 门体开向可与「接通所需镜头角」解耦：门永远顺着路开，玩家转镜头去对齐
            if (!float.IsNaN(visualYawDeg)) root.transform.rotation = Quaternion.Euler(0f, visualYawDeg, 0f);

            // 月洞门：双柱 + 圆环（无碰撞体，绝不拦截点选）
            Cylinder(root.transform, "PillarL", new Vector3(0f, 2.2f, -radius), 0.7f, 4.4f, wallMat, local: true);
            Cylinder(root.transform, "PillarR", new Vector3(0f, 2.2f, radius), 0.7f, 4.4f, wallMat, local: true);
            GameObject ring = Cylinder(root.transform, "MoonRing", new Vector3(0f, 4.5f, 0f), radius * 1.35f, 0.5f, tileMat, local: true);
            ring.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            ring.transform.localScale = new Vector3(radius * 1.35f, radius * 0.34f, radius * 0.42f);

            Box(root.transform, "Lintel", new Vector3(0f, 5.0f, 0f), new Vector3(0.9f, 0.5f, radius * 2.2f), goldMat, local: true);
            Box(root.transform, "Threshold", new Vector3(0f, 0.12f, 0f), new Vector3(2.6f, 0.24f, radius * 2.0f), goldMat, local: true);

            PerspectiveGate gate = root.AddComponent<PerspectiveGate>();
            gate.Configure(yawDeg, 30f);
            return gate;
        }

        /// <summary>固定石阶（非机关，纯关卡几何），返回沿台阶的路径节点。</summary>
        public static void BuildStairs(Transform parent, string name, Vector3 start, Vector3 end,
            float width, Material stepMat, Material trimMat, int stepCount, out Transform[] nodes)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);

            nodes = new Transform[stepCount + 1];
            Vector3 flat = new Vector3(end.x - start.x, 0f, end.z - start.z);
            bool runAlongX = Mathf.Abs(flat.x) >= Mathf.Abs(flat.z);
            float depth = Mathf.Max(1.2f, flat.magnitude / (stepCount + 2));
            for (int i = 0; i <= stepCount; i++)
            {
                float t = i / (float)stepCount;
                Vector3 p = Vector3.Lerp(start, end, t);
                if (i > 0 && i < stepCount)
                {
                    Vector3 size = runAlongX ? new Vector3(depth, 0.30f, width) : new Vector3(width, 0.30f, depth);
                    GameObject step = Box(root.transform, "Step_" + i, p - new Vector3(0f, 0.10f, 0f), size, stepMat);
                    step.AddComponent<BoxCollider>();
                }
                nodes[i] = MakeNode(root.transform, "S_" + i, p - new Vector3(0f, 0.10f, 0f));
            }

            // 两侧扶手立柱
            Vector3 mid = (start + end) * 0.5f;
            Vector3 axis = (end - start);
            Vector3 side = Vector3.Cross(axis.normalized, Vector3.up).normalized * (width * 0.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = 0; k <= 2; k++)
                {
                    Vector3 p = Vector3.Lerp(start, end, k / 2f) + side * s;
                    Cylinder(root.transform, "Post_" + s + "_" + k, p + new Vector3(0f, 0.55f, 0f), 0.22f, 1.1f, trimMat);
                }
            }

            // 台阶碰撞已在生成时逐级添加
        }

        /// <summary>
        /// 构建期穿墙自检：逐段沿路径采样角色胸口高度，若撞到非地面碰撞体即报错。
        /// 机关自身的桥体不参与判定（由 SweepValidator 负责）。
        /// </summary>
        public static int ValidatePathWalls(Transform root, Transform[] nodes, string levelName)
        {
            if (nodes == null || nodes.Length < 2) return 0;
            Physics.SyncTransforms();

            int problems = 0;
            for (int i = 0; i < nodes.Length - 1; i++)
            {
                Transform a = nodes[i];
                Transform b = nodes[i + 1];
                if (a == null || b == null) continue;

                // 机关节点之间的桥体不判定
                if (IsUnderMechanism(a) || IsUnderMechanism(b)) continue;

                Vector3 pa = a.position;
                Vector3 pb = b.position;
                int steps = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(pa, pb) / 0.45f));
                for (int s = 1; s < steps; s++)
                {
                    Vector3 p = Vector3.Lerp(pa, pb, s / (float)steps);
                    Vector3 chest = p + Vector3.up * 1.0f;
                    Collider[] hits = Physics.OverlapSphere(chest, 0.45f);
                    for (int h = 0; h < hits.Length; h++)
                    {
                        Collider c = hits[h];
                        if (c == null) continue;
                        if (c.gameObject.layer == 2) continue;
                        if (IsUnderMechanism(c.transform)) continue;
                        Bounds cb = c.bounds;
                        if (cb.max.y <= chest.y - 0.2f) continue;   // 地面不算墙
                        problems++;
                        Debug.LogError("[PathWalls] " + levelName + " 第 " + i + " 段穿墙：命中 " + c.name
                            + " 于 " + chest.ToString("F1") + "（节点 " + a.name + " → " + b.name + "）", c);
                        break;
                    }
                    if (problems > 12) return problems;
                }
            }
            return problems;
        }

        private static bool IsUnderMechanism(Transform t)
        {
            while (t != null)
            {
                if (t.GetComponent<PuzzleMechanism>() != null) return true;
                t = t.parent;
            }
            return false;
        }

        // ---------------------------------------------------------------- 伴侣 / 收集 / 粒子

        /// <summary>粒子材质（可选加色混合），用于星尘与萤火。</summary>
        public static Material GetParticleMaterial(string name, bool additive)
        {
            string path = "Assets/Materials/FX_" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                if (shader == null)
                {
                    Debug.LogWarning("[LevelBuilderCommon] 找不到粒子 shader，粒子将使用默认材质。");
                    return null;
                }
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.shader == null)
            {
                Debug.LogWarning("[LevelBuilderCommon] 粒子材质 shader 丢失，已跳过：" + path);
                return null;
            }
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend"))
                mat.SetFloat("_DstBlend", additive ? (int)UnityEngine.Rendering.BlendMode.One : (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            mat.renderQueue = additive ? 3100 : 3000;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// 伴侣 NPC「遗灵」：由一大片蓝色萤火般的星尘聚合而成的星辰体。
        /// 没有实体球体，体积感全部来自加色粒子云 + 呼吸明暗 + 名牌。
        /// </summary>
        public static CompanionFollower BuildCompanion(Transform parent, Transform leader, int style,
            Material bodyMat, Material trimMat, Material glowMat, Vector3 startPos,
            CompanionDialoguePanel dialoguePanel = null, string[] dialogueLines = null, string speakerName = "遗灵")
        {
            GameObject go = new GameObject("Companion");
            go.transform.SetParent(parent, false);
            go.transform.position = startPos + new Vector3(0f, 2.2f, 0f);
            go.layer = 2; // Ignore Raycast：不挡点选、不挡行走

            Material starMat = GetParticleMaterial("StarDust", true);

            // 外层星尘：一大团缓慢环绕的蓝色萤火
            ParticleSystem stars = new GameObject("Stars", typeof(ParticleSystem), typeof(ParticleSystemRenderer)).GetComponent<ParticleSystem>();
            stars.transform.SetParent(go.transform, false);
            stars.transform.localScale = Vector3.one * 2.4f;
            ParticleSystem.MainModule smain = stars.main;
            smain.loop = true;
            smain.startLifetime = 3.2f;
            smain.startSpeed = 0f;
            smain.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.42f);
            smain.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.32f, 0.72f, 1f, 0.95f), new Color(0.75f, 0.92f, 1f, 0.85f));
            smain.maxParticles = 90;
            smain.gravityModifier = 0f;
            smain.simulationSpace = ParticleSystemSimulationSpace.Local;
            ParticleSystem.EmissionModule semit = stars.emission;
            semit.rateOverTime = 26f;
            ParticleSystem.ShapeModule sshape = stars.shape;
            sshape.shapeType = ParticleSystemShapeType.Sphere;
            sshape.radius = 0.75f;
            ParticleSystem.VelocityOverLifetimeModule svel = stars.velocityOverLifetime;
            svel.enabled = true;
            svel.space = ParticleSystemSimulationSpace.Local;
            svel.x = new ParticleSystem.MinMaxCurve(-0.45f, 0.45f);
            svel.y = new ParticleSystem.MinMaxCurve(-0.35f, 0.55f);
            svel.z = new ParticleSystem.MinMaxCurve(-0.45f, 0.45f);
            ParticleSystem.NoiseModule snoise = stars.noise;
            snoise.enabled = true;
            snoise.strength = 0.9f;
            snoise.frequency = 0.7f;
            snoise.scrollSpeed = 0.6f;
            ParticleSystem.ColorOverLifetimeModule scolor = stars.colorOverLifetime;
            scolor.enabled = true;
            Gradient sg = new Gradient();
            sg.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0.9f, 0.7f), new GradientAlphaKey(0f, 1f) });
            scolor.color = new ParticleSystem.MinMaxGradient(sg);
            ParticleSystemRenderer sren = stars.GetComponent<ParticleSystemRenderer>();
            sren.renderMode = ParticleSystemRenderMode.Billboard;
            sren.sharedMaterial = starMat;

            // 内核：一点冷白的光
            ParticleSystem core = new GameObject("Core", typeof(ParticleSystem), typeof(ParticleSystemRenderer)).GetComponent<ParticleSystem>();
            core.transform.SetParent(go.transform, false);
            ParticleSystem.MainModule cmain = core.main;
            cmain.loop = true;
            cmain.startLifetime = 1.6f;
            cmain.startSpeed = 0f;
            cmain.startSize = new ParticleSystem.MinMaxCurve(0.55f, 1.05f);
            cmain.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.96f, 1f, 0.85f), new Color(0.45f, 0.80f, 1f, 0.6f));
            cmain.maxParticles = 22;
            cmain.gravityModifier = 0f;
            cmain.simulationSpace = ParticleSystemSimulationSpace.Local;
            ParticleSystem.EmissionModule cemit = core.emission;
            cemit.rateOverTime = 12f;
            ParticleSystem.ShapeModule cshape = core.shape;
            cshape.shapeType = ParticleSystemShapeType.Sphere;
            cshape.radius = 0.22f;
            ParticleSystem.ColorOverLifetimeModule ccolor = core.colorOverLifetime;
            ccolor.enabled = true;
            Gradient cg = new Gradient();
            cg.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.3f), new GradientAlphaKey(0f, 1f) });
            ccolor.color = new ParticleSystem.MinMaxGradient(cg);
            ParticleSystemRenderer cren = core.GetComponent<ParticleSystemRenderer>();
            cren.renderMode = ParticleSystemRenderMode.Billboard;
            cren.sharedMaterial = starMat;

            // 名牌：立体字，始终朝向镜头
            TextMesh tag = null;
            Font cjk = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (cjk != null)
            {
                GameObject tagGo = new GameObject("NameTag", typeof(TextMesh));
                tagGo.transform.SetParent(go.transform, false);
                tagGo.transform.localPosition = new Vector3(0f, 1.9f, 0f);
                tagGo.transform.localScale = Vector3.one * 0.22f;
                tag = tagGo.GetComponent<TextMesh>();
                tag.font = cjk;
                tag.text = speakerName;
                tag.fontSize = 72;
                tag.characterSize = 0.1f;
                tag.anchor = TextAnchor.MiddleCenter;
                tag.alignment = TextAlignment.Center;
                tag.color = new Color(0.68f, 0.90f, 1f, 1f);
            }

            CompanionFollower follower = go.AddComponent<CompanionFollower>();
            follower.Configure(leader, 0.42f, new Vector3(0f, 2.2f, 0f));
            follower.ConfigureVisual(stars.transform, tag);
            follower.ConfigureDialogue(dialoguePanel, dialogueLines, speakerName);
            return follower;
        }

        /// <summary>
        /// 旋转圆台（纪念碑谷式转盘）：实心石盘 + 盘缘一个落脚点。
        /// 行者站在盘缘，盘转半圈即换到对面——盘体半径小于两端台座的间隙，因此旋转时绝不与台座相交。
        /// 通道 0 = 盘缘朝向目标台（可下盘），通道 1 = 盘缘朝向来台（可登盘）。
        /// </summary>
        public static RotatingRamp BuildTurntable(Transform parent, string name, Vector3 center, float discRadius,
            float startAngle, float targetAngle, float extraAngle,
            Material discMat, Material trimMat, Material goldMat, out Transform[] nodes)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;

            Cylinder(go.transform, "Disc", Vector3.zero, discRadius * 2f, 0.8f, discMat, local: true);
            Cylinder(go.transform, "Rim", new Vector3(0f, 0.38f, 0f), discRadius * 2.04f, 0.10f, goldMat, local: true);
            Cylinder(go.transform, "Hub", new Vector3(0f, 0.46f, 0f), 1.2f, 0.3f, goldMat, local: true);
            AddBoxCollidersToChildren(go.transform, new[] { "Disc" });

            nodes = new Transform[1];
            nodes[0] = MakeNode(go.transform, "P_Rim", new Vector3(discRadius - 0.45f, 0.46f, 0f), local: true);

            RotatingRamp ramp = go.AddComponent<RotatingRamp>();
            ramp.Configure(startAngle, targetAngle, 45f, Vector3.up, new[] { extraAngle });
            SetFloat(ramp, "_tolerance", 4f);
            EditorUtility.SetDirty(ramp);
            return ramp;
        }

        /// <summary>把「块+连接」构建器的结果搬到各关统一的局部变量里。</summary>
        public static void CopyFromBlock(BlockLevelBuilder b,
            out PuzzleMechanism[] mechs, out PathLinkIndicator[] indicators,
            out System.Collections.Generic.List<Transform> nodes,
            out System.Collections.Generic.List<int> gates,
            out System.Collections.Generic.List<int> chans)
        {
            mechs = new PuzzleMechanism[b.Mechanisms.Count];
            for (int i = 0; i < mechs.Length; i++) mechs[i] = b.Mechanisms[i];
            indicators = new PathLinkIndicator[b.Indicators.Count];
            for (int i = 0; i < indicators.Length; i++) indicators[i] = b.Indicators[i];
            nodes = b.Nodes;
            gates = b.Gates;
            chans = b.Channels;
        }

        /// <summary>
        /// 立面旋转悬臂：枢轴带偏航朝向，臂在「竖直面」内摆动（−90° 垂下 → 0° 放平）。
        /// 关键：偏航角放在父节点上，RotatingRamp 只覆写子节点的本地旋转，因此臂永远朝对岸摆，不会歪 90°。
        /// </summary>
        public static RotatingRamp BuildVerticalArm(Transform parent, string name, Vector3 pivot, float yawDeg,
            float length, float width, Material deckMat, Material railMat, Material goldMat,
            out Transform[] nodes, bool twoStateToggle = false)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pivot;
            root.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            GameObject arm = new GameObject("Arm");
            arm.transform.SetParent(root.transform, false);

            GameObject deck = Box(arm.transform, "Deck", new Vector3(length * 0.5f, 0f, 0f),
                new Vector3(length, 0.55f, width), deckMat, local: true);
            deck.AddComponent<BoxCollider>();
            for (int sSide = -1; sSide <= 1; sSide += 2)
                Box(arm.transform, "Rail_" + sSide, new Vector3(length * 0.5f, 0.42f, sSide * (width * 0.5f - 0.14f)),
                    new Vector3(length - 0.4f, 0.3f, 0.16f), railMat, local: true);
            Cylinder(arm.transform, "Hub", Vector3.zero, 1.3f, 0.7f, goldMat, local: true);
            AddClickPad(arm.transform, new Vector3(length * 0.5f, 0.2f, 0f), new Vector3(length + 1.2f, 2.4f, width + 1.6f));

            nodes = new Transform[2];
            nodes[0] = MakeNode(arm.transform, "P_Mid", new Vector3(length * 0.5f, 0.42f, 0f), local: true);
            nodes[1] = MakeNode(arm.transform, "P_Tip", new Vector3(length - 0.35f, 0.42f, 0f), local: true);

            RotatingRamp ramp = arm.AddComponent<RotatingRamp>();
            if (twoStateToggle) ramp.ConfigureToggle(-90f, 0f, Vector3.forward);   // 垂下 ↔ 放平，一按即换
            else ramp.Configure(-90f, 0f, 45f, Vector3.forward, null);             // 本地 Z 轴 = 竖直面
            SetFloat(ramp, "_tolerance", 5f);
            EditorUtility.SetDirty(ramp);
            return ramp;
        }

        /// <summary>
        /// 旋转横臂（Qube 第二关的中央转盘）：盘面上一条可转的横臂，45° 起始、轻点转正。
        /// 通道 0 = 横臂对齐；横臂两端对称，故对齐时同时接通两侧。
        /// </summary>
        public static RotatingRamp BuildRotaryBar(Transform parent, string name, Vector3 center, float reach,
            Material barMat, Material trimMat, Material goldMat, out Transform[] nodes)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;

            Box(go.transform, "Bar", new Vector3(0f, 0.42f, 0f), new Vector3(reach * 2f, 0.4f, 2.2f), barMat, local: true)
                .AddComponent<BoxCollider>();
            for (int sSide = -1; sSide <= 1; sSide += 2)
                Box(go.transform, "Rail_" + sSide, new Vector3(0f, 0.62f, sSide * 0.95f),
                    new Vector3(reach * 2f - 0.4f, 0.26f, 0.16f), trimMat, local: true);
            Cylinder(go.transform, "Hub", new Vector3(0f, 0.62f, 0f), 1.3f, 0.3f, goldMat, local: true);
            AddClickPad(go.transform, new Vector3(0f, 0.3f, 0f), new Vector3(reach * 2f + 1.2f, 2.2f, 4.2f));

            nodes = new Transform[2];
            nodes[0] = MakeNode(go.transform, "P_L", new Vector3(-reach + 0.35f, 0.62f, 0f), local: true);
            nodes[1] = MakeNode(go.transform, "P_R", new Vector3(reach - 0.35f, 0.62f, 0f), local: true);

            RotatingRamp ramp = go.AddComponent<RotatingRamp>();
            ramp.Configure(45f, 0f, 45f, Vector3.up, new[] { 180f });
            SetFloat(ramp, "_tolerance", 5f);
            EditorUtility.SetDirty(ramp);
            return ramp;
        }

        /// <summary>
        /// 给机关加一个放大的隐形点击区：手机上细长桥面很难点中，
        /// 用一块无渲染的 BoxCollider 包住整段桥身，点哪都能转。
        /// </summary>
        public static void AddClickPad(Transform mechanismRoot, Vector3 localCenter, Vector3 size)
        {
            GameObject pad = new GameObject("ClickPad");
            pad.transform.SetParent(mechanismRoot, false);
            pad.transform.localPosition = localCenter;
            BoxCollider col = pad.AddComponent<BoxCollider>();
            col.size = size;
        }

        /// <summary>题签：宣纸竖签，逐字写出唱词，末尾盖红印（code-poem-film 的做法）。</summary>
        public static VerseSlip BuildVerseSlip(Transform canvas)
        {
            Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            GameObject root = new GameObject("VerseSlip", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            RectTransform rect = (RectTransform)root.transform;
            rect.SetParent(canvas, false);
            rect.anchorMin = new Vector2(0.958f, 0.52f);
            rect.anchorMax = new Vector2(0.958f, 0.52f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.sizeDelta = new Vector2(215f, 640f);
            rect.anchoredPosition = Vector2.zero;
            Image img = root.GetComponent<Image>();
            img.sprite = uiSprite;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.95f, 0.92f, 0.84f, 0.97f);
            CanvasGroup group = root.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;

            // 朱红边框
            GameObject border = new GameObject("Border", typeof(RectTransform), typeof(Image));
            RectTransform br = (RectTransform)border.transform;
            br.SetParent(rect, false);
            Stretch(br, 4f);
            Image bimg = border.GetComponent<Image>();
            bimg.sprite = uiSprite;
            bimg.type = Image.Type.Sliced;
            bimg.color = new Color(0.62f, 0.14f, 0.11f, 0.92f);

            Text title = CreateText(rect, "SlipTitle", "题", 32, TextAnchor.UpperCenter, new Color(0.20f, 0.13f, 0.08f, 1f));
            RectTransform tr = title.rectTransform;
            tr.anchorMin = new Vector2(0f, 1f);
            tr.anchorMax = new Vector2(1f, 1f);
            tr.pivot = new Vector2(0.5f, 1f);
            tr.sizeDelta = new Vector2(-30f, 88f);
            tr.anchoredPosition = new Vector2(0f, -26f);

            Text line = CreateText(rect, "SlipLine", "", 32, TextAnchor.UpperCenter, new Color(0.16f, 0.11f, 0.07f, 1f));
            RectTransform lr = line.rectTransform;
            lr.anchorMin = new Vector2(0f, 1f);
            lr.anchorMax = new Vector2(1f, 1f);
            lr.pivot = new Vector2(0.5f, 1f);
            lr.sizeDelta = new Vector2(-34f, 470f);
            lr.anchoredPosition = new Vector2(0f, -122f);
            line.verticalOverflow = VerticalWrapMode.Overflow;
            line.horizontalOverflow = HorizontalWrapMode.Wrap;

            // 笔尖（朱红小点）
            GameObject brush = new GameObject("Brush", typeof(RectTransform), typeof(Image));
            RectTransform brt = (RectTransform)brush.transform;
            brt.SetParent(rect, false);
            brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 1f);
            brt.pivot = new Vector2(0.5f, 0.5f);
            brt.sizeDelta = new Vector2(16f, 16f);
            brt.anchoredPosition = new Vector2(0f, 120f);
            brush.GetComponent<Image>().color = new Color(0.78f, 0.16f, 0.12f, 0.95f);

            // 印章
            GameObject seal = new GameObject("Seal", typeof(RectTransform), typeof(Image));
            RectTransform sr = (RectTransform)seal.transform;
            sr.SetParent(rect, false);
            sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0f);
            sr.pivot = new Vector2(0.5f, 0.5f);
            sr.sizeDelta = new Vector2(70f, 70f);
            sr.anchoredPosition = new Vector2(0f, 34f);
            Image simg = seal.GetComponent<Image>();
            simg.sprite = uiSprite;
            simg.type = Image.Type.Sliced;
            simg.color = new Color(0.72f, 0.13f, 0.10f, 0.95f);
            Text sealTxt = CreateText(seal.transform, "SealText", "寻", 26, TextAnchor.MiddleCenter, new Color(0.99f, 0.95f, 0.88f));
            Stretch(sealTxt.rectTransform, 2f);

            VerseSlip slip = root.AddComponent<VerseSlip>();
            slip.Configure(group, title, line, brt, sr);
            return slip;
        }

        /// <summary>遗灵对话卡（底部宣纸卡 + 打字机 + 续句提示）。</summary>
        public static CompanionDialoguePanel BuildCompanionDialogue(Transform canvas)
        {
            Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            GameObject root = new GameObject("CompanionDialogue", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            RectTransform rect = (RectTransform)root.transform;
            rect.SetParent(canvas, false);
            // 左下角，约占屏幕 1/8（0.375 × 0.33 ≈ 12.4% 面积）
            rect.anchorMin = new Vector2(0.03f, 0.105f);
            rect.anchorMax = new Vector2(0.405f, 0.435f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image img = root.GetComponent<Image>();
            img.sprite = uiSprite;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.97f, 0.94f, 0.87f, 0.97f);
            CanvasGroup group = root.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;

            // 左侧竖排名牌
            GameObject tagGo = new GameObject("SpeakerTag", typeof(RectTransform), typeof(Image));
            RectTransform tagRect = (RectTransform)tagGo.transform;
            tagRect.SetParent(rect, false);
            tagRect.anchorMin = new Vector2(0f, 0f);
            tagRect.anchorMax = new Vector2(0f, 1f);
            tagRect.pivot = new Vector2(0f, 0.5f);
            tagRect.sizeDelta = new Vector2(96f, 0f);
            tagRect.anchoredPosition = new Vector2(10f, 0f);
            Image tagImg = tagGo.GetComponent<Image>();
            tagImg.sprite = uiSprite;
            tagImg.type = Image.Type.Sliced;
            tagImg.color = new Color(0.52f, 0.13f, 0.11f, 0.95f);

            Text speaker = CreateText(tagRect, "SpeakerText", "遗灵", 30, TextAnchor.MiddleCenter, new Color(0.98f, 0.94f, 0.84f, 1f));
            Stretch(speaker.rectTransform, 6f);

            Text body = CreateText(rect, "BodyText", "", 34, TextAnchor.UpperLeft, new Color(0.17f, 0.12f, 0.08f, 1f));
            RectTransform br = body.rectTransform;
            br.anchorMin = new Vector2(0f, 0f);
            br.anchorMax = new Vector2(1f, 1f);
            br.offsetMin = new Vector2(110f, 10f);
            br.offsetMax = new Vector2(-12f, -8f);

            Text hint = CreateText(rect, "ContinueHint", "…", 30, TextAnchor.LowerRight, new Color(0.55f, 0.40f, 0.14f, 0.95f));
            RectTransform hr = hint.rectTransform;
            hr.anchorMin = new Vector2(1f, 0f);
            hr.anchorMax = new Vector2(1f, 0f);
            hr.pivot = new Vector2(1f, 0f);
            hr.sizeDelta = new Vector2(60f, 40f);
            hr.anchoredPosition = new Vector2(-12f, 6f);

            // 轻点卡片继续
            Button click = root.AddComponent<Button>();
            click.targetGraphic = img;
            CompanionDialoguePanel panel = root.AddComponent<CompanionDialoguePanel>();
            panel.Configure(group, speaker, body, hint);
            UnityEventTools.AddPersistentListener(click.onClick, panel.Advance);
            return panel;
        }

        /// <summary>后期辉光 + 饱和 + 暗角（让金饰、灯火、遗灵真正“亮”起来）。</summary>
        public static void CreatePostFX(Transform root)
        {
            const string profilePath = "Assets/Settings/XunyiPostFX.asset";
            UnityEngine.Rendering.VolumeProfile profile = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }

            UnityEngine.Rendering.Universal.Bloom bloom = profile.Add<UnityEngine.Rendering.Universal.Bloom>(true);
            bloom.intensity.overrideState = true; bloom.intensity.value = 0.85f;
            bloom.threshold.overrideState = true; bloom.threshold.value = 0.82f;
            bloom.scatter.overrideState = true; bloom.scatter.value = 0.72f;
            bloom.tint.overrideState = true; bloom.tint.value = new Color(1f, 0.94f, 0.82f);

            UnityEngine.Rendering.Universal.ColorAdjustments ca = profile.Add<UnityEngine.Rendering.Universal.ColorAdjustments>(true);
            ca.saturation.overrideState = true; ca.saturation.value = 14f;
            ca.contrast.overrideState = true; ca.contrast.value = 8f;
            ca.postExposure.overrideState = true; ca.postExposure.value = 0.15f;

            UnityEngine.Rendering.Universal.Vignette vig = profile.Add<UnityEngine.Rendering.Universal.Vignette>(true);
            vig.intensity.overrideState = true; vig.intensity.value = 0.28f;
            vig.smoothness.overrideState = true; vig.smoothness.value = 0.45f;

            UnityEngine.Rendering.Universal.Tonemapping tone = profile.Add<UnityEngine.Rendering.Universal.Tonemapping>(true);
            tone.mode.overrideState = true; tone.mode.value = UnityEngine.Rendering.Universal.TonemappingMode.ACES;

            GameObject go = new GameObject("PostFX");
            go.transform.SetParent(root, false);
            UnityEngine.Rendering.Volume volume = go.AddComponent<UnityEngine.Rendering.Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = profile;
            EditorUtility.SetDirty(profile);
        }

        /// <summary>材质自发光（金饰、灯火、遗灵核心）。</summary>
        public static void SetEmissive(Material mat, Color color, float intensity)
        {
            if (mat == null) return;
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * intensity);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(mat);
        }

        /// <summary>秦腔残页收集品：悬浮旋转的戏文纸页，带可点选碰撞体。</summary>
        public static CollectibleVerse BuildVersePage(Transform parent, Vector3 pos, Material paperMat, Material sealMat)
        {
            GameObject go = new GameObject("VersePage");
            go.transform.SetParent(parent, false);
            go.transform.position = pos + new Vector3(0f, 1.5f, 0f);

            Box(go.transform, "Page", Vector3.zero, new Vector3(0.06f, 1.5f, 1.1f), paperMat, local: true);
            Box(go.transform, "Seal", new Vector3(0f, 0.3f, 0.2f), new Vector3(0.10f, 0.5f, 0.5f), sealMat, local: true);
            BoxCollider col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(1.6f, 2.2f, 1.8f); // 放大的隐形点选区，手指不落空

            CollectibleVerse page = go.AddComponent<CollectibleVerse>();
            return page;
        }

        /// <summary>程序化氛围粒子（花瓣 / 萤火 / 沙金 / 金尘）。driftY 为负即飘落。</summary>
        public static ParticleSystem BuildAmbientParticles(Transform parent, string name, Vector3 pos,
            Color colorA, Color colorB, Vector3 area, int maxParticles, float size, float driftY, float driftXZ, float life)
        {
            GameObject go = new GameObject(name, typeof(ParticleSystem), typeof(ParticleSystemRenderer));
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.layer = 2;

            ParticleSystem ps = go.GetComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.startLifetime = life;
            main.startSpeed = 0f;
            main.startSize = size;
            main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
            main.maxParticles = maxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0f;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = maxParticles / life;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = area;

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.y = new ParticleSystem.MinMaxCurve(driftY, driftY * 1.35f);
            vel.x = new ParticleSystem.MinMaxCurve(-driftXZ, driftXZ);
            vel.z = new ParticleSystem.MinMaxCurve(-driftXZ, driftXZ);

            ParticleSystem.RotationOverLifetimeModule rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-0.9f, 0.9f);

            ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime;
            color.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.18f), new GradientAlphaKey(0.9f, 0.75f), new GradientAlphaKey(0f, 1f) });
            color.color = new ParticleSystem.MinMaxGradient(g);

            ParticleSystemRenderer rend = go.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Billboard;
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader != null)
            {
                string matPath = "Assets/Materials/FX_" + name + ".mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(shader);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                    mat.SetFloat("_Surface", 1f); // Transparent
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                rend.sharedMaterial = mat;
            }

            return ps;
        }

        /// <summary>横移滑台机关：档位局部偏移，落定目标档位才放行（莫高窟滑栈 / 紫禁金砖）。</summary>
        public static SlidingPlatform BuildSlidingPlatform(Transform parent, string name, Vector3 center,
            Vector3 surfaceSize, Vector3 stopA, Vector3 stopB, Material surfaceMat, Material trimMat, Material goldMat,
            out Transform boardNode, bool startAtB = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;

            // 滑轨底座：行程下方的导向石梁 + 两端挡柱，杜绝“浮空乱滑”的观感
            Vector3 lo = Vector3.Min(stopA, stopB), hi = Vector3.Max(stopA, stopB);
            Vector3 gCenter = center + (lo + hi) * 0.5f - new Vector3(0f, 0.62f, 0f);
            Vector3 gSize = new Vector3(hi.x - lo.x + surfaceSize.x + 0.7f, 0.5f, hi.z - lo.z + surfaceSize.z + 0.7f);
            Box(parent, name + "_Guide", gCenter, gSize, trimMat);
            for (int e = 0; e < 2; e++)
            {
                Vector3 end = center + (e == 0 ? stopA : stopB);
                Cylinder(parent, name + "_Stop_" + e, end + new Vector3(0f, 0.55f, 0f), 0.4f, 1.1f, goldMat);
            }

            Box(go.transform, "Surface", Vector3.zero, new Vector3(surfaceSize.x, 0.36f, surfaceSize.z), surfaceMat, local: true);
            for (int s = -1; s <= 1; s += 2)
                Box(go.transform, "Rail_" + s, new Vector3(0f, 0.3f, s * (surfaceSize.z * 0.5f - 0.12f)),
                    new Vector3(surfaceSize.x - 0.3f, 0.26f, 0.2f), trimMat, local: true);
            Cylinder(go.transform, "GoldRune", new Vector3(0f, 0.4f, 0f), 1.3f, 0.09f, goldMat, local: true);
            AddBoxCollidersToChildren(go.transform, new[] { "Surface" });

            boardNode = MakeNode(go.transform, "BoardNode", new Vector3(0f, 0.18f, 0f), local: true);

            SlidingPlatform slide = go.AddComponent<SlidingPlatform>();
            Vector3 origin = center;
            if (startAtB) origin = center + stopB;
            go.transform.position = origin;
            slide.Configure(new Vector3(0f, 0f, 0f), new[] { stopB * -1f, stopB }, startAtB ? 1 : 0, startAtB ? 0 : 1);
            return slide;
        }

        // ---------------------------------------------------------------- 水墨 / 相机 / 灯光

        public static InkPaintingToggle BuildInkToggle(Transform parent, InkStyle style)
        {
            GameObject go = new GameObject("InkPainting");
            go.transform.SetParent(parent, false);
            InkPaintingToggle toggle = go.AddComponent<InkPaintingToggle>();
            SetFloat(toggle, "_strength", style.strength);
            SetFloat(toggle, "_lineStrength", style.lineStrength);
            SetFloat(toggle, "_lineThickness", style.lineThickness);
            SetFloat(toggle, "_inkWash", style.wash);
            SetFloat(toggle, "_paperTexture", style.paper);
            SetFloat(toggle, "_contrast", style.contrast);
            SetFloat(toggle, "_whiteSpace", style.whiteSpace);
            SetFloat(toggle, "_vignette", style.vignette);
            SetColor(toggle, "_inkColor", style.ink);
            SetColor(toggle, "_paperColor", style.paperColor);
            return toggle;
        }

        public static void CreateLighting(Color sky, Color equator, Color ground, Color keyColor, float keyIntensity, Vector3 keyEuler, Color fillColor, float fillIntensity)
        {
            // 环境光整体压暗：避免画面发灰发雾，让墨色沉下去、明暗拉开
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky * 0.62f;
            RenderSettings.ambientEquatorColor = equator * 0.58f;
            RenderSettings.ambientGroundColor = ground * 0.55f;
            RenderSettings.fog = false;

            GameObject keyGo = new GameObject("Key Light");
            Light key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = keyColor;
            key.intensity = keyIntensity;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 0.68f;
            keyGo.transform.rotation = Quaternion.Euler(keyEuler);

            GameObject fillGo = new GameObject("Fill Light");
            Light fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = fillColor;
            fill.intensity = fillIntensity;
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.Euler(22f, keyEuler.y + 180f, 0f);
        }

        public static Camera BuildOrthoCamera(Transform root, Bounds bounds, Color skyTop, Color skyMid, Color skyBottom,
            Color mountainTint, Color sunColor, string backdropName, float pitch, float yaw, float distance, float padding,
            Transform followTarget = null, float followZoom = 0.26f)
        {
            GameObject go = new GameObject("Main Camera");
            go.transform.SetParent(root, false);
            go.tag = "MainCamera";

            Camera cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = skyMid;
            cam.nearClipPlane = 1.5f;
            cam.farClipPlane = 1400f;
            cam.allowHDR = true;      // 配合辉光后期，金饰与灯火才有光晕
            cam.allowMSAA = true; // 配合 URP MSAA 4x，勾线与飞檐轮廓更干净

            go.AddComponent<AudioListener>();

            const float aspect = 1080f / 1920f;
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 forward = rotation * Vector3.forward;
            Vector3 right = rotation * Vector3.right;
            Vector3 up = rotation * Vector3.up;

            float halfW = 0f, halfH = 0f;
            Vector3 ext = bounds.extents;
            for (int i = 0; i < 8; i++)
            {
                Vector3 d = new Vector3(
                    ((i & 1) == 0 ? -1f : 1f) * ext.x,
                    ((i & 2) == 0 ? -1f : 1f) * ext.y,
                    ((i & 4) == 0 ? -1f : 1f) * ext.z);
                halfW = Mathf.Max(halfW, Mathf.Abs(Vector3.Dot(d, right)));
                halfH = Mathf.Max(halfH, Mathf.Abs(Vector3.Dot(d, up)));
            }

            cam.orthographicSize = Mathf.Max(halfH, halfW / aspect) * padding;
            cam.transform.rotation = rotation;
            cam.transform.position = bounds.center - forward * distance;

            AttachSkyBackdrop(cam, backdropName, skyTop, skyMid, skyBottom, mountainTint, sunColor);

            CameraOrbit orbit = go.AddComponent<CameraOrbit>();
            orbit.Configure(bounds.center, distance, pitch, yaw);
            if (followTarget != null) orbit.ConfigureFollow(followTarget, bounds, followZoom, 3.2f);

            return cam;
        }

        private static void AttachSkyBackdrop(Camera cam, string fileName, Color top, Color mid, Color bottom,
            Color mountainTint, Color sunColor)
        {
            string texPath = ArtFolder + "/" + fileName + "_Sky.png";
            string matPath = "Assets/Materials/" + fileName + "_Sky.mat";

            const int w = 256;
            const int h = 512;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                Color grad = ny > 0.5f
                    ? Color.Lerp(mid, top, (ny - 0.5f) * 2f)
                    : Color.Lerp(bottom, mid, ny * 2f);

                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    Color c = grad;

                    float dist = Vector2.Distance(new Vector2(nx, ny * 1.45f), new Vector2(0.72f, 1.15f));
                    if (dist < 0.22f)
                        c = Color.Lerp(sunColor, c, Mathf.SmoothStep(0.06f, 0.22f, dist));

                    float grain = Mathf.Sin(x * 0.41f + y * 0.23f) * Mathf.Cos(y * 0.31f - x * 0.17f) * 0.012f;
                    c.r += grain; c.g += grain; c.b += grain;

                    // 两层水墨远山：硬边剪影 + 淡墨晕染，取代原先糊成一片的雾状渐变
                    float mFar = 0.355f + 0.085f * Mathf.Sin(nx * 6.28f + 0.7f) + 0.035f * Mathf.Cos(nx * 13.4f);
                    if (ny < mFar)
                        c = Color.Lerp(c, mountainTint, Mathf.SmoothStep(mFar, mFar - 0.012f, ny) * 0.55f);

                    float mNear = 0.235f + 0.065f * Mathf.Sin(nx * 9.0f + 2.4f) + 0.02f * Mathf.Sin(nx * 23f);
                    if (ny < mNear)
                        c = Color.Lerp(c, mountainTint * 0.62f, Mathf.SmoothStep(mNear, mNear - 0.008f, ny) * 0.80f);

                    // 山脚留白带（宣纸色），让建筑从雾气中“跳”出来
                    float mist = smooth(0.20f, 0.30f, ny) * (1f - smooth(0.30f, 0.40f, ny));
                    c = Color.Lerp(c, new Color(0.97f, 0.95f, 0.90f), mist * 0.55f);

                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
            TextureImporter ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (ti != null)
            {
                ti.mipmapEnabled = false;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.maxTextureSize = 512;
                ti.SaveAndReimport();
            }

            Texture2D imported = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

            // 天幕是全屏背景：万一 shader 取不到就会整屏洋红，因此逐级兜底并强制校验
            Shader unlit = Shader.Find("Unlit/Texture");
            if (unlit == null) unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit == null) unlit = Shader.Find("Unlit/Transparent");
            if (unlit == null)
            {
                Debug.LogError("[LevelBuilderCommon] 找不到任何可用的无光照 shader，已跳过天空背景。");
                return;
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(unlit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader == null || !mat.shader.isSupported)
            {
                mat.shader = unlit;
            }
            else
            {
                mat.shader = unlit;
            }
            if (mat.shader == null)
            {
                Debug.LogError("[LevelBuilderCommon] 天空材质 shader 赋值失败，已回退为内置 Unlit/Texture。");
                mat.shader = Shader.Find("Unlit/Texture");
            }
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", imported);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", imported);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "SkyBackdrop";
            quad.transform.SetParent(cam.transform, false);
            quad.transform.localPosition = new Vector3(0f, 0f, 1080f);
            quad.transform.localRotation = Quaternion.identity;
            float height = cam.orthographicSize * 2.4f;
            quad.transform.localScale = new Vector3(height * 1.35f, height, 1f);

            Collider col = quad.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            MeshRenderer mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private static float smooth(float a, float b, float v) => Mathf.SmoothStep(a, b, v);

        public static void CreateAudioManager()
        {
            AudioClip bgm = ImportBgm();
            GameObject go = new GameObject("AudioManager", typeof(AudioSource), typeof(AudioManager), typeof(SfxSynth));

            AudioSource source = go.GetComponent<AudioSource>();
            source.clip = bgm;
            source.playOnAwake = true;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0.8f;

            SetRef(go.GetComponent<AudioManager>(), "_bgmSource", source);
        }

        public static AudioClip ImportBgm()
        {
            if (File.Exists(BgmSource) && !File.Exists(BgmPath))
            {
                File.Copy(BgmSource, BgmPath, true);
                AssetDatabase.ImportAsset(BgmPath, ImportAssetOptions.ForceUpdate);
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(BgmPath);
        }

        public static Canvas BuildCanvas()
        {
            GameObject go = new GameObject("Level Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;

            GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            return canvas;
        }

        // ---------------------------------------------------------------- UI

        public static void BuildLevelHud(Transform canvas, Level1Director director, InkPaintingToggle ink,
            string titleName, string controlTip, out Text progressText, out Text statusText)
        {
            Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            GameObject topBar = new GameObject("TopHudBar", typeof(RectTransform), typeof(Image));
            RectTransform topRect = (RectTransform)topBar.transform;
            topRect.SetParent(canvas, false);
            topRect.anchorMin = new Vector2(0.035f, 0.922f);
            topRect.anchorMax = new Vector2(0.965f, 0.978f);
            topRect.offsetMin = Vector2.zero;
            topRect.offsetMax = Vector2.zero;
            Image topImg = topBar.GetComponent<Image>();
            topImg.sprite = uiSprite;
            topImg.type = Image.Type.Sliced;
            topImg.color = new Color(0.13f, 0.10f, 0.08f, 0.78f);
            topImg.raycastTarget = false;

            progressText = CreateText(topRect, "ProgressText", titleName + "  ·  机关连通 0/0", 34,
                TextAnchor.MiddleLeft, new Color(0.96f, 0.91f, 0.80f, 1f));
            RectTransform pr = progressText.rectTransform;
            pr.anchorMin = new Vector2(0f, 0f);
            pr.anchorMax = new Vector2(0.50f, 1f);
            pr.offsetMin = new Vector2(24f, 0f);
            pr.offsetMax = Vector2.zero;

            Button btnInk = CreateSmallHudButton(topRect, "BtnInk", "水 墨 · 浓", new Vector2(0.505f, 0.14f), new Vector2(0.615f, 0.86f), new Color(0.16f, 0.14f, 0.13f, 0.96f));
            Button btnReset = CreateSmallHudButton(topRect, "BtnResetCam", "视 角", new Vector2(0.625f, 0.14f), new Vector2(0.735f, 0.86f), new Color(0.26f, 0.20f, 0.14f, 0.96f));
            Button btnReplay = CreateSmallHudButton(topRect, "BtnRestart", "重 来", new Vector2(0.745f, 0.14f), new Vector2(0.855f, 0.86f), new Color(0.26f, 0.20f, 0.14f, 0.96f));
            Button btnMenu = CreateSmallHudButton(topRect, "BtnMenu", "返 回", new Vector2(0.865f, 0.14f), new Vector2(0.975f, 0.86f), new Color(0.48f, 0.12f, 0.10f, 0.96f));

            if (ink != null)
            {
                UnityEventTools.AddPersistentListener(btnInk.onClick, ink.Cycle);
                Text inkLabel = btnInk.GetComponentInChildren<Text>();
                ink.SetModeLabel(inkLabel);
                SetRef(ink, "_label", inkLabel);   // 序列化引用：运行时也能刷新按钮文字
            }
            UnityEventTools.AddPersistentListener(btnReset.onClick, director.OnClickResetCamera);
            UnityEventTools.AddPersistentListener(btnReplay.onClick, director.OnClickRestart);
            UnityEventTools.AddPersistentListener(btnMenu.onClick, director.OnClickReturnMenu);

            Text hint = CreateText(canvas, "Hint", controlTip, 22, TextAnchor.MiddleCenter,
                new Color(0.20f, 0.15f, 0.12f, 0.86f));
            RectTransform hr = hint.rectTransform;
            hr.anchorMin = new Vector2(0.04f, 0.845f);
            hr.anchorMax = new Vector2(0.66f, 0.878f);
            hr.offsetMin = Vector2.zero;
            hr.offsetMax = Vector2.zero;

            GameObject bottomBar = new GameObject("StatusBanner", typeof(RectTransform), typeof(Image));
            RectTransform bRect = (RectTransform)bottomBar.transform;
            bRect.SetParent(canvas, false);
            bRect.anchorMin = new Vector2(0.04f, 0.026f);
            bRect.anchorMax = new Vector2(0.96f, 0.092f);
            bRect.offsetMin = Vector2.zero;
            bRect.offsetMax = Vector2.zero;
            Image bImg = bottomBar.GetComponent<Image>();
            bImg.sprite = uiSprite;
            bImg.type = Image.Type.Sliced;
            bImg.color = new Color(0.97f, 0.94f, 0.88f, 0.90f);
            bImg.raycastTarget = false;

            statusText = CreateText(bRect, "StatusText", "前路暂未通畅 · 点击或拖动机关接续道路", 27,
                TextAnchor.MiddleLeft, new Color(0.34f, 0.22f, 0.14f, 0.96f));
            RectTransform sr = statusText.rectTransform;
            sr.anchorMin = new Vector2(0f, 0f);
            sr.anchorMax = new Vector2(0.74f, 1f);
            sr.offsetMin = new Vector2(28f, 6f);
            sr.offsetMax = new Vector2(-10f, -6f);

            Button btnGo = CreateSmallHudButton(bRect, "BtnAdvance", "前行",
                new Vector2(0.75f, 0.12f), new Vector2(0.975f, 0.88f), new Color(0.62f, 0.13f, 0.11f, 0.96f), 36);
            UnityEventTools.AddPersistentListener(btnGo.onClick, director.OnClickAdvance);
        }

        /// <summary>秦腔残页计数（顶栏下方右侧）。</summary>
        public static Text BuildVerseCounter(Transform canvas)
        {
            Text verse = CreateText(canvas, "VerseCounter", "残页 0/3", 22, TextAnchor.MiddleRight,
                new Color(0.55f, 0.36f, 0.10f, 0.95f));
            RectTransform vr = verse.rectTransform;
            vr.anchorMin = new Vector2(0.70f, 0.879f);
            vr.anchorMax = new Vector2(0.965f, 0.912f);
            vr.offsetMin = Vector2.zero;
            vr.offsetMax = Vector2.zero;
            return verse;
        }

        private static Button CreateSmallHudButton(Transform parent, string name, string label,
            Vector2 aMin, Vector2 aMax, Color color, int fontSize = 30)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(MenuButtonJuice));
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = aMin;
            rect.anchorMax = aMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image img = go.GetComponent<Image>();
            img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            img.type = Image.Type.Sliced;
            img.color = color;

            // 金色描边 + 内投影：墨底金字，夜里也看得清
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.86f, 0.68f, 0.32f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);
            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
            shadow.effectDistance = new Vector2(0f, -3f);

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            Text t = CreateText(rect, "Label", label, fontSize, TextAnchor.MiddleCenter, new Color(0.99f, 0.95f, 0.86f, 1f));
            Stretch(t.rectTransform, 4f);
            Outline tOutline = t.gameObject.AddComponent<Outline>();
            tOutline.effectColor = new Color(0.10f, 0.07f, 0.05f, 0.85f);
            tOutline.effectDistance = new Vector2(1.5f, -1.5f);
            return btn;
        }

        public static LevelIntro BuildIntro(Transform canvas, string titleText, string subtitleText)
        {
            GameObject root = new GameObject("IntroOverlay", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            RectTransform rect = (RectTransform)root.transform;
            rect.SetParent(canvas, false);
            Stretch(rect);

            Image bg = root.GetComponent<Image>();
            bg.color = new Color(0.06f, 0.05f, 0.05f, 1f);
            bg.raycastTarget = true;

            GameObject line = new GameObject("GoldLine", typeof(RectTransform), typeof(Image));
            RectTransform lr = (RectTransform)line.transform;
            lr.SetParent(root.transform, false);
            lr.anchorMin = lr.anchorMax = new Vector2(0.5f, 0.5f);
            lr.sizeDelta = new Vector2(360f, 4f);
            lr.anchoredPosition = new Vector2(0f, -20f);
            line.GetComponent<Image>().color = new Color(0.84f, 0.67f, 0.34f, 0.85f);

            Text title = CreateText(root.transform, "Title", titleText, 96, TextAnchor.MiddleCenter,
                new Color(0.97f, 0.93f, 0.83f));
            Outline titleOutline = title.gameObject.AddComponent<Outline>();
            titleOutline.effectColor = new Color(0.80f, 0.60f, 0.26f, 0.95f);
            titleOutline.effectDistance = new Vector2(3f, -3f);
            RectTransform tr = title.rectTransform;
            tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0.5f);
            tr.sizeDelta = new Vector2(920f, 160f);
            tr.anchoredPosition = new Vector2(0f, 68f);

            Text sub = CreateText(root.transform, "Subtitle", subtitleText, 44, TextAnchor.MiddleCenter,
                new Color(0.88f, 0.80f, 0.64f, 0.95f));
            RectTransform sr = sub.rectTransform;
            sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0.5f);
            sr.sizeDelta = new Vector2(900f, 90f);
            sr.anchoredPosition = new Vector2(0f, -88f);

            // 朱红印章
            GameObject introSeal = new GameObject("SealStamp", typeof(RectTransform), typeof(Image));
            RectTransform isr = (RectTransform)introSeal.transform;
            isr.SetParent(root.transform, false);
            isr.anchorMin = isr.anchorMax = new Vector2(0.5f, 0.5f);
            isr.sizeDelta = new Vector2(110f, 110f);
            isr.anchoredPosition = new Vector2(250f, 40f);
            Image isImg = introSeal.GetComponent<Image>();
            isImg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            isImg.type = Image.Type.Sliced;
            isImg.color = new Color(0.70f, 0.12f, 0.10f, 0.95f);
            Text isTxt = CreateText(isr, "SealText", "寻遗", 34, TextAnchor.MiddleCenter, new Color(0.99f, 0.95f, 0.86f));
            Stretch(isTxt.rectTransform, 6f);

            LevelIntro intro = root.AddComponent<LevelIntro>();
            SetRef(intro, "_group", root.GetComponent<CanvasGroup>());
            SetRef(intro, "_title", title);
            SetRef(intro, "_subtitle", sub);
            SetString(intro, "_titleText", titleText);
            SetString(intro, "_subtitleText", subtitleText);
            return intro;
        }

        public static VictoryPanel BuildVictory(Transform canvas, Sprite levelArt, string levelTitle, string verseText,
            int levelNumber, string currentScene, string nextScene, string nextButtonLabel)
        {
            Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            GameObject root = new GameObject("VictoryPanel", typeof(RectTransform), typeof(CanvasGroup));
            RectTransform rect = (RectTransform)root.transform;
            rect.SetParent(canvas, false);
            Stretch(rect);

            GameObject dim = new GameObject("Dim", typeof(RectTransform), typeof(Image));
            RectTransform dimRect = (RectTransform)dim.transform;
            dimRect.SetParent(rect, false);
            Stretch(dimRect);
            dim.GetComponent<Image>().color = new Color(0.04f, 0.03f, 0.03f, 0.82f);

            GameObject card = new GameObject("ScrollCard", typeof(RectTransform), typeof(Image));
            RectTransform cardRect = (RectTransform)card.transform;
            cardRect.SetParent(rect, false);
            cardRect.anchorMin = new Vector2(0.05f, 0.07f);
            cardRect.anchorMax = new Vector2(0.95f, 0.93f);
            cardRect.offsetMin = Vector2.zero;
            cardRect.offsetMax = Vector2.zero;
            Image cardImg = card.GetComponent<Image>();
            cardImg.sprite = uiSprite;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = new Color(0.11f, 0.09f, 0.08f, 0.96f);

            Text header = CreateText(cardRect, "Header", levelTitle + " · 通关礼成", 60,
                TextAnchor.MiddleCenter, new Color(0.96f, 0.84f, 0.52f, 1f));
            Outline headerOutline = header.gameObject.AddComponent<Outline>();
            headerOutline.effectColor = new Color(0.45f, 0.28f, 0.08f, 0.9f);
            headerOutline.effectDistance = new Vector2(2f, -2f);
            RectTransform hdrRect = header.rectTransform;
            hdrRect.anchorMin = new Vector2(0.05f, 0.88f);
            hdrRect.anchorMax = new Vector2(0.95f, 0.97f);
            hdrRect.offsetMin = Vector2.zero;
            hdrRect.offsetMax = Vector2.zero;

            GameObject seal = new GameObject("SealStamp", typeof(RectTransform), typeof(Image));
            RectTransform sealRect = (RectTransform)seal.transform;
            sealRect.SetParent(cardRect, false);
            sealRect.anchorMin = sealRect.anchorMax = new Vector2(0.89f, 0.925f);
            sealRect.sizeDelta = new Vector2(84f, 84f);
            Image sealImg = seal.GetComponent<Image>();
            sealImg.sprite = uiSprite;
            sealImg.type = Image.Type.Sliced;
            sealImg.color = new Color(0.68f, 0.11f, 0.10f, 0.95f);
            Text sealTxt = CreateText(sealRect, "SealText", "寻遗", 28, TextAnchor.MiddleCenter,
                new Color(0.98f, 0.93f, 0.82f));
            Stretch(sealTxt.rectTransform, 4f);

            // 金色边框
            GameObject frame = new GameObject("GoldFrame", typeof(RectTransform), typeof(Image));
            RectTransform frameRect = (RectTransform)frame.transform;
            frameRect.SetParent(cardRect, false);
            Stretch(frameRect, 6f);
            Image frameImg = frame.GetComponent<Image>();
            frameImg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            frameImg.type = Image.Type.Sliced;
            frameImg.color = new Color(0.82f, 0.64f, 0.30f, 0.55f);
            frameRect.SetAsFirstSibling();

            GameObject artBand = new GameObject("ArtBand_50", typeof(RectTransform));
            RectTransform artRect = (RectTransform)artBand.transform;
            artRect.SetParent(cardRect, false);
            artRect.anchorMin = new Vector2(0.05f, 0.44f);
            artRect.anchorMax = new Vector2(0.95f, 0.86f);
            artRect.offsetMin = Vector2.zero;
            artRect.offsetMax = Vector2.zero;

            GameObject art = new GameObject("LevelArt", typeof(RectTransform), typeof(Image));
            RectTransform artImgRect = (RectTransform)art.transform;
            artImgRect.SetParent(artRect, false);
            Stretch(artImgRect, 12f);
            Image artImage = art.GetComponent<Image>();
            artImage.sprite = levelArt;
            artImage.preserveAspect = true;
            artImage.raycastTarget = false;

            GameObject textBand = new GameObject("TextBand_30", typeof(RectTransform));
            RectTransform textRect = (RectTransform)textBand.transform;
            textRect.SetParent(cardRect, false);
            textRect.anchorMin = new Vector2(0.06f, 0.22f);
            textRect.anchorMax = new Vector2(0.94f, 0.43f);
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            Text verse = CreateText(textRect, "Verse", verseText, 40, TextAnchor.MiddleCenter,
                new Color(0.96f, 0.92f, 0.84f));
            Outline verseOutline = verse.gameObject.AddComponent<Outline>();
            verseOutline.effectColor = new Color(0.12f, 0.09f, 0.07f, 0.85f);
            verseOutline.effectDistance = new Vector2(1.5f, -1.5f);
            Stretch(verse.rectTransform, 12f);
            verse.lineSpacing = 1.3f;

            GameObject buttonBand = new GameObject("ButtonBand_20", typeof(RectTransform));
            RectTransform buttonRect = (RectTransform)buttonBand.transform;
            buttonRect.SetParent(cardRect, false);
            buttonRect.anchorMin = new Vector2(0.05f, 0.03f);
            buttonRect.anchorMax = new Vector2(0.95f, 0.21f);
            buttonRect.offsetMin = Vector2.zero;
            buttonRect.offsetMax = Vector2.zero;

            Button btnNext = CreateVictoryButton(buttonRect, "BtnNext", nextButtonLabel,
                new Vector2(0.14f, 0.44f), new Vector2(0.86f, 0.94f), 44, new Color(0.58f, 0.09f, 0.08f, 0.96f));
            Button btnReplay = CreateVictoryButton(buttonRect, "BtnReplay", "重玩本关",
                new Vector2(0.06f, 0.02f), new Vector2(0.47f, 0.38f), 34, new Color(0.24f, 0.20f, 0.17f, 0.92f));
            Button btnMenu = CreateVictoryButton(buttonRect, "BtnMenu", "返回主菜单",
                new Vector2(0.53f, 0.02f), new Vector2(0.94f, 0.38f), 34, new Color(0.24f, 0.20f, 0.17f, 0.92f));

            VictoryPanel panel = root.AddComponent<VictoryPanel>();
            SetRef(panel, "_group", root.GetComponent<CanvasGroup>());
            SetRef(panel, "_cardRoot", cardRect);
            SetInt(panel, "_levelNumber", levelNumber);
            SetString(panel, "_currentSceneName", currentScene);
            SetString(panel, "_nextSceneName", nextScene);
            SetString(panel, "_menuSceneName", "SampleScene");

            UnityEventTools.AddPersistentListener(btnNext.onClick, panel.OnNextLevel);
            UnityEventTools.AddPersistentListener(btnReplay.onClick, panel.OnReplayLevel);
            UnityEventTools.AddPersistentListener(btnMenu.onClick, panel.OnReturnMenu);

            root.SetActive(false);
            return panel;
        }

        private static Button CreateVictoryButton(Transform parent, string name, string label,
            Vector2 aMin, Vector2 aMax, int fontSize, Color bgColor)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(MenuButtonJuice));
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = aMin;
            rect.anchorMax = aMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image img = go.GetComponent<Image>();
            img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            Text txt = CreateText(rect, "Label", label, fontSize, TextAnchor.MiddleCenter,
                new Color(0.98f, 0.95f, 0.88f));
            Stretch(txt.rectTransform, 6f);
            return btn;
        }

        public static void BuildBrightnessOverlay(Transform canvas)
        {
            GameObject go = new GameObject("BrightnessOverlay", typeof(RectTransform), typeof(Image), typeof(BrightnessApplier));
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(canvas, false);
            Stretch(rect);
            rect.SetAsLastSibling();

            Image image = go.GetComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0f);
            image.raycastTarget = false;
            SetRef(go.GetComponent<BrightnessApplier>(), "_overlay", image);
        }

        // ---------------------------------------------------------------- 构建期校验

        /// <summary>用角色真实胶囊沿每段路采样，报告任何体积重叠（穿模）。调用前请把机关置于「可通行」姿态。</summary>
        public static int ValidateLevel(CharacterWalker walker, Transform[] nodes, int[] gates, string levelName)
        {
            if (walker == null || nodes == null || nodes.Length < 2) return 0;

            Physics.SyncTransforms();

            int violations = 0;
            for (int i = 0; i < nodes.Length - 1; i++)
            {
                if (nodes[i] == null || nodes[i + 1] == null) continue;

                Vector3 a = nodes[i].position;
                Vector3 b = nodes[i + 1].position;
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 0.5f));
                for (int s = 0; s <= steps; s++)
                {
                    Vector3 p = Vector3.Lerp(a, b, s / (float)steps);
                    if (walker.IsClear(p, out Collider blocker))
                        continue;

                    violations++;
                    if (violations <= 8)
                        Debug.LogError("[Validate] " + levelName + " 段 " + i + " 采样点 " + p.ToString("F1")
                            + " 与 " + (blocker != null ? blocker.name : "?") + " 体积重叠（穿模）");
                }
            }

            Debug.Log("[Validate] " + levelName + " 步行路径体检：采样段 " + (nodes.Length - 1)
                + "，穿模违规 " + violations + " 处。");
            return violations;
        }

        // ---------------------------------------------------------------- 资源 / 工具

        public static Sprite GenerateChineseEmblemSprite(string fileName, Color skyTop, Color skyBottom,
            Color mountainFar, Color mountainNear, Color accentColor, Color sunColor, int styleVariant)
        {
            string assetPath = ArtFolder + "/" + fileName;
            const int w = 384;
            const int h = 384;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    Color c = Color.Lerp(skyBottom, skyTop, ny);

                    float grain = (Mathf.Sin(x * 0.37f + y * 0.19f) * Mathf.Cos(y * 0.29f - x * 0.11f)) * 0.015f;
                    c.r += grain; c.g += grain; c.b += grain;

                    float sx = styleVariant == 1 ? 0.68f : 0.50f;
                    float sy = 0.72f;
                    float distSun = Vector2.Distance(new Vector2(nx, ny), new Vector2(sx, sy));
                    if (distSun < 0.145f)
                        c = Color.Lerp(sunColor, c, Mathf.SmoothStep(0.115f, 0.145f, distSun));

                    float ridgeFar = 0.34f + 0.11f * Mathf.Sin(nx * 5.2f + styleVariant * 1.4f) + 0.05f * Mathf.Cos(nx * 11.3f);
                    if (ny < ridgeFar)
                        c = Color.Lerp(mountainFar, c, Mathf.SmoothStep(ridgeFar - 0.02f, ridgeFar, ny));

                    float ridgeNear = 0.22f + 0.06f * Mathf.Sin(nx * 7.5f + 2.1f + styleVariant) + 0.03f * Mathf.Sin(nx * 16f);
                    if (ny < ridgeNear) c = mountainNear;

                    float dx = Mathf.Abs(nx - 0.5f);
                    bool inArch;
                    if (styleVariant == 1)
                    {
                        bool roofTop = ny >= 0.48f && ny <= 0.57f && dx <= (0.59f - ny) * 1.8f;
                        bool roofMid = ny >= 0.40f && ny <= 0.48f && dx <= (0.51f - ny) * 2.2f;
                        bool pillar = ny >= 0.20f && ny <= 0.41f && (Mathf.Abs(dx - 0.09f) < 0.016f || Mathf.Abs(dx - 0.02f) < 0.012f);
                        bool bridge = ny >= 0.14f && ny <= 0.19f && dx <= 0.32f;
                        inArch = roofTop || roofMid || pillar || bridge;
                    }
                    else if (styleVariant == 2)
                    {
                        bool cliff = ny >= 0.14f && ny <= 0.62f && dx <= 0.28f && dx >= 0.15f;
                        bool eave1 = ny >= 0.52f && ny <= 0.59f && dx <= (0.61f - ny) * 1.5f;
                        bool eave2 = ny >= 0.42f && ny <= 0.49f && dx <= (0.51f - ny) * 1.9f;
                        bool eave3 = ny >= 0.32f && ny <= 0.39f && dx <= (0.41f - ny) * 2.2f;
                        bool towerBody = ny >= 0.16f && ny <= 0.52f && dx <= 0.095f;
                        inArch = cliff || eave1 || eave2 || eave3 || towerBody;
                    }
                    else
                    {
                        bool roofTop = ny >= 0.47f && ny <= 0.58f && dx <= 0.06f + (0.58f - ny) * 1.6f;
                        bool roofLow = ny >= 0.37f && ny <= 0.46f && dx <= 0.12f + (0.46f - ny) * 1.8f;
                        bool hall = ny >= 0.25f && ny <= 0.38f && dx <= 0.22f;
                        bool terrace = ny >= 0.15f && ny <= 0.25f && dx <= 0.34f;
                        inArch = roofTop || roofLow || hall || terrace;
                    }

                    if (inArch) c = Color.Lerp(accentColor, mountainNear, 0.25f);

                    bool outerFrame = x < 14 || x >= w - 14 || y < 14 || y >= h - 14;
                    bool innerFrame = (x >= 22 && x < 26 && y >= 22 && y < h - 22)
                                   || (x >= w - 26 && x < w - 22 && y >= 22 && y < h - 22)
                                   || (y >= 22 && y < 26 && x >= 22 && x < w - 22)
                                   || (y >= h - 26 && y < h - 22 && x >= 22 && x < w - 22);
                    if (outerFrame) c = new Color(0.18f, 0.14f, 0.11f, 1f);
                    else if (innerFrame) c = new Color(0.84f, 0.67f, 0.34f, 1f);

                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        public static void RegisterAllScenesInBuildSettings()
        {
            string[] candidates = { SampleScenePath, Level1ScenePath, Level2ScenePath, Level3ScenePath, Level4ScenePath };
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
            foreach (string path in candidates)
                if (File.Exists(path)) scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        public static Text CreateText(Transform parent, string name, string content, int size,
            TextAnchor anchor, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);

            Text text = go.GetComponent<Text>();
            Font cjk = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            text.font = cjk != null ? cjk : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = content;
            text.fontSize = Mathf.RoundToInt(size * 1.30f);   // 行楷笔画细，整体放大 30%
            text.alignment = anchor;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
            return text;
        }

        public static void Stretch(RectTransform rect, float padding = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
            rect.pivot = new Vector2(0.5f, 0.5f);
        }

        public static void AddBoxCollidersToChildren(Transform root, string[] onlyNames = null)
        {
            foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (onlyNames != null && System.Array.IndexOf(onlyNames, mr.name) < 0) continue;
                if (mr.GetComponent<Collider>() == null) mr.gameObject.AddComponent<BoxCollider>();
            }
        }

        public static void SetRef(Object target, string fieldName, Object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(fieldName);
            if (p == null) { Debug.LogError("[LevelBuilderCommon] 字段不存在：" + fieldName); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetRefArray(Object target, string fieldName, Object[] values)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(fieldName);
            if (p == null) { Debug.LogError("[LevelBuilderCommon] 字段不存在：" + fieldName); return; }
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetIntArray(Object target, string fieldName, int[] values)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(fieldName);
            if (p == null) { Debug.LogError("[LevelBuilderCommon] 字段不存在：" + fieldName); return; }
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                p.GetArrayElementAtIndex(i).intValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetStringArray(Object target, string fieldName, string[] values)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(fieldName);
            if (p == null) { Debug.LogError("[LevelBuilderCommon] 字段不存在：" + fieldName); return; }
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                p.GetArrayElementAtIndex(i).stringValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetFloat(Object target, string fieldName, float value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(fieldName);
            if (p == null) { Debug.LogError("[LevelBuilderCommon] 字段不存在：" + fieldName); return; }
            p.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetInt(Object target, string fieldName, int value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(fieldName);
            if (p == null) { Debug.LogError("[LevelBuilderCommon] 字段不存在：" + fieldName); return; }
            p.intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetString(Object target, string fieldName, string value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(fieldName);
            if (p == null) { Debug.LogError("[LevelBuilderCommon] 字段不存在：" + fieldName); return; }
            p.stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetColor(Object target, string fieldName, Color value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(fieldName);
            if (p == null) { Debug.LogError("[LevelBuilderCommon] 字段不存在：" + fieldName); return; }
            p.colorValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetBool(Object target, string fieldName, bool value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(fieldName);
            if (p == null) { Debug.LogError("[LevelBuilderCommon] 字段不存在：" + fieldName); return; }
            p.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

