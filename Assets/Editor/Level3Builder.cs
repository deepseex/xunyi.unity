using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Xunyi.Level;

namespace Xunyi.EditorTools
{
    /// <summary>
    /// 第三关：敦煌莫高窟 · 大漠流金（组合两种新机制）
    /// 机关：4 个 / 主路径 1 条
    ///   0 升降流沙平面（新机制②，先把行者托到高处）→ 1 折纸展开栈道（新机制①）
    ///   → 2 立面旋转飞天藻井转轮 → 3 旋转金桥登上九层楼
    /// </summary>
    public static class Level3Builder
    {
        private const string ScenePath = LevelBuilderCommon.Level3ScenePath;
        private const string MatSubFolder = "Level3";
        private const float CharacterHeight = 4.0f;

        [MenuItem("Tools/寻遗/构建第三关（敦煌莫高窟）")]
        public static void Build() => BuildInternal();

        public static void BuildInternal()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("[Level3Builder] 请先停止运行。"); return; }

            LevelBuilderCommon.EnsureBaseFolders(MatSubFolder);

            Material matSand = LevelBuilderCommon.GetMaterial(MatSubFolder, "鸣沙浅金", "#DDB47E", 0.06f);
            Material matCliff = LevelBuilderCommon.GetMaterial(MatSubFolder, "丹霞赭岩", "#AE6F48", 0.08f);
            Material matDarkRock = LevelBuilderCommon.GetMaterial(MatSubFolder, "崖石深赭", "#7B4A2E", 0.08f);
            Material matTeal = LevelBuilderCommon.GetMaterial(MatSubFolder, "壁画石青", "#256E80", 0.18f);
            Material matMalachite = LevelBuilderCommon.GetMaterial(MatSubFolder, "壁画石绿", "#488F73", 0.16f);
            Material matCinnabar = LevelBuilderCommon.GetMaterial(MatSubFolder, "飞天朱砂", "#B0382A", 0.16f);
            Material matGold = LevelBuilderCommon.GetMaterial(MatSubFolder, "大漠流金", "#EBB84E", 0.44f);
            Material matRobe = LevelBuilderCommon.GetMaterial(MatSubFolder, "行者素白", "#F8F4EA", 0.10f);
            Material matCloud = LevelBuilderCommon.GetMaterial(MatSubFolder, "流沙霞云", "#F9E2C4", 0.04f);
            Material matHat = LevelBuilderCommon.GetMaterial(MatSubFolder, "丝路驼笠", "#C79860", 0.10f);

            Sprite levelArt = LevelBuilderCommon.GenerateChineseEmblemSprite("Level3_Art.png",
                new Color(0.92f, 0.76f, 0.56f), new Color(0.98f, 0.90f, 0.75f),
                new Color(0.75f, 0.50f, 0.34f), new Color(0.50f, 0.30f, 0.19f),
                new Color(0.18f, 0.46f, 0.52f), new Color(1.0f, 0.85f, 0.48f), 2);

            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            LevelBuilderCommon.CreateLighting(
                new Color(0.96f, 0.85f, 0.69f), new Color(0.80f, 0.61f, 0.45f), new Color(0.46f, 0.30f, 0.20f),
                new Color(1.0f, 0.90f, 0.74f), 1.26f, new Vector3(40f, -26f, 0f),
                new Color(0.56f, 0.80f, 0.86f), 0.36f);

            GameObject root = new GameObject("Level3_Root");

            Canvas canvas = LevelBuilderCommon.BuildCanvas();
            CompanionDialoguePanel dialoguePanel = LevelBuilderCommon.BuildCompanionDialogue(canvas.transform);

            LevelBuilderCommon.Box(root.transform, "DesertFloor", new Vector3(0f, -0.6f, 0f), new Vector3(200f, 1.2f, 200f), matSand);
            BuildCliffBackdrop(root.transform, matCliff, matDarkRock, matCinnabar, matTeal, matMalachite, matGold, matCloud);

            // ===== 第三关：Qube 第一关 + 第二关 拼接（换皮敦煌），6 机关 =====
            // L1 段：起堤 → 长堤 → 石塔登高 →【立面悬臂】→ 对岸长堤
            // L2 段：【旋转方台】→ 旋转金桥 → 折纸栈道 →【旋转方台】→ 旋转金桥 → 九层楼
            BlockLevelBuilder B = new BlockLevelBuilder(root.transform);

            BlockLevelBuilder.Block b0 = B.AddBlock("Oasis_Start", new Vector3(-14f, 2.04f, -10f), new Vector3(5.0f, 0.85f, 5.0f), matCliff, matTeal, matDarkRock);
            BlockLevelBuilder.Block b1 = B.AddBlock("Dyke_A", new Vector3(-9f, 2.04f, -10f), new Vector3(5.0f, 0.85f, 5.0f), matCliff, matTeal, matDarkRock);
            BlockLevelBuilder.Block b2 = B.AddBlock("Dyke_B", new Vector3(-4f, 2.04f, -10f), new Vector3(5.0f, 0.85f, 5.0f), matCliff, matTeal, matDarkRock);
            BlockLevelBuilder.Block b3 = B.AddBlock("Dyke_C", new Vector3(-4f, 2.04f, -4.5f), new Vector3(5.0f, 0.85f, 5.0f), matCliff, matTeal, matDarkRock);
            BlockLevelBuilder.Block b4 = B.AddBlock("Dyke_D", new Vector3(-4f, 2.04f, 1f), new Vector3(5.0f, 0.85f, 5.0f), matCliff, matMalachite, matDarkRock);
            BlockLevelBuilder.Block b5 = B.AddBlock("StoneTower_1", new Vector3(-4f, 3.6f, 7.8f), new Vector3(4.4f, 0.85f, 4.4f), matCliff, matGold, matDarkRock);
            BlockLevelBuilder.Block b6 = B.AddBlock("StoneTower_2", new Vector3(-4f, 5.16f, 14.2f), new Vector3(4.4f, 0.85f, 4.4f), matCliff, matGold, matDarkRock);
            BlockLevelBuilder.Block b7 = B.AddBlock("FarDyke_A", new Vector3(4.6f, 5.16f, 14.2f), new Vector3(5.0f, 0.85f, 5.0f), matCliff, matTeal, matDarkRock);
            BlockLevelBuilder.Block b8 = B.AddBlock("FarDyke_B", new Vector3(11f, 5.16f, 14.2f), new Vector3(5.0f, 0.85f, 5.0f), matCliff, matTeal, matDarkRock);
            BlockLevelBuilder.Block b9 = B.AddBlock("RotaryPlaza_1", new Vector3(19f, 5.16f, 14.2f), new Vector3(7.0f, 0.85f, 7.0f), matCliff, matGold, matDarkRock);
            BlockLevelBuilder.Block b10 = B.AddBlock("EastCourt", new Vector3(30f, 5.16f, 14.2f), new Vector3(6.0f, 0.85f, 5.0f), matCliff, matTeal, matDarkRock);
            BlockLevelBuilder.Block b11 = B.AddBlock("MidCourt", new Vector3(41f, 5.16f, 14.2f), new Vector3(6.0f, 0.85f, 5.0f), matCliff, matTeal, matDarkRock);
            BlockLevelBuilder.Block b12 = B.AddBlock("RotaryPlaza_2", new Vector3(41f, 5.16f, 27f), new Vector3(7.0f, 0.85f, 7.0f), matCliff, matGold, matDarkRock);
            BlockLevelBuilder.Block b13 = B.AddBlock("Peak", new Vector3(52f, 5.16f, 27f), new Vector3(5.4f, 0.85f, 5.4f), matCinnabar, matGold, matDarkRock);
            BlockLevelBuilder.Block b14 = B.AddBlock("NineStory_Goal", new Vector3(63f, 5.16f, 27f), new Vector3(5.6f, 0.85f, 5.6f), matCinnabar, matGold, matDarkRock);
            // —— 追加段：再叠 4 个机关（金桥 → 折纸 → 方台 → 金桥）——
            BlockLevelBuilder.Block b15 = B.AddBlock("SkyTerrace", new Vector3(74f, 5.16f, 27f), new Vector3(6.0f, 0.85f, 5.0f), matCliff, matTeal, matDarkRock);
            BlockLevelBuilder.Block b16 = B.AddBlock("SkyPlaza", new Vector3(74f, 5.16f, 38f), new Vector3(7.0f, 0.85f, 7.0f), matCliff, matGold, matDarkRock);
            BlockLevelBuilder.Block b17 = B.AddBlock("SkyCourt", new Vector3(85f, 5.16f, 38f), new Vector3(6.0f, 0.85f, 5.0f), matCliff, matTeal, matDarkRock);
            BlockLevelBuilder.Block b18 = B.AddBlock("Summit", new Vector3(85f, 5.16f, 49f), new Vector3(5.6f, 0.85f, 5.6f), matCinnabar, matGold, matDarkRock);

            B.AddWalk("Dyke_Walk_1", 0, 1, 3.2f, matCliff, matTeal, "第三关");
            B.AddWalk("Dyke_Walk_2", 1, 2, 3.2f, matCliff, matTeal, "第三关");
            B.AddWalk("Dyke_Walk_3", 2, 3, 3.2f, matCliff, matTeal, "第三关");
            B.AddWalk("Dyke_Walk_4", 3, 4, 3.2f, matCliff, matTeal, "第三关");
            B.AddStairs("Tower_Climb_1", 4, 5, 2.8f, matCliff, matGold, "第三关");
            B.AddStairs("Tower_Climb_2", 5, 6, 2.8f, matCliff, matGold, "第三关");
            B.AddVerticalArm("Mech_Arm_1", 6, 7, matCinnabar, matTeal, matGold, "第三关");
            B.AddWalk("FarDyke_Walk_1", 7, 8, 3.2f, matCliff, matTeal, "第三关");
            B.AddWalk("FarDyke_Walk_2", 8, 9, 3.2f, matCliff, matTeal, "第三关");
            B.AddRotaryPlatform("Mech_Rotary_1", 9, 8.2f, matCliff, matGold, matGold, "第三关");
            B.AddSwing("Mech_Bridge_1", 10, 11, matCinnabar, matTeal, matGold, "第三关");
            B.AddOrigami("Mech_Origami", 11, 12, matCinnabar, matTeal, matGold, "第三关");
            B.AddRotaryPlatform("Mech_Rotary_2", 12, 8.5f, matCinnabar, matGold, matGold, "第三关");
            B.AddSwing("Mech_Bridge_2", 13, 14, matCinnabar, matTeal, matGold, "第三关");
            B.AddSwing("Mech_Bridge_3", 14, 15, matCinnabar, matTeal, matGold, "第三关");
            B.AddOrigami("Mech_Origami_2", 15, 16, matCinnabar, matTeal, matGold, "第三关");
            B.AddRotaryPlatform("Mech_Rotary_3", 16, 8.2f, matCinnabar, matGold, matGold, "第三关");
            B.AddSwing("Mech_Bridge_4", 17, 18, matCinnabar, matTeal, matGold, "第三关");

            B.AddIndicator("GateIndicator_1", new Vector3(-11.6f, 2.5f, -6.4f), 1.3f, matDarkRock, matGold);
            B.AddIndicator("GateIndicator_2", new Vector3(-6.6f, 5.6f, 17.6f), 1.3f, matDarkRock, matGold);
            B.AddIndicator("GateIndicator_3", new Vector3(19f, 6.1f, 17.2f), 1.3f, matDarkRock, matGold);
            B.AddIndicator("GateIndicator_4", new Vector3(35.5f, 5.6f, 17.6f), 1.3f, matDarkRock, matGold);
            B.AddIndicator("GateIndicator_5", new Vector3(41f, 6.1f, 30.2f), 1.3f, matDarkRock, matGold);
            B.AddIndicator("GateIndicator_6", new Vector3(57.5f, 5.6f, 30f), 1.3f, matDarkRock, matGold);
            B.AddIndicator("GateIndicator_7", new Vector3(74f, 5.6f, 30f), 1.3f, matDarkRock, matGold);
            B.AddIndicator("GateIndicator_8", new Vector3(74f, 6.1f, 41.2f), 1.3f, matDarkRock, matGold);
            B.AddIndicator("GateIndicator_9", new Vector3(90.5f, 5.6f, 41f), 1.3f, matDarkRock, matGold);

            B.GeneratePath("第三关");
            LevelBuilderCommon.BuildGoalShrine(root.transform, b18.Node.position + Vector3.up * 0.02f, 1.25f, matGold, matTeal);

            PuzzleMechanism[] mechs;
            PathLinkIndicator[] indicators;
            List<Transform> nodes;
            List<int> gates;
            List<int> chans;
            LevelBuilderCommon.CopyFromBlock(B, out mechs, out indicators, out nodes, out gates, out chans);

            // ---------------- 角色 ----------------
            GameObject player = LevelBuilderCommon.BuildTraveler(root.transform, b0.Node.position + Vector3.up * 0.02f,
                CharacterHeight, matRobe, matTeal, matHat, out float bodyRadius, out float bodyHeight);
            CharacterWalker walker = player.AddComponent<CharacterWalker>();
            walker.ConfigureBody(bodyRadius, bodyHeight, bodyRadius * 0.5f);
            LevelBuilderCommon.SetFloat(walker, "_speed", 15f);

            // 遗灵伴侣（沙灵）+ 秦腔残页 ×3 + 氛围粒子
            LevelBuilderCommon.BuildCompanion(root.transform, player.transform, 2, matSand, matCinnabar, matGold,
                b0.Node.position, dialoguePanel, new[]
                {
                    "我是从流沙里醒来的——壁画上的飞天，把最后一句唱词藏进了这座石窟。",
                    "这一关没有升降的戏法，只有横着走的路，和一层层向上的台。",
                    "驼队能载你过断崖，别谢我，谢他们。",
                }, "遗灵·沙");
            LevelBuilderCommon.BuildVersePage(root.transform, b0.Node.position + new Vector3(-1.8f, 0f, 1.6f), matRobe, matCinnabar);
            LevelBuilderCommon.BuildVersePage(root.transform, b10.Node.position + new Vector3(1.8f, 0f, 1.9f), matRobe, matGold);
            LevelBuilderCommon.BuildVersePage(root.transform, b13.Node.position + new Vector3(1.8f, 0f, 1.9f), matRobe, matGold);
            LevelBuilderCommon.BuildAmbientParticles(root.transform, "FX_GoldDust", new Vector3(25f, 5f, 8f),
                new Color(1.0f, 0.82f, 0.42f), new Color(1.0f, 0.90f, 0.60f), new Vector3(40f, 10f, 34f), 70, 0.5f, -0.15f, 1.2f, 7f);
            LevelBuilderCommon.BuildAmbientParticles(root.transform, "FX_Glow", new Vector3(25f, 12f, 8f),
                new Color(1.0f, 0.88f, 0.66f), new Color(0.98f, 0.72f, 0.45f), new Vector3(40f, 16f, 34f), 45, 0.7f, 0.12f, 0.5f, 9f);

            // ---------------- 相机 ----------------
            Bounds b = new Bounds(new Vector3(36f, 5f, 20f), new Vector3(120f, 22f, 66f));
            Camera cam = LevelBuilderCommon.BuildOrthoCamera(root.transform, b,
                new Color(0.86f, 0.65f, 0.46f), new Color(0.96f, 0.84f, 0.68f), new Color(0.98f, 0.90f, 0.76f),
                new Color(0.68f, 0.42f, 0.28f), new Color(1.0f, 0.84f, 0.48f),
                "Level3", 24f, 35f, 280f, 0.92f, player.transform, 0.87f);

            LevelBuilderCommon.CreateAudioManager();

            GameObject directorGo = new GameObject("Level3_Director");
            directorGo.transform.SetParent(root.transform, false);
            Level1Director director = directorGo.AddComponent<Level1Director>();

            InkPaintingToggle ink = LevelBuilderCommon.BuildInkToggle(root.transform, LevelBuilderCommon.InkStyle.ZheMo());

            LevelBuilderCommon.BuildLevelHud(canvas.transform, director, ink, "敦煌莫高窟",
                "点金砖滑台 · 点驼队摆渡 · 点折纸栈道与藻井门 · 点遗灵可对话提示",
                out Text progressText, out Text statusText);
            LevelIntro intro = LevelBuilderCommon.BuildIntro(canvas.transform, "敦煌莫高窟", "第三折 · 流沙藏遗音");
            VictoryPanel victory = LevelBuilderCommon.BuildVictory(canvas.transform, levelArt, "敦煌莫高窟",
                "飞天袖底藏宫商，鸣沙拾得旧宫墙。秦声三腔归丝路，大漠孤烟亦绕梁。",
                3, "Level3", "Level4", "前往第四关 · 紫禁太和殿");
            LevelBuilderCommon.BuildBrightnessOverlay(canvas.transform);
            LevelBuilderCommon.CreatePostFX(root.transform);
            LevelBuilderCommon.SetEmissive(matGold, new Color(1f, 0.72f, 0.25f), 1.7f);

            CollectibleVerse.BindHud(LevelBuilderCommon.BuildVerseCounter(canvas.transform), 3);
            CollectibleVerse.ResetCount();
            LevelBuilderCommon.SetRef(director, "_verseSlip", LevelBuilderCommon.BuildVerseSlip(canvas.transform));

            Object[] mechRefs = new Object[mechs.Length];
            for (int i = 0; i < mechs.Length; i++) mechRefs[i] = mechs[i];

            int wallIssues = LevelBuilderCommon.ValidatePathWalls(root.transform, nodes.ToArray(), "第三关");
            if (wallIssues > 0) Debug.LogError("[PathWalls] 第三关 构建期发现 " + wallIssues + " 处穿墙/悬空，请按日志修正节点。");

            LevelBuilderCommon.SetRef(director, "_walker", walker);
            LevelBuilderCommon.SetRefArray(director, "_nodes", nodes.ToArray());
            LevelBuilderCommon.SetRefArray(director, "_mechanisms", mechRefs);
            LevelBuilderCommon.SetRefArray(director, "_gateIndicators", indicators);
            LevelBuilderCommon.SetRef(director, "_statusText", statusText);
            LevelBuilderCommon.SetRef(director, "_progressText", progressText);
            LevelBuilderCommon.SetRef(director, "_cameraOrbit", cam.GetComponent<CameraOrbit>());
            LevelBuilderCommon.SetRef(director, "_intro", intro);
            LevelBuilderCommon.SetRef(director, "_victory", victory);
            LevelBuilderCommon.SetString(director, "_levelDisplayName", "敦煌莫高窟");
            LevelBuilderCommon.SetIntArray(director, "_segmentGate", gates.ToArray());
            LevelBuilderCommon.SetIntArray(director, "_segmentChannel", chans.ToArray());
            LevelBuilderCommon.SetBool(director, "_useClearanceCheck", false);
            LevelBuilderCommon.SetStringArray(director, "_storyLines", new[]
            {
                "第三折 · 丝路驼铃与秦腔老调，曾在敦煌的窟前合过一曲。",
                "壁画上的飞天侧耳听着——她把最后一句唱词藏在了九层楼上。",
                "沙灵在鸣沙山里打转：遗音就埋在这片流沙之下。",
            });

            int violations = LevelBuilderCommon.ValidateLevel(walker, nodes.ToArray(), gates.ToArray(), "第三关");
            if (violations > 0) Debug.LogError("[Level3Builder] 构建期体检发现 " + violations + " 处节点/净空问题。");

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            LevelBuilderCommon.RegisterAllScenesInBuildSettings();
            SweepValidator.Run();

            Debug.Log("[Level3Builder] 第三关「敦煌莫高窟」构建完成：4 机关（流沙升降 + 折纸栈道 + 金砖滑台 + 驼队摆渡 + 飞天斜臂 + 金桥），节点 " + nodes.Count);
        }

        private static void BuildCliffBackdrop(Transform parent, Material cliff, Material darkRock,
            Material cinnabar, Material teal, Material malachite, Material gold, Material cloud)
        {
            GameObject bg = new GameObject("Mogao_CliffWall");
            bg.transform.SetParent(parent, false);

            LevelBuilderCommon.Box(bg.transform, "Cliff_Back", new Vector3(20f, 13f, 22f), new Vector3(104f, 26f, 6f), cliff);
            LevelBuilderCommon.Box(bg.transform, "Cliff_Left", new Vector3(-12f, 16f, 12f), new Vector3(16f, 32f, 7f), darkRock);
            LevelBuilderCommon.Box(bg.transform, "Cliff_Right", new Vector3(72f, 15f, 23f), new Vector3(14f, 30f, 7f), darkRock);

            Vector3[] niches = { new Vector3(2f, 6f, 8.6f), new Vector3(14f, 11f, 8.6f), new Vector3(4f, 16f, 8.6f) };
            for (int i = 0; i < niches.Length; i++)
            {
                LevelBuilderCommon.Box(bg.transform, "Niche_" + i, niches[i], new Vector3(3.8f, 4.8f, 0.8f), i % 2 == 0 ? teal : malachite);
                LevelBuilderCommon.Box(bg.transform, "NicheInner_" + i, niches[i] + new Vector3(0f, -0.2f, -0.25f), new Vector3(2.5f, 3.4f, 0.5f), darkRock);
                LevelBuilderCommon.Box(bg.transform, "NicheEave_" + i, niches[i] + new Vector3(0f, 2.5f, -0.4f), new Vector3(4.7f, 0.5f, 1.4f), cinnabar);
            }

            // 九层楼：叠檐木阁
            GameObject tower = new GameObject("NineStory_Pavilion");
            tower.transform.SetParent(bg.transform, false);
            tower.transform.position = new Vector3(70f, 12f, 27f);
            for (int lv = 0; lv < 4; lv++)
            {
                float w = 8.4f - lv * 1.3f;
                float y = lv * 3.6f;
                LevelBuilderCommon.Box(tower.transform, "Story_" + lv, new Vector3(0f, y + 1.5f, 0f), new Vector3(w * 0.78f, 2.9f, 4.0f), cinnabar, local: true);
                LevelBuilderCommon.Box(tower.transform, "Eave_" + lv, new Vector3(0f, y + 3.1f, -0.4f), new Vector3(w, 0.62f, 5.2f), lv % 2 == 0 ? teal : malachite, local: true);
            }
            LevelBuilderCommon.Sphere(tower.transform, "Finial", new Vector3(0f, 15.6f, 0f), 1.5f, gold, local: true);

            // 整面崖壁（含壁龛与九层楼）后移到 z = -20，作为纯背景，不再横穿关卡
            bg.transform.position = new Vector3(0f, 0f, -42f);

            LevelBuilderCommon.BuildCloudCluster(bg.transform, "Cloud_1", new Vector3(-28f, 24f, 4f), 1.5f, cloud, 0.3f);
            LevelBuilderCommon.BuildCloudCluster(bg.transform, "Cloud_2", new Vector3(28f, 26f, 2f), 1.4f, cloud, 2.2f);
        }

        private static void BuildCliffDeck(Transform parent, string name, Vector3 pos, Vector3 size,
            Material deckMat, Material trimMat, Material pillarMat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            LevelBuilderCommon.Box(go.transform, "Deck", Vector3.zero, size, deckMat, local: true).AddComponent<BoxCollider>();
            LevelBuilderCommon.Box(go.transform, "Trim", new Vector3(0f, -size.y * 0.56f, 0f), new Vector3(size.x + 0.35f, 0.28f, size.z + 0.35f), trimMat, local: true);
            LevelBuilderCommon.Box(go.transform, "Support", new Vector3(0f, -pos.y * 0.5f - 0.35f, 0f),
                new Vector3(Mathf.Min(size.x * 0.55f, 3.5f), pos.y, Mathf.Min(size.z * 0.55f, 3.5f)), pillarMat, local: true);
        }

        private static RotatingRamp BuildCaissonWheel(Transform parent, string name, Vector3 center,
            Material teal, Material cinnabar, Material gold, Material malachite)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;

            const int spokes = 8;
            for (int i = 0; i < spokes; i++)
            {
                float a = i * (360f / spokes) * Mathf.Deg2Rad;
                Vector3 rimPos = new Vector3(Mathf.Cos(a) * 5.0f, Mathf.Sin(a) * 5.0f, 2.0f);
                GameObject seg = LevelBuilderCommon.Box(go.transform, "Rim_" + i, rimPos,
                    new Vector3(4.1f, 0.9f, 0.8f), i % 2 == 0 ? teal : malachite, local: true);
                seg.transform.localRotation = Quaternion.Euler(0f, 0f, i * (360f / spokes) + 90f);
            }

            GameObject hub = LevelBuilderCommon.Cylinder(go.transform, "Hub", new Vector3(0f, 0f, 2.0f), 3.4f, 1.0f, gold, local: true);
            hub.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            float angle = Mathf.Atan2(4.6f, 9.2f) * Mathf.Rad2Deg;
            float len = Mathf.Sqrt(9.2f * 9.2f + 4.6f * 4.6f) + 0.6f;
            GameObject plank = LevelBuilderCommon.Box(go.transform, "Ramp", Vector3.zero,
                new Vector3(len, 0.24f, 3.4f), cinnabar, local: true);
            plank.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            LevelBuilderCommon.Box(go.transform, "RampTrim", new Vector3(0f, -0.22f, 0f),
                new Vector3(len - 0.6f, 0.12f, 2.8f), gold, local: true)
                .transform.localRotation = Quaternion.Euler(0f, 0f, angle);

            LevelBuilderCommon.AddBoxCollidersToChildren(go.transform, new[] { "Ramp", "Rim_0", "Rim_1", "Rim_2", "Rim_3", "Rim_4", "Rim_5", "Rim_6", "Rim_7" });

            RotatingRamp wheel = go.AddComponent<RotatingRamp>();
            wheel.Configure(-90f, 0f, 45f, Vector3.forward, null);
            LevelBuilderCommon.SetFloat(wheel, "_tolerance", 3f);
            EditorUtility.SetDirty(wheel);
            return wheel;
        }

        private static RotatingRamp BuildGoldenBridge(Transform parent, string name, Vector3 pivot,
            Material cinnabar, Material teal, Material gold)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pivot;

            LevelBuilderCommon.Box(go.transform, "Deck", Vector3.zero, new Vector3(6.8f, 0.9f, 3.4f), cinnabar, local: true);
            LevelBuilderCommon.Box(go.transform, "RailF", new Vector3(0f, 0.62f, -1.5f), new Vector3(6.2f, 0.4f, 0.26f), teal, local: true);
            LevelBuilderCommon.Box(go.transform, "RailB", new Vector3(0f, 0.62f, 1.5f), new Vector3(6.2f, 0.4f, 0.26f), teal, local: true);
            LevelBuilderCommon.Box(go.transform, "GoldSeal", new Vector3(0f, 0.48f, 0f), new Vector3(1.6f, 0.12f, 1.6f), gold, local: true);

            LevelBuilderCommon.AddBoxCollidersToChildren(go.transform, new[] { "Deck" });

            RotatingRamp ramp = go.AddComponent<RotatingRamp>();
            ramp.Configure(90f, 0f, 45f, Vector3.up, null);
            LevelBuilderCommon.SetFloat(ramp, "_tolerance", 3f);
            EditorUtility.SetDirty(ramp);
            return ramp;
        }
    }
}
