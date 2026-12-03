using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Xunyi.Level;

namespace Xunyi.EditorTools
{
    /// <summary>
    /// 第二关：苏州沧浪亭 · 江南水墨园林（教学延伸关，引入新机制①「折纸展开桥」）
    /// 机关：4 个 / 主路径 1 条
    ///   0 旋转九曲朱栏桥 → 1 折纸展开桥（新机制，必须展开才能通过）→ 2 旋转翠竹花桥 → 3 旋转画舫登亭斜廊
    /// </summary>
    public static class Level2Builder
    {
        private const string ScenePath = LevelBuilderCommon.Level2ScenePath;
        private const string MatSubFolder = "Level2";
        private const float CharacterHeight = 4.0f;

        [MenuItem("Tools/寻遗/构建第二关（苏州沧浪亭）")]
        public static void Build() => BuildInternal();

        public static void BuildInternal()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("[Level2Builder] 请先停止运行。"); return; }

            LevelBuilderCommon.EnsureBaseFolders(MatSubFolder);

            Material matWater = LevelBuilderCommon.GetMaterial(MatSubFolder, "水碧荷塘", "#6CA3A0", 0.40f);
            Material matWall = LevelBuilderCommon.GetMaterial(MatSubFolder, "粉墙月白", "#F0F2EC", 0.08f);
            Material matTile = LevelBuilderCommon.GetMaterial(MatSubFolder, "黛瓦青灰", "#2D3C46", 0.16f);
            Material matStone = LevelBuilderCommon.GetMaterial(MatSubFolder, "青石铺面", "#C7CEC5", 0.10f);
            Material matWood = LevelBuilderCommon.GetMaterial(MatSubFolder, "栗棕木构", "#7E4B35", 0.14f);
            Material matBamboo = LevelBuilderCommon.GetMaterial(MatSubFolder, "翠竹荷绿", "#437C61", 0.12f);
            Material matLotus = LevelBuilderCommon.GetMaterial(MatSubFolder, "荷花浅粉", "#E78E9D", 0.16f);
            Material matGold = LevelBuilderCommon.GetMaterial(MatSubFolder, "鎏金点缀", "#DFAF52", 0.40f);
            Material matRobe = LevelBuilderCommon.GetMaterial(MatSubFolder, "行者素白", "#F7F6F0", 0.10f);
            Material matCloud = LevelBuilderCommon.GetMaterial(MatSubFolder, "江南烟云", "#F4F8F5", 0.04f);
            Material matHat = LevelBuilderCommon.GetMaterial(MatSubFolder, "竹笠青褐", "#B99A6B", 0.10f);

            Sprite levelArt = LevelBuilderCommon.GenerateChineseEmblemSprite("Level2_Art.png",
                new Color(0.80f, 0.90f, 0.89f), new Color(0.95f, 0.97f, 0.94f),
                new Color(0.50f, 0.67f, 0.65f), new Color(0.22f, 0.36f, 0.38f),
                new Color(0.76f, 0.36f, 0.38f), new Color(0.98f, 0.95f, 0.84f), 1);

            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            LevelBuilderCommon.CreateLighting(
                new Color(0.86f, 0.93f, 0.92f), new Color(0.68f, 0.78f, 0.76f), new Color(0.34f, 0.44f, 0.43f),
                new Color(1.0f, 0.97f, 0.91f), 1.18f, new Vector3(44f, -38f, 0f),
                new Color(0.72f, 0.90f, 0.88f), 0.38f);

            GameObject root = new GameObject("Level2_Root");

            Canvas canvas = LevelBuilderCommon.BuildCanvas();
            CompanionDialoguePanel dialoguePanel = LevelBuilderCommon.BuildCompanionDialogue(canvas.transform);

            LevelBuilderCommon.Box(root.transform, "WaterPool", new Vector3(0f, -0.6f, 0f), new Vector3(190f, 1.2f, 190f), matWater);
            BuildPondDecor(root.transform, matBamboo, matLotus, matStone, matWall, matTile, matCloud);

            // 固定园林平台（顶面 = 中心 y + 0.4）；旋转桥枢轴两侧平台近边距枢轴 ≥ 5.6
            BuildPlatform(root.transform, "Platform_Start", new Vector3(-17f, 2.5f, -13f), new Vector3(6.8f, 0.8f, 5.4f), matStone, matTile, matWall);
            BuildGateArch(root.transform, "StartArch", new Vector3(-19.5f, 2.9f, -13f), matWall, matTile);
            BuildPlatform(root.transform, "Platform_WestLanding", new Vector3(-10.6f, 2.5f, -13f), new Vector3(6.0f, 0.8f, 5.0f), matStone, matTile, matWall);
            BuildPlatform(root.transform, "Platform_EastLanding", new Vector3(6.9f, 2.5f, -13f), new Vector3(6.4f, 0.8f, 5.0f), matStone, matTile, matWall);
            BuildPlatform(root.transform, "Platform_MoonIsle", new Vector3(7f, 2.5f, 0f), new Vector3(6.0f, 0.8f, 5.4f), matStone, matTile, matWall);
            BuildGateArch(root.transform, "MoonIsleArch", new Vector3(4.6f, 2.9f, 0f), matWall, matTile);

            BuildPlatform(root.transform, "Platform_UpperSouth", new Vector3(7f, 7.06f, 19.0f), new Vector3(5.4f, 0.8f, 5.0f), matStone, matTile, matWall);
            BuildScreenWall(root.transform, "EastFlowerWall", new Vector3(10.4f, 8.6f, 18.4f), matWall, matTile, matWood);
            BuildPlatform(root.transform, "Platform_UpperGarden", new Vector3(7f, 7.06f, 30.1f), new Vector3(6.0f, 0.8f, 4.6f), matStone, matTile, matWall);
            BuildPlatform(root.transform, "Platform_NorthLanding", new Vector3(7f, 7.06f, 46.8f), new Vector3(5.4f, 0.8f, 5.4f), matStone, matTile, matWall);
            BuildPlatform(root.transform, "Platform_PavilionTerrace", new Vector3(7f, 7.06f, 60.6f), new Vector3(7.0f, 0.8f, 6.0f), matStone, matTile, matWall);

            BuildPavilion(root.transform, new Vector3(7f, 11.56f, 71.1f), matStone, matWood, matTile, matWall, matGold);
            // —— 追加段：亭北「横移桥 + 旋转方台」两机关 ——
            BuildPlatform(root.transform, "Platform_SkyTerrace", new Vector3(7f, 11.56f, 85.5f), new Vector3(6.0f, 0.8f, 6.0f), matStone, matTile, matWall);
            BuildPlatform(root.transform, "Platform_Summit", new Vector3(18f, 11.56f, 85.5f), new Vector3(6.0f, 0.8f, 6.0f), matStone, matTile, matWall);
            LevelBuilderCommon.BuildGoalShrine(root.transform, new Vector3(18f, 11.98f, 85.5f), 1.15f, matGold, matLotus);

            // ---------------- 机关（6 个，全部水平，无升降） ----------------
            PuzzleMechanism[] mechs = new PuzzleMechanism[8];
            PathLinkIndicator[] indicators = new PathLinkIndicator[8];

            mechs[0] = LevelBuilderCommon.BuildSwingBridge(root.transform, "Mech0_ZigzagBridge", new Vector3(-2f, 2.5f, -13f),
                5.2f, 3.4f, 90f, 0f, matWood, matTile, matGold, out Transform[] b0);
            indicators[0] = LevelBuilderCommon.BuildLotusIndicator(root.transform, "GateIndicator_1",
                new Vector3(-10.6f, 2.98f, -10.4f), 1.35f, matTile, matGold);

            mechs[1] = LevelBuilderCommon.BuildShuttleRaft(root.transform, "Mech1_Boatman",
                new Vector3(7f, 2.72f, -10.5f), new Vector3(7f, 2.72f, -2.5f),
                matWood, matBamboo, matGold, out Transform raftNode, new[] { 0 });
            indicators[1] = LevelBuilderCommon.BuildLotusIndicator(root.transform, "GateIndicator_2",
                new Vector3(9.6f, 2.98f, -14.4f), 1.35f, matTile, matGold);

            mechs[2] = LevelBuilderCommon.BuildOrigamiBridge(root.transform, "Mech2_OrigamiBridge",
                new Vector3(7f, 2.82f, 2.7f), -90f, 5, 2.3f, 3.3f, matWood, matBamboo, matGold,
                out Transform[] origamiNodes, startUnfolded: false);
            indicators[2] = LevelBuilderCommon.BuildLotusIndicator(root.transform, "GateIndicator_3",
                new Vector3(4.6f, 2.98f, 1.4f), 1.35f, matTile, matGold);

            // 3 立面旋转悬臂：垂下断路，轻点放平架通上层花园
            Transform[] armNodes;
            // 注意：悬臂本地 +X 指向 yaw 方向；+90° 会让臂朝 −Z（背对花园），必须 −90°
            mechs[3] = LevelBuilderCommon.BuildVerticalArm(root.transform, "Mech3_SwingArm",
                new Vector3(7f, 7.11f, 21.6f), -90f, 7.2f, 2.6f, matWood, matBamboo, matGold, out armNodes, twoStateToggle: true);
            indicators[3] = LevelBuilderCommon.BuildLotusIndicator(root.transform, "GateIndicator_4",
                new Vector3(9.4f, 7.54f, 19.4f), 1.35f, matTile, matGold);

            mechs[4] = LevelBuilderCommon.BuildSwingBridge(root.transform, "Mech4_BambooBridge", new Vector3(7f, 7.06f, 38.4f),
                5.2f, 3.4f, 0f, 90f, matBamboo, matWood, matGold, out Transform[] b2);
            indicators[4] = LevelBuilderCommon.BuildLotusIndicator(root.transform, "GateIndicator_5",
                new Vector3(9.5f, 7.54f, 29.4f), 1.35f, matTile, matGold);

            // 5 旋转圆台：石磨盘转到位，臂尖搭上亭台（纪念碑谷式转盘）
            // 5 旋转亭桥：桥架在北岸与亭台之间，转过来才搭上两岸
            //    注意：必须赋给 mechs[5]，否则该段门控拿到 null 会永远不放行
            Transform[] swingNodes;
            mechs[5] = LevelBuilderCommon.BuildSwingBridge(root.transform, "Mech5_PavilionBridge", new Vector3(7f, 7.06f, 53.55f),
                3.2f, 3.2f, 0f, 90f, matStone, matWood, matGold, out swingNodes);
            Transform swingEndA = LevelBuilderCommon.MakeNode(swingNodes[0].parent, "P_EndA", new Vector3(-3.2f, 0.46f, 0f), local: true);
            Transform swingEndB = LevelBuilderCommon.MakeNode(swingNodes[0].parent, "P_EndB", new Vector3(3.2f, 0.46f, 0f), local: true);
            Transform[] turntable = { swingEndA, swingEndB };

            // 6 亭北横移桥：亭与天空台之间
            Transform[] skySwing;
            mechs[6] = LevelBuilderCommon.BuildSwingBridge(root.transform, "Mech6_SkyBridge", new Vector3(7f, 11.56f, 78.3f),
                1.8f, 3.2f, 0f, 90f, matStone, matWood, matGold, out skySwing);

            // 7 旋转方台：天空台上的横臂，转正才通峰顶
            Transform[] rotaryNodes;
            mechs[7] = LevelBuilderCommon.BuildRotaryBar(root.transform, "Mech7_RotaryBar", new Vector3(7f, 11.58f, 85.5f),
                8.2f, matWood, matTile, matGold, out rotaryNodes);
            indicators[5] = LevelBuilderCommon.BuildLotusIndicator(root.transform, "GateIndicator_6",
                new Vector3(4.4f, 7.54f, 46.2f), 1.35f, matTile, matGold);
            indicators[6] = LevelBuilderCommon.BuildLotusIndicator(root.transform, "GateIndicator_7",
                new Vector3(9.4f, 12.15f, 82.6f), 1.35f, matTile, matGold);
            indicators[7] = LevelBuilderCommon.BuildLotusIndicator(root.transform, "GateIndicator_8",
                new Vector3(12.2f, 12.15f, 88.2f), 1.35f, matTile, matGold);

            // ---------------- 路径 ----------------
            List<Transform> nodes = new List<Transform>();
            List<int> gates = new List<int>();
            List<int> chans = new List<int>();

            void AddT(Transform t, int gate = -1, int ch = 0)
            {
                nodes.Add(t);
                gates.Add(gate);
                chans.Add(ch);
            }

            void Add(string n, Vector3 p, int gate = -1, int ch = 0)
            {
                nodes.Add(LevelBuilderCommon.MakeNode(root.transform, n, p));
                gates.Add(gate);
                chans.Add(ch);
            }

            Add("N0_Start", new Vector3(-18f, 2.9f, -13f));
            Add("N1_WestLanding", new Vector3(-10.6f, 2.9f, -13f));
            Add("N2_WestThreshold", new Vector3(-8.2f, 2.9f, -13f), 0);
            for (int i = 0; i < b0.Length; i++) AddT(b0[i], 0);
            Add("N8_EastLanding", new Vector3(7f, 2.9f, -13f), 1);
            int raftCallNodeIndex = nodes.Count - 1;   // 站在东台呼船
            AddT(raftNode, 1, 0);
            AddT(raftNode, 1, 1);
            Add("N11_MoonIsle", new Vector3(7f, 2.9f, -1.2f), 2);
            for (int i = 0; i < origamiNodes.Length; i++) AddT(origamiNodes[i], 2);

            LevelBuilderCommon.BuildStairs(root.transform, "Stair_East", new Vector3(7f, 2.94f, 14.2f),
                new Vector3(7f, 7.46f, 17.7f), 3.4f, matStone, matTile, 8, out Transform[] stairNodes);
            for (int i = 1; i < stairNodes.Length; i++) Add("N17_Stair" + i, stairNodes[i].position);

            Add("N26_UpperSouth", new Vector3(7f, 7.46f, 19.5f), 3);
            AddT(armNodes[0], 3);
            AddT(armNodes[1], 3);
            Add("N30_Garden", new Vector3(7f, 7.46f, 30.0f));
            Add("N31_SouthThreshold", new Vector3(7f, 7.46f, 32.6f), 4);
            for (int i = 0; i < b2.Length; i++) AddT(b2[i], 4);
            Add("N37_NorthLanding", new Vector3(7f, 7.46f, 45.9f), 5, 0);
            AddT(turntable[0], 5, 0);
            AddT(turntable[1], 5, 0);
            Add("N40_PavilionTerrace", new Vector3(7f, 7.46f, 60.6f));

            LevelBuilderCommon.BuildStairs(root.transform, "Stair_Pavilion", new Vector3(7f, 7.46f, 63.8f),
                new Vector3(7f, 11.98f, 67.0f), 3.6f, matStone, matTile, 9, out Transform[] pavStairs);
            for (int i = 1; i < pavStairs.Length; i++) Add("N41_PavStair" + i, pavStairs[i].position);

            Add("N50_Pavilion", new Vector3(7f, 11.985f, 68.8f), 6);
            for (int i = 0; i < skySwing.Length; i++) AddT(skySwing[i], 6);
            Add("N53_SkyTerrace", new Vector3(7f, 11.985f, 85.5f), 7);
            for (int i = 0; i < rotaryNodes.Length; i++) AddT(rotaryNodes[i], 7);
            Add("N56_Summit", new Vector3(18f, 11.985f, 85.5f));

            // 摆渡船的「呼船点」必须是登船前那一格；写死 0（起点）会导致船停在远岸、门永远不开
            LevelBuilderCommon.SetIntArray(mechs[1], "_callNodeIndices", new[] { raftCallNodeIndex });

            // ---------------- 角色 ----------------
            GameObject player = LevelBuilderCommon.BuildTraveler(root.transform, new Vector3(-18f, 2.9f, -13f),
                CharacterHeight, matRobe, matBamboo, matHat, out float bodyRadius, out float bodyHeight);
            CharacterWalker walker = player.AddComponent<CharacterWalker>();
            walker.ConfigureBody(bodyRadius, bodyHeight, bodyRadius * 0.5f);
            LevelBuilderCommon.SetFloat(walker, "_speed", 15f);

            // 遗灵伴侣（纸鹤）+ 秦腔残页 ×3 + 氛围粒子
            LevelBuilderCommon.BuildCompanion(root.transform, player.transform, 1, matRobe, matBamboo, matGold,
                new Vector3(-18f, 2.9f, -13f), dialoguePanel, new[]
                {
                    "我从画舫的窗棂里飞出来——船夫说，这水磨调子里，藏着北边的乱弹。",
                    "浮石只有在对准月洞门时才连成路，别急着跳。",
                    "亭子里有人在等第二腔，跟我走。",
                }, "遗灵·鹤");
            LevelBuilderCommon.BuildVersePage(root.transform, new Vector3(-16.5f, 2.9f, -15.5f), matRobe, matLotus);
            LevelBuilderCommon.BuildVersePage(root.transform, new Vector3(4.6f, 2.9f, -1.5f), matRobe, matGold);
            LevelBuilderCommon.BuildVersePage(root.transform, new Vector3(9.6f, 7.46f, 31.6f), matRobe, matGold);
            LevelBuilderCommon.BuildAmbientParticles(root.transform, "FX_Fireflies", new Vector3(0f, 3f, 24f),
                new Color(1.0f, 0.92f, 0.45f), new Color(0.75f, 1.0f, 0.55f), new Vector3(40f, 6f, 80f), 40, 0.35f, 0.3f, 0.6f, 6f);
            LevelBuilderCommon.BuildAmbientParticles(root.transform, "FX_Willow", new Vector3(0f, 12f, 26f),
                new Color(0.96f, 0.97f, 0.93f), new Color(0.85f, 0.92f, 0.85f), new Vector3(46f, 16f, 90f), 60, 0.5f, -0.35f, 0.4f, 8f);

            // ---------------- 相机 ----------------
            Bounds b = new Bounds(new Vector3(1f, 7f, 36f), new Vector3(52f, 34f, 118f));
            Camera cam = LevelBuilderCommon.BuildOrthoCamera(root.transform, b,
                new Color(0.75f, 0.87f, 0.87f), new Color(0.89f, 0.94f, 0.92f), new Color(0.95f, 0.96f, 0.92f),
                new Color(0.45f, 0.62f, 0.61f), new Color(0.99f, 0.97f, 0.88f),
                "Level2", 28f, 45f, 260f, 0.92f, player.transform, 0.87f);

            cam.GetComponent<CameraOrbit>().SetViewHeight(26.0f);

            LevelBuilderCommon.CreateAudioManager();

            GameObject directorGo = new GameObject("Level2_Director");
            directorGo.transform.SetParent(root.transform, false);
            Level1Director director = directorGo.AddComponent<Level1Director>();

            InkPaintingToggle ink = LevelBuilderCommon.BuildInkToggle(root.transform, LevelBuilderCommon.InkStyle.DanMo());

            LevelBuilderCommon.BuildLevelHud(canvas.transform, director, ink, "苏州沧浪亭",
                "轻点机关转动展开 · 点悬臂放下 · 点遗灵可对话提示 · 点残页拾取戏文",
                out Text progressText, out Text statusText);
            LevelIntro intro = LevelBuilderCommon.BuildIntro(canvas.transform, "苏州沧浪亭", "第二折 · 水磨遇乱弹");
            VictoryPanel victory = LevelBuilderCommon.BuildVictory(canvas.transform, levelArt, "苏州沧浪亭",
                "姑苏水磨千回转，一曲乱弹破晓烟。寻遗人收得秦声第二腔，江南烟雨皆成弦。",
                2, "Level2", "Level3", "前往第三关 · 敦煌莫高窟");
            LevelBuilderCommon.BuildBrightnessOverlay(canvas.transform);
            LevelBuilderCommon.CreatePostFX(root.transform);
            LevelBuilderCommon.SetEmissive(matGold, new Color(1f, 0.72f, 0.25f), 1.7f);

            CollectibleVerse.BindHud(LevelBuilderCommon.BuildVerseCounter(canvas.transform), 3);
            CollectibleVerse.ResetCount();
            LevelBuilderCommon.SetRef(director, "_verseSlip", LevelBuilderCommon.BuildVerseSlip(canvas.transform));

            Object[] mechRefs = new Object[mechs.Length];
            for (int i = 0; i < mechs.Length; i++) mechRefs[i] = mechs[i];

            int wallIssues = LevelBuilderCommon.ValidatePathWalls(root.transform, nodes.ToArray(), "第二关");
            if (wallIssues > 0) Debug.LogError("[PathWalls] 第二关 构建期发现 " + wallIssues + " 处穿墙/悬空，请按日志修正节点。");

            LevelBuilderCommon.SetRef(director, "_walker", walker);
            LevelBuilderCommon.SetRefArray(director, "_nodes", nodes.ToArray());
            LevelBuilderCommon.SetRefArray(director, "_mechanisms", mechRefs);
            LevelBuilderCommon.SetRefArray(director, "_gateIndicators", indicators);
            LevelBuilderCommon.SetRef(director, "_statusText", statusText);
            LevelBuilderCommon.SetRef(director, "_progressText", progressText);
            LevelBuilderCommon.SetRef(director, "_cameraOrbit", cam.GetComponent<CameraOrbit>());
            LevelBuilderCommon.SetRef(director, "_intro", intro);
            LevelBuilderCommon.SetRef(director, "_victory", victory);
            LevelBuilderCommon.SetString(director, "_levelDisplayName", "苏州沧浪亭");
            LevelBuilderCommon.SetIntArray(director, "_segmentGate", gates.ToArray());
            LevelBuilderCommon.SetIntArray(director, "_segmentChannel", chans.ToArray());
            LevelBuilderCommon.SetBool(director, "_useClearanceCheck", false);
            LevelBuilderCommon.SetStringArray(director, "_storyLines", new[]
            {
                "第二折 · 昆曲水磨调正柔，忽闻西北一声乱弹，是秦腔的余音落进了沧浪亭。",
                "画舫船夫说：这曲子是北边来的，唱的人一天比一天少。",
                "湖心岛的纸鹤忽然展翅——它也想听完整的一腔。",
            });

            int violations = LevelBuilderCommon.ValidateLevel(walker, nodes.ToArray(), gates.ToArray(), "第二关");
            if (violations > 0) Debug.LogError("[Level2Builder] 构建期体检发现 " + violations + " 处节点/净空问题。");

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            LevelBuilderCommon.RegisterAllScenesInBuildSettings();
            SweepValidator.Run();

            Debug.Log("[Level2Builder] 第二关「苏州沧浪亭」构建完成：6 机关（画舫摆渡/借景门/升降荷台），节点 " + nodes.Count);
        }

        private static void BuildPlatform(Transform parent, string name, Vector3 pos, Vector3 size,
            Material stone, Material tile, Material wall)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            LevelBuilderCommon.Box(go.transform, "Deck", Vector3.zero, size, stone, local: true).AddComponent<BoxCollider>();
            LevelBuilderCommon.Box(go.transform, "Trim", new Vector3(0f, -size.y * 0.56f, 0f),
                new Vector3(size.x + 0.4f, 0.32f, size.z + 0.4f), tile, local: true);
            LevelBuilderCommon.Box(go.transform, "Base", new Vector3(0f, -pos.y * 0.5f - 0.4f, 0f),
                new Vector3(Mathf.Min(size.x * 0.62f, 3.8f), pos.y, Mathf.Min(size.z * 0.62f, 3.8f)), wall, local: true);
        }

        private static void BuildGateArch(Transform parent, string name, Vector3 basePos, Material wall, Material tile)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = basePos;

            LevelBuilderCommon.Box(go.transform, "PillarL", new Vector3(0f, 3.0f, -2.5f), new Vector3(1.1f, 6.0f, 1.2f), wall, local: true);
            LevelBuilderCommon.Box(go.transform, "PillarR", new Vector3(0f, 3.0f, 2.5f), new Vector3(1.1f, 6.0f, 1.2f), wall, local: true);
            LevelBuilderCommon.Box(go.transform, "Lintel", new Vector3(0f, 6.1f, 0f), new Vector3(1.5f, 0.95f, 6.6f), wall, local: true);
            LevelBuilderCommon.Box(go.transform, "Roof", new Vector3(0f, 6.85f, 0f), new Vector3(2.4f, 0.62f, 7.6f), tile, local: true);
        }

        private static void BuildScreenWall(Transform parent, string name, Vector3 pos, Material wall, Material tile, Material wood)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            LevelBuilderCommon.Box(go.transform, "WallBody", Vector3.zero, new Vector3(0.85f, 4.9f, 6.8f), wall, local: true);
            LevelBuilderCommon.Box(go.transform, "Frame", new Vector3(-0.44f, 0.25f, 0f), new Vector3(0.18f, 2.5f, 2.5f), wood, local: true);
            LevelBuilderCommon.Box(go.transform, "Coping", new Vector3(0f, 2.68f, 0f), new Vector3(1.75f, 0.56f, 7.6f), tile, local: true);
        }

        private static void BuildPavilion(Transform parent, Vector3 deckCenter,
            Material stone, Material wood, Material tile, Material wall, Material gold)
        {
            GameObject go = new GameObject("Canglang_Pavilion");
            go.transform.SetParent(parent, false);
            go.transform.position = deckCenter;

            LevelBuilderCommon.Box(go.transform, "RockBase", new Vector3(0f, -deckCenter.y * 0.5f - 0.3f, 0f), new Vector3(9.2f, deckCenter.y, 9.2f), wall, local: true);
            LevelBuilderCommon.Box(go.transform, "PavilionDeck", Vector3.zero, new Vector3(10.2f, 0.85f, 10.2f), stone, local: true);

            float p = 3.9f;
            Vector3[] cols = { new Vector3(p, 3.6f, p), new Vector3(-p, 3.6f, p), new Vector3(p, 3.6f, -p), new Vector3(-p, 3.6f, -p) };
            for (int i = 0; i < cols.Length; i++)
                LevelBuilderCommon.Cylinder(go.transform, "Column_" + i, cols[i], 0.72f, 6.8f, wood, local: true);

            LevelBuilderCommon.Box(go.transform, "EaveLower", new Vector3(0f, 7.3f, 0f), new Vector3(13.0f, 0.88f, 13.0f), tile, local: true);
            LevelBuilderCommon.Box(go.transform, "UpperBody", new Vector3(0f, 8.8f, 0f), new Vector3(7.6f, 2.4f, 7.6f), wall, local: true);
            LevelBuilderCommon.Box(go.transform, "EaveUpper", new Vector3(0f, 10.4f, 0f), new Vector3(9.8f, 0.88f, 9.8f), tile, local: true);
            LevelBuilderCommon.Box(go.transform, "RidgeCap", new Vector3(0f, 11.4f, 0f), new Vector3(4.9f, 1.25f, 4.9f), tile, local: true);
            LevelBuilderCommon.Sphere(go.transform, "Finial", new Vector3(0f, 12.8f, 0f), 1.35f, gold, local: true);
        }

        private static void BuildPondDecor(Transform parent, Material bamboo, Material lotus, Material stone,
            Material wall, Material tile, Material cloud)
        {
            GameObject decor = new GameObject("Pond_Decor");
            decor.transform.SetParent(parent, false);

            Vector3[] pads =
            {
                new Vector3(-16f, 0.1f, -6f), new Vector3(-12f, 0.1f, 5f), new Vector3(-19f, 0.1f, 14f),
                new Vector3(6f, 0.1f, -8f), new Vector3(24f, 0.1f, -5f), new Vector3(-5f, 0.1f, -26f),
                new Vector3(13f, 0.1f, 28f), new Vector3(-24f, 0.1f, 3f)
            };
            for (int i = 0; i < pads.Length; i++)
            {
                GameObject pad = LevelBuilderCommon.Cylinder(decor.transform, "LotusPad_" + i, pads[i], 3.4f + (i % 3) * 0.8f, 0.16f, bamboo);
                pad.AddComponent<AmbientFloat>().Configure(new Vector3(0f, 0.08f, 0f), 1.3f, new Vector3(0f, 6f, 0f), i * 0.9f);
                if (i % 2 == 0) LevelBuilderCommon.Sphere(pad.transform, "Flower_" + i, new Vector3(0f, 0.46f, 0f), 1.0f, lotus, local: true);
            }

            Vector3[] rocks = { new Vector3(-26f, 0f, -22f), new Vector3(27f, 0f, 22f), new Vector3(-25f, 0f, 20f) };
            for (int g = 0; g < rocks.Length; g++)
            {
                LevelBuilderCommon.Box(decor.transform, "Rock_" + g, rocks[g] + new Vector3(0f, 1.8f, 0f), new Vector3(4.2f, 3.6f, 3.6f), stone);
                for (int k = 0; k < 3; k++)
                    LevelBuilderCommon.Cylinder(decor.transform, "Bamboo_" + g + "_" + k,
                        rocks[g] + new Vector3((k - 1) * 1.2f, 4.6f, (k % 2) * 0.9f), 0.44f, 9.2f, bamboo);
            }

            LevelBuilderCommon.Box(decor.transform, "FarWall", new Vector3(-14f, 4.2f, 72f), new Vector3(18f, 8.4f, 1.2f), wall);
            LevelBuilderCommon.Box(decor.transform, "FarRoof", new Vector3(-16f, 8.8f, 29f), new Vector3(19.5f, 0.8f, 2.4f), tile);

            LevelBuilderCommon.BuildCloudCluster(decor.transform, "Cloud_1", new Vector3(-30f, 20f, 18f), 1.35f, cloud, 0.4f);
            LevelBuilderCommon.BuildCloudCluster(decor.transform, "Cloud_2", new Vector3(30f, 23f, -18f), 1.45f, cloud, 2.6f);
        }
    }
}
