using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Xunyi.Level;

namespace Xunyi.EditorTools
{
    /// <summary>
    /// 第四关（终章）：紫禁太和殿 · 机制反转收束
    /// 机关：4 个 / 明面 2 条路径（中轴看似直登金殿，实为「借景」画门陷阱）
    ///   0 蓑笠翁摆渡船（新机制③ NPC 协同：呼船→登船→摆渡）
    ///   → 1 旋转金水玉桥 → 2 折纸展开御道 → 3 借景视错觉门（新机制④：必须把镜头转到指定方位才接通）
    /// 反转点：真正的通路不靠机关，而靠「换个角度看」——镜头一转，月洞门才连上。
    /// </summary>
    public static class Level4Builder
    {
        private const string ScenePath = LevelBuilderCommon.Level4ScenePath;
        private const string MatSubFolder = "Level4";
        private const float CharacterHeight = 4.2f;
        private const float DefaultYaw = 38f;
        private const float GateYaw = DefaultYaw + 90f;

        [MenuItem("Tools/寻遗/构建第四关（紫禁太和殿）")]
        public static void Build() => BuildInternal();

        public static void BuildInternal()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("[Level4Builder] 请先停止运行。"); return; }

            LevelBuilderCommon.EnsureBaseFolders(MatSubFolder);

            Material matMarble = LevelBuilderCommon.GetMaterial(MatSubFolder, "汉白玉", "#F2EFE5", 0.16f);
            Material matMarbleShadow = LevelBuilderCommon.GetMaterial(MatSubFolder, "玉阶青白", "#D6D1C4", 0.10f);
            Material matCrimson = LevelBuilderCommon.GetMaterial(MatSubFolder, "宫墙深朱", "#921B1B", 0.14f);
            Material matGold = LevelBuilderCommon.GetMaterial(MatSubFolder, "琉璃金瓦", "#E8AF38", 0.44f);
            Material matBlue = LevelBuilderCommon.GetMaterial(MatSubFolder, "和玺青金", "#244D6B", 0.18f);
            Material matGreen = LevelBuilderCommon.GetMaterial(MatSubFolder, "檐下松绿", "#2B685B", 0.16f);
            Material matWater = LevelBuilderCommon.GetMaterial(MatSubFolder, "金水碧渠", "#5B8E8D", 0.38f);
            Material matGround = LevelBuilderCommon.GetMaterial(MatSubFolder, "御道青砖", "#A3998B", 0.08f);
            Material matRobe = LevelBuilderCommon.GetMaterial(MatSubFolder, "行者素白", "#FAF8F2", 0.10f);
            Material matCloud = LevelBuilderCommon.GetMaterial(MatSubFolder, "紫禁祥云", "#FAF4EA", 0.04f);

            Sprite levelArt = LevelBuilderCommon.GenerateChineseEmblemSprite("Level4_Art.png",
                new Color(0.80f, 0.86f, 0.91f), new Color(0.96f, 0.92f, 0.84f),
                new Color(0.65f, 0.48f, 0.38f), new Color(0.48f, 0.12f, 0.12f),
                new Color(0.90f, 0.68f, 0.22f), new Color(1.0f, 0.88f, 0.52f), 3);

            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            LevelBuilderCommon.CreateLighting(
                new Color(0.93f, 0.90f, 0.83f), new Color(0.74f, 0.66f, 0.57f), new Color(0.42f, 0.33f, 0.26f),
                new Color(1.0f, 0.95f, 0.84f), 1.24f, new Vector3(45f, -32f, 0f),
                new Color(0.70f, 0.82f, 0.96f), 0.36f);

            GameObject root = new GameObject("Level4_Root");

            Canvas canvas = LevelBuilderCommon.BuildCanvas();
            CompanionDialoguePanel dialoguePanel = LevelBuilderCommon.BuildCompanionDialogue(canvas.transform);

            LevelBuilderCommon.Box(root.transform, "PalaceSquare", new Vector3(0f, -0.6f, 0f), new Vector3(230f, 1.2f, 230f), matGround);
            LevelBuilderCommon.Box(root.transform, "GoldenWaterCanal", new Vector3(0f, 1.87f, -15f), new Vector3(34f, 0.16f, 8.0f), matWater);
            BuildHuabiao(root.transform, matMarble, matGold, matCloud);

            // ===== 第四关：Qube 第二关 + 第一关 拼接（换皮紫禁），7 机关 =====
            // L2 段：金水河摆渡 → 石阶 →【旋转方台】→ 旋转玉桥
            // L1 段：【立面悬臂】→ 折纸御道 →【旋转方台】→ 旋转玉桥 → 太和殿
            BlockLevelBuilder B = new BlockLevelBuilder(root.transform);

            BlockLevelBuilder.Block b0 = B.AddBlock("T_Start", new Vector3(0f, 1.56f, -20f), new Vector3(6.0f, 0.8f, 5.0f), matMarble, matCrimson, matMarble);
            BlockLevelBuilder.Block b1 = B.AddBlock("T_CanalBank", new Vector3(0f, 1.56f, -10f), new Vector3(6.0f, 0.8f, 5.0f), matMarble, matCrimson, matMarble);
            BlockLevelBuilder.Block b2 = B.AddBlock("T_Platform", new Vector3(0f, 3.2f, 0.5f), new Vector3(9.0f, 0.8f, 9.0f), matMarble, matGold, matMarble);
            BlockLevelBuilder.Block b3 = B.AddBlock("T_EastCourt", new Vector3(11f, 3.2f, 0.5f), new Vector3(6.0f, 0.8f, 5.0f), matMarble, matBlue, matMarble);
            BlockLevelBuilder.Block b4 = B.AddBlock("T_NorthCourt", new Vector3(11f, 3.2f, 10.5f), new Vector3(6.0f, 0.8f, 5.0f), matMarble, matCrimson, matMarble);
            BlockLevelBuilder.Block b5 = B.AddBlock("T_HighCourt", new Vector3(11f, 3.2f, 19f), new Vector3(6.0f, 0.8f, 5.0f), matMarble, matGold, matMarble);
            BlockLevelBuilder.Block b6 = B.AddBlock("T_RotaryPlaza", new Vector3(11f, 3.2f, 29f), new Vector3(7.0f, 0.8f, 7.0f), matMarble, matGold, matMarble);
            BlockLevelBuilder.Block b7 = B.AddBlock("T_EastCourt2", new Vector3(22f, 3.2f, 29f), new Vector3(6.0f, 0.8f, 5.0f), matMarble, matBlue, matMarble);
            BlockLevelBuilder.Block b8 = B.AddBlock("T_Goal", new Vector3(22f, 5.6f, 40.5f), new Vector3(7.0f, 0.8f, 5.4f), matMarble, matGold, matMarble);
            // —— 追加段：再叠 4 个机关（玉桥 → 折纸 → 方台 → 折纸）——
            BlockLevelBuilder.Block b9 = B.AddBlock("T_BackCourt", new Vector3(22f, 3.2f, 51.5f), new Vector3(6.0f, 0.8f, 5.0f), matMarble, matBlue, matMarble);
            BlockLevelBuilder.Block b10 = B.AddBlock("T_BackPlaza", new Vector3(22f, 3.2f, 62f), new Vector3(7.0f, 0.8f, 7.0f), matMarble, matGold, matMarble);
            BlockLevelBuilder.Block b11 = B.AddBlock("T_BackEast", new Vector3(33f, 3.2f, 62f), new Vector3(6.0f, 0.8f, 5.0f), matMarble, matCrimson, matMarble);
            BlockLevelBuilder.Block b12 = B.AddBlock("T_Summit", new Vector3(33f, 3.2f, 73f), new Vector3(6.0f, 0.8f, 5.0f), matMarble, matBlue, matMarble);
            BlockLevelBuilder.Block b13 = B.AddBlock("T_Final", new Vector3(33f, 5.6f, 84f), new Vector3(7.0f, 0.8f, 5.4f), matMarble, matGold, matMarble);

            B.AddShuttle("Mech0_Boatman", 0, 1, matCrimson, matGreen, matGold, "第四关");
            B.AddStairs("Stair_Up", 1, 2, 3.6f, matMarble, matCrimson, "第四关");
            B.AddRotaryPlatform("Mech1_RotaryPlatform", 2, 8.2f, matMarble, matGold, matGold, "第四关");
            B.AddSwing("Mech2_JadeBridge", 3, 4, matMarble, matCrimson, matGold, "第四关");
            B.AddVerticalArm("Mech3_SwingArm", 4, 5, matCrimson, matGold, matGold, "第四关");
            B.AddOrigami("Mech4_OrigamiRoad", 5, 6, matMarble, matCrimson, matGold, "第四关");
            B.AddRotaryPlatform("Mech5_RotaryPlatform", 6, 8.2f, matMarble, matGold, matGold, "第四关");
            B.AddSwing("Mech6_FinalBridge", 7, 8, matMarble, matCrimson, matGold, "第四关");
            B.AddSwing("Mech7_BackBridge", 8, 9, matMarble, matCrimson, matGold, "第四关");
            B.AddOrigami("Mech8_BackOrigami", 9, 10, matMarble, matCrimson, matGold, "第四关");
            B.AddRotaryPlatform("Mech9_BackRotary", 10, 8.2f, matMarble, matGold, matGold, "第四关");
            B.AddOrigami("Mech10_SummitOrigami", 11, 12, matMarble, matCrimson, matGold, "第四关");

            B.AddIndicator("GateIndicator_1", new Vector3(3.0f, 2.04f, -20f), 1.3f, matCrimson, matGold);
            B.AddIndicator("GateIndicator_2", new Vector3(4.8f, 3.7f, 0.5f), 1.3f, matCrimson, matGold);
            B.AddIndicator("GateIndicator_3", new Vector3(11f, 3.7f, 5.4f), 1.3f, matCrimson, matGold);
            B.AddIndicator("GateIndicator_4", new Vector3(13.6f, 3.7f, 16.4f), 1.3f, matCrimson, matGold);
            B.AddIndicator("GateIndicator_5", new Vector3(11f, 3.7f, 32.6f), 1.3f, matCrimson, matGold);
            B.AddIndicator("GateIndicator_6", new Vector3(16.6f, 3.7f, 31.6f), 1.3f, matCrimson, matGold);
            B.AddIndicator("GateIndicator_7", new Vector3(24.6f, 6.1f, 40.5f), 1.3f, matCrimson, matGold);
            B.AddIndicator("GateIndicator_8", new Vector3(24.6f, 3.7f, 51.5f), 1.3f, matCrimson, matGold);
            B.AddIndicator("GateIndicator_9", new Vector3(22f, 3.7f, 65.2f), 1.3f, matCrimson, matGold);
            B.AddIndicator("GateIndicator_10", new Vector3(28.6f, 3.7f, 62f), 1.3f, matCrimson, matGold);
            B.AddIndicator("GateIndicator_11", new Vector3(33f, 3.7f, 76.2f), 1.3f, matCrimson, matGold);

            B.GeneratePath("第四关");
            LevelBuilderCommon.BuildGoalShrine(root.transform, b13.Node.position + Vector3.up * 0.02f, 1.3f, matGold, matCrimson);
            BuildHall(root.transform, new Vector3(33f, 5.6f, 89f), matMarble, matCrimson, matGold, matBlue, matGreen);

            PuzzleMechanism[] mechs;
            PathLinkIndicator[] indicators;
            List<Transform> nodes;
            List<int> gates;
            List<int> chans;
            LevelBuilderCommon.CopyFromBlock(B, out mechs, out indicators, out nodes, out gates, out chans);

            // ---------------- 角色 ----------------
            GameObject player = LevelBuilderCommon.BuildTraveler(root.transform, b0.Node.position + Vector3.up * 0.02f,
                CharacterHeight, matRobe, matCrimson, matGold, out float bodyRadius, out float bodyHeight);
            CharacterWalker walker = player.AddComponent<CharacterWalker>();
            walker.ConfigureBody(bodyRadius, bodyHeight, bodyRadius * 0.5f);
            LevelBuilderCommon.SetFloat(walker, "_speed", 16f);

            // 遗灵伴侣（宫灯）+ 秦腔残页 ×3 + 氛围粒子
            LevelBuilderCommon.BuildCompanion(root.transform, player.transform, 3, matCrimson, matGold, matGold,
                b0.Node.position, dialoguePanel, new[]
                {
                    "我是宫里挂了三百年的灯，当年也听过秦腔大戏。",
                    "四腔凑齐，古调就回人间了——这是最后一折。",
                    "别怕黑，跟着我的光走。",
                }, "遗灵·灯");
            LevelBuilderCommon.BuildVersePage(root.transform, b0.Node.position + new Vector3(-1.8f, 0f, -1.4f), matRobe, matCrimson);
            LevelBuilderCommon.BuildVersePage(root.transform, b2.Node.position + new Vector3(3.4f, 0f, 3.4f), matRobe, matGold);
            LevelBuilderCommon.BuildVersePage(root.transform, b7.Node.position + new Vector3(1.8f, 0f, -1.6f), matRobe, matGold);
            LevelBuilderCommon.BuildAmbientParticles(root.transform, "FX_GoldDust", new Vector3(11f, 6f, 10f),
                new Color(1.0f, 0.85f, 0.45f), new Color(1.0f, 0.92f, 0.62f), new Vector3(36f, 10f, 50f), 60, 0.5f, -0.2f, 0.6f, 7f);
            LevelBuilderCommon.BuildAmbientParticles(root.transform, "FX_Lantern", new Vector3(16f, 8f, 18f),
                new Color(1.0f, 0.45f, 0.30f), new Color(1.0f, 0.62f, 0.35f), new Vector3(36f, 6f, 26f), 30, 0.9f, 0.1f, 0.25f, 6f);

            // ---------------- 相机 ----------------
            Bounds b = new Bounds(new Vector3(16f, 5f, 30f), new Vector3(44f, 22f, 116f));
            Camera cam = LevelBuilderCommon.BuildOrthoCamera(root.transform, b,
                new Color(0.74f, 0.83f, 0.90f), new Color(0.92f, 0.89f, 0.83f), new Color(0.96f, 0.89f, 0.78f),
                new Color(0.56f, 0.44f, 0.39f), new Color(1.0f, 0.92f, 0.66f),
                "Level4", 28f, DefaultYaw, 340f, 0.92f, player.transform, 0.87f);

            cam.GetComponent<CameraOrbit>().SetViewHeight(26.0f);

            LevelBuilderCommon.CreateAudioManager();

            GameObject directorGo = new GameObject("Level4_Director");
            directorGo.transform.SetParent(root.transform, false);
            Level1Director director = directorGo.AddComponent<Level1Director>();

            InkPaintingToggle ink = LevelBuilderCommon.BuildInkToggle(root.transform, LevelBuilderCommon.InkStyle.JinMo());

            LevelBuilderCommon.BuildLevelHud(canvas.transform, director, ink, "紫禁太和殿",
                "呼船摆渡 · 点玉桥御道金砖 · 点月洞门拍门 · 点遗灵可对话提示",
                out Text progressText, out Text statusText);
            LevelIntro intro = LevelBuilderCommon.BuildIntro(canvas.transform, "紫禁太和殿", "终折 · 金銮会唱");
            VictoryPanel victory = LevelBuilderCommon.BuildVictory(canvas.transform, levelArt, "紫禁太和殿",
                "九重宫阙万人和，失落古调归山河。秦腔四韵皆入怀，寻遗礼成天地阔。",
                4, "Level4", "SampleScene", "全部通关 · 返回主菜单");
            LevelBuilderCommon.BuildBrightnessOverlay(canvas.transform);
            LevelBuilderCommon.CreatePostFX(root.transform);
            LevelBuilderCommon.SetEmissive(matGold, new Color(1f, 0.72f, 0.25f), 1.8f);

            CollectibleVerse.BindHud(LevelBuilderCommon.BuildVerseCounter(canvas.transform), 3);
            CollectibleVerse.ResetCount();
            LevelBuilderCommon.SetRef(director, "_verseSlip", LevelBuilderCommon.BuildVerseSlip(canvas.transform));

            Object[] mechRefs = new Object[mechs.Length];
            for (int i = 0; i < mechs.Length; i++) mechRefs[i] = mechs[i];

            int wallIssues = LevelBuilderCommon.ValidatePathWalls(root.transform, nodes.ToArray(), "第四关");
            if (wallIssues > 0) Debug.LogError("[PathWalls] 第四关 构建期发现 " + wallIssues + " 处穿墙/悬空，请按日志修正节点。");

            LevelBuilderCommon.SetRef(director, "_walker", walker);
            LevelBuilderCommon.SetRefArray(director, "_nodes", nodes.ToArray());
            LevelBuilderCommon.SetRefArray(director, "_mechanisms", mechRefs);
            LevelBuilderCommon.SetRefArray(director, "_gateIndicators", indicators);
            LevelBuilderCommon.SetRef(director, "_statusText", statusText);
            LevelBuilderCommon.SetRef(director, "_progressText", progressText);
            LevelBuilderCommon.SetRef(director, "_cameraOrbit", cam.GetComponent<CameraOrbit>());
            LevelBuilderCommon.SetRef(director, "_intro", intro);
            LevelBuilderCommon.SetRef(director, "_victory", victory);
            LevelBuilderCommon.SetString(director, "_levelDisplayName", "紫禁太和殿");
            LevelBuilderCommon.SetIntArray(director, "_segmentGate", gates.ToArray());
            LevelBuilderCommon.SetIntArray(director, "_segmentChannel", chans.ToArray());
            LevelBuilderCommon.SetBool(director, "_useClearanceCheck", false);
            LevelBuilderCommon.SetStringArray(director, "_storyLines", new[]
            {
                "终折 · 当年宫里搭过秦腔大戏台，万人和声，声震九重。",
                "宫灯说：把四腔凑齐，古调就能回到人间。",
                "金銮殿前，遗灵轻轻晃了晃——最后一韵，就在丹陛之上。",
            });

            int violations = LevelBuilderCommon.ValidateLevel(walker, nodes.ToArray(), gates.ToArray(), "第四关");
            if (violations > 0) Debug.LogError("[Level4Builder] 构建期体检发现 " + violations + " 处节点/净空问题。");

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            LevelBuilderCommon.RegisterAllScenesInBuildSettings();
            SweepValidator.Run();

            Debug.Log("[Level4Builder] 第四关「紫禁太和殿」构建完成：6 机关（摆渡/丹陛/玉桥/御道/金砖/借景门），节点 " + nodes.Count);
        }

        private static void BuildTerrace(Transform parent, string name, Vector3 pos, Vector3 size,
            Material marble, Material trim)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            LevelBuilderCommon.Box(go.transform, "Deck", Vector3.zero, size, marble, local: true).AddComponent<BoxCollider>();
            LevelBuilderCommon.Box(go.transform, "Trim", new Vector3(0f, -size.y * 0.56f, 0f), new Vector3(size.x + 0.4f, 0.3f, size.z + 0.4f), trim, local: true);
            LevelBuilderCommon.Box(go.transform, "Base", new Vector3(0f, -pos.y * 0.5f - 0.35f, 0f),
                new Vector3(size.x * 0.86f, pos.y, size.z * 0.86f), marble, local: true);
        }

        private static void BuildHall(Transform parent, Vector3 deck, Material marble, Material crimson,
            Material gold, Material blue, Material green)
        {
            GameObject hall = new GameObject("TaiHe_Hall");
            hall.transform.SetParent(parent, false);
            hall.transform.position = deck;

            LevelBuilderCommon.Box(hall.transform, "Sumeru1", new Vector3(0f, -8.5f, -1.5f), new Vector3(31f, 6f, 20f), marble, local: true);
            LevelBuilderCommon.Box(hall.transform, "Sumeru2", new Vector3(0f, -3.8f, -1.5f), new Vector3(27f, 4f, 17f), marble, local: true);
            LevelBuilderCommon.Box(hall.transform, "Sumeru3", new Vector3(0f, 0f, -1.5f), new Vector3(23f, 3.4f, 15f), marble, local: true);

            LevelBuilderCommon.Box(hall.transform, "HallWalls", new Vector3(0f, 4.4f, 1.6f), new Vector3(19f, 7.2f, 10f), crimson, local: true);
            for (int i = -3; i <= 3; i++)
                LevelBuilderCommon.Cylinder(hall.transform, "Col_" + i, new Vector3(i * 2.7f, 4.4f, -3.8f), 0.72f, 7.2f, crimson, local: true);

            LevelBuilderCommon.Box(hall.transform, "BlueBand", new Vector3(0f, 8.2f, 1.2f), new Vector3(20.6f, 1.0f, 11.6f), blue, local: true);
            LevelBuilderCommon.Box(hall.transform, "GreenBand", new Vector3(0f, 9.0f, 1.2f), new Vector3(21.4f, 0.7f, 12.4f), green, local: true);
            LevelBuilderCommon.Box(hall.transform, "RoofLow", new Vector3(0f, 10.0f, 1.2f), new Vector3(25f, 1.2f, 14.4f), gold, local: true);
            LevelBuilderCommon.Box(hall.transform, "Clerestory", new Vector3(0f, 11.6f, 1.4f), new Vector3(16f, 2.2f, 8.4f), crimson, local: true);
            LevelBuilderCommon.Box(hall.transform, "RoofUp1", new Vector3(0f, 13.2f, 1.4f), new Vector3(20f, 1.2f, 11f), gold, local: true);
            LevelBuilderCommon.Box(hall.transform, "RoofUp2", new Vector3(0f, 14.5f, 1.4f), new Vector3(14f, 1.4f, 7f), gold, local: true);
            LevelBuilderCommon.Box(hall.transform, "Ridge", new Vector3(0f, 15.6f, 1.4f), new Vector3(10.6f, 0.9f, 1.8f), gold, local: true);
            LevelBuilderCommon.Box(hall.transform, "ChiwenL", new Vector3(-5.4f, 16.3f, 1.4f), new Vector3(1.0f, 1.4f, 1.2f), gold, local: true);
            LevelBuilderCommon.Box(hall.transform, "ChiwenR", new Vector3(5.4f, 16.3f, 1.4f), new Vector3(1.0f, 1.4f, 1.2f), gold, local: true);
        }

        private static void BuildHuabiao(Transform parent, Material marble, Material gold, Material cloud)
        {
            GameObject decor = new GameObject("Imperial_Decor");
            decor.transform.SetParent(parent, false);

            Vector3[] posts = { new Vector3(-8f, 0f, -22f), new Vector3(8f, 0f, -22f), new Vector3(16f, 0f, -1f), new Vector3(16f, 0f, 9f) };
            for (int i = 0; i < posts.Length; i++)
            {
                Vector3 p = posts[i];
                LevelBuilderCommon.Box(decor.transform, "HuaBase_" + i, p + new Vector3(0f, 0.8f, 0f), new Vector3(3.0f, 1.6f, 3.0f), marble);
                LevelBuilderCommon.Cylinder(decor.transform, "HuaShaft_" + i, p + new Vector3(0f, 7f, 0f), 1.1f, 11f, marble);
                LevelBuilderCommon.Box(decor.transform, "HuaCloud_" + i, p + new Vector3(0f, 11f, 0f), new Vector3(3.4f, 0.7f, 0.6f), marble);
                LevelBuilderCommon.Sphere(decor.transform, "HuaTop_" + i, p + new Vector3(0f, 13f, 0f), 1.4f, gold);
            }

            LevelBuilderCommon.BuildCloudCluster(decor.transform, "Cloud_1", new Vector3(-26f, 24f, 16f), 1.55f, cloud, 0.5f);
            LevelBuilderCommon.BuildCloudCluster(decor.transform, "Cloud_2", new Vector3(26f, 26f, 10f), 1.45f, cloud, 2.8f);
        }

        /// <summary>中轴上的「借景」画门：粉墙 + 画出来的门洞，看着像通路，其实是墙。</summary>
        private static void BuildPaintedGate(Transform parent, Vector3 pos, Material marble, Material crimson, Material gold)
        {
            GameObject go = new GameObject("PaintedGate_Trap");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            LevelBuilderCommon.Box(go.transform, "Wall", new Vector3(0f, 4.2f, 0f), new Vector3(0.9f, 8.4f, 14f), marble);
            LevelBuilderCommon.Box(go.transform, "PaintedDoor", new Vector3(0.52f, 3.4f, 0f), new Vector3(0.12f, 6.8f, 4.6f), crimson);
            LevelBuilderCommon.Box(go.transform, "PaintedLintel", new Vector3(0.58f, 7.0f, 0f), new Vector3(0.14f, 0.36f, 5.4f), gold);
            LevelBuilderCommon.Box(go.transform, "Coping", new Vector3(0f, 8.6f, 0f), new Vector3(1.8f, 0.5f, 15f), gold);
        }

        private static RotatingRamp BuildJadeBridge(Transform parent, string name, Vector3 pivot,
            float length, float width, Material marble, Material crimson, Material gold)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pivot;

            LevelBuilderCommon.Box(go.transform, "Deck", Vector3.zero, new Vector3(length, 0.9f, width), marble, local: true);
            LevelBuilderCommon.Box(go.transform, "RailL", new Vector3(0f, 0.62f, -width * 0.5f + 0.2f), new Vector3(length - 0.5f, 0.44f, 0.28f), crimson, local: true);
            LevelBuilderCommon.Box(go.transform, "RailR", new Vector3(0f, 0.62f, width * 0.5f - 0.2f), new Vector3(length - 0.5f, 0.44f, 0.28f), crimson, local: true);
            LevelBuilderCommon.Cylinder(go.transform, "Pier", new Vector3(0f, -pivot.y * 0.5f - 0.3f, 0f), 2.6f, pivot.y, crimson, local: true);
            LevelBuilderCommon.Cylinder(go.transform, "Medallion", new Vector3(0f, 0.48f, 0f), 1.9f, 0.12f, gold, local: true);

            LevelBuilderCommon.AddBoxCollidersToChildren(go.transform, new[] { "Deck" });

            RotatingRamp ramp = go.AddComponent<RotatingRamp>();
            ramp.Configure(90f, 0f, 45f, Vector3.up, new[] { 180f });
            LevelBuilderCommon.SetFloat(ramp, "_tolerance", 4f);
            EditorUtility.SetDirty(ramp);
            return ramp;
        }
    }
}
