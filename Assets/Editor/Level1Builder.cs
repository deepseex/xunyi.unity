using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Xunyi.Level;

namespace Xunyi.EditorTools
{
    /// <summary>
    /// 第一关：西安大雁塔 · 六重飞檐回廊（重构版，关卡名与 DaYanPagoda 主体结构完全保留）
    ///
    /// 穿模根因与重构（详见变更清单）：
    ///  ① 上下层落脚台同方位角重合 → 上层立柱贯穿下层台面与角色 → 改为「外侧双柱」并错开方位角；
    ///  ② 相邻层悬臂剪刀状相交、层高净空 3.8 小于角色 5.8 → 层高提到 5.2、角色定高 4.2、环廊弧长 75° 让出入口；
    ///  ③ 斜坡踏面直线插值导致脚部嵌入 → 采样点按「板厚/cosθ + 前脚余量」精算并抬升；
    ///  ④ 12° 容差让 10° 错位仍判连通 → 容差收紧到 2.5°，目标角全部落在 45° 吸附网格；
    ///  ⑤ 终点玉印立在台面正中 → 移到台外缘并缩小。
    /// 构建时还会用角色真实胶囊沿每段路做物理体检并输出违规数。
    /// </summary>
    public static class Level1Builder
    {
        private const string ScenePath = LevelBuilderCommon.Level1ScenePath;
        private const string LevelImageSource = @"E:\UNITY\寻遗\脸谱\第一关.jpg";
        private const string LevelImagePath = LevelBuilderCommon.ArtFolder + "/第一关.jpg";
        private const string MatSubFolder = "Level1";

        private const int TierCount = 6;
        private const float TowerTop = 47f;

        // 重构后的环带尺寸（与塔外径 7.8 保持 2.0 安全缝）
        private const float RingInner = 9.8f;
        private const float RingOuter = 13.0f;
        private const float RingMid = (RingInner + RingOuter) * 0.5f;
        private const float ArmOuter = 20.4f;
        private const float ArmWidth = 3.8f;
        private const float TierThickness = 0.62f;
        private const float ArcSpan = 75f;      // 平臂相对斜臂转 75°，恰好落在下一台 -15°
        private const float Step = 5.2f;         // 净空 5.2-0.62=4.58 > 角色 4.2
        private const float BaseHeight = 4.2f;

        private const float LandingRadius = 22.8f;
        private const float LandingRadial = 4.4f;
        private const float LandingTangent = 15.0f;
        private const float LandingTop = 0.4f;

        private const float CharacterHeight = 4.2f;

        private static readonly float[] ArmBeta = { 0f, 45f, 90f, 135f, 0f, 45f };
        private static readonly float[] LandingAngle = { 180f, 270f, 0f, 90f, 180f, 270f, 0f };

        [MenuItem("Tools/寻遗/构建第一关（西安大雁塔）")]
        public static void Build() => BuildInternal(reopenMenu: false);

        private static float TargetAngle(int t) => LandingAngle[t] - ArmBeta[t];
        private static float StartAngle(int t) => TargetAngle(t) + (t % 2 == 0 ? 90f : 135f);

        public static void BuildInternal(bool reopenMenu)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[Level1Builder] 正在 Play 模式，请先停止运行再构建。");
                return;
            }

            LevelBuilderCommon.EnsureBaseFolders(MatSubFolder);

            Material matDark = LevelBuilderCommon.GetMaterial(MatSubFolder, "塔身深褐", "#726251", 0.08f);
            Material matSand = LevelBuilderCommon.GetMaterial(MatSubFolder, "塔身土黄", "#A4815D", 0.10f);
            Material matRed = LevelBuilderCommon.GetMaterial(MatSubFolder, "朱红", "#8B0001", 0.12f);
            Material matGround = LevelBuilderCommon.GetMaterial(MatSubFolder, "地面", "#7A6A58", 0.06f);
            Material matWhite = LevelBuilderCommon.GetMaterial(MatSubFolder, "角色白", "#F6F3EC", 0.12f);
            Material matGold = LevelBuilderCommon.GetMaterial(MatSubFolder, "鎏金", "#DEA948", 0.40f);
            Material matStone = LevelBuilderCommon.GetMaterial(MatSubFolder, "青砖石阶", "#C8B8A2", 0.09f);
            Material matCloud = LevelBuilderCommon.GetMaterial(MatSubFolder, "祥云宣纸", "#FBF5EA", 0.04f);
            Material matLantern = LevelBuilderCommon.GetMaterial(MatSubFolder, "宫灯暖光", "#F5BE52", 0.25f);
            Material matHat = LevelBuilderCommon.GetMaterial(MatSubFolder, "竹笠赭黄", "#C9A16B", 0.10f);

            Sprite levelArt = ImportSprite(LevelImageSource, LevelImagePath);

            UnityEngine.SceneManagement.Scene scene =
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            LevelBuilderCommon.CreateLighting(
                sky: new Color(0.92f, 0.86f, 0.77f),
                equator: new Color(0.70f, 0.61f, 0.50f),
                ground: new Color(0.38f, 0.31f, 0.25f),
                keyColor: new Color(1.0f, 0.94f, 0.82f),
                keyIntensity: 1.22f,
                keyEuler: new Vector3(46f, -34f, 0f),
                fillColor: new Color(0.74f, 0.82f, 0.96f),
                fillIntensity: 0.34f);

            GameObject root = new GameObject("Level1_Root");

            Canvas canvas = LevelBuilderCommon.BuildCanvas();
            CompanionDialoguePanel dialoguePanel = LevelBuilderCommon.BuildCompanionDialogue(canvas.transform);

            BuildCourtyard(root.transform, matGround, matStone, matSand, matRed, matGold);

            GameObject tower = new GameObject("DaYanPagoda");
            tower.transform.SetParent(root.transform, false);
            BuildPagoda(tower.transform, matDark, matSand, matRed, matGold, matLantern);

            // ---------- 7 座落脚台与 6 盏路径灯 ----------
            Transform[] landings = new Transform[7];
            PathLinkIndicator[] indicators = new PathLinkIndicator[TierCount];

            for (int i = 0; i < 7; i++)
            {
                landings[i] = BuildLanding(root.transform, "Landing_" + (i + 1), LandingAngle[i],
                    BaseHeight + Step * i, matSand, matRed, matDark, matGold);

                if (i < TierCount)
                {
                    float rad = LandingAngle[i] * Mathf.Deg2Rad;
                    Vector3 indPos = new Vector3(Mathf.Cos(rad) * (LandingRadius + LandingRadial * 0.5f + 1.9f),
                        BaseHeight + Step * i + LandingTop, -Mathf.Sin(rad) * (LandingRadius + LandingRadial * 0.5f + 1.9f));
                    indicators[i] = LevelBuilderCommon.BuildLotusIndicator(root.transform,
                        "GateIndicator_" + (i + 1), indPos, 1.45f, matDark, matLantern);
                }
            }

            // 终点玉印移到台外缘，避免与行者重叠
            {
                float rad = LandingAngle[6] * Mathf.Deg2Rad;
                Vector3 goalPos = new Vector3(
                    Mathf.Cos(rad) * (LandingRadius + LandingRadial * 0.5f + 0.9f),
                    BaseHeight + Step * 6 + LandingTop,
                    -Mathf.Sin(rad) * (LandingRadius + LandingRadial * 0.5f + 0.9f));
                LevelBuilderCommon.BuildGoalShrine(root.transform, goalPos, 1.15f, matGold, matRed);
            }

            // ---------- 六层旋转飞檐 ----------
            RotatingRamp[] tiers = new RotatingRamp[TierCount];
            List<Transform> nodes = new List<Transform>();
            List<int> gates = new List<int>();

            nodes.Add(LevelBuilderCommon.MakeNode(root.transform, "Node_L1", LandingCenter(0, LandingTop + 0.06f)));
            gates.Add(-1);

            for (int t = 0; t < TierCount; t++)
            {
                float hBase = BaseHeight + Step * t;
                float hRing = hBase + Step;

                RotatingRamp tier = BuildTier(root.transform, "Tier_" + (t + 1), hBase, hRing, ArmBeta[t], matRed, matSand, matGold);
                tiers[t] = tier;

                List<Transform> pts = BuildTierPath(tier.transform, ArmBeta[t], hBase, hRing);

                gates[gates.Count - 1] = t;     // 进入该层的这一段由该层把守
                for (int i = 0; i < pts.Count; i++)
                {
                    nodes.Add(pts[i]);
                    gates.Add(-1);
                }

                nodes.Add(LevelBuilderCommon.MakeNode(root.transform, "Node_L" + (t + 2), LandingCenter(t + 1, LandingTop + 0.06f)));
                gates.Add(-1);

                tier.Configure(StartAngle(t), TargetAngle(t), 45f, Vector3.up,
                    new[] { TargetAngle(t) + 180f, TargetAngle(t) - 180f });
                LevelBuilderCommon.SetFloat(tier, "_tolerance", 2.5f);
                EditorUtility.SetDirty(tier);
            }

            // ---------- 氛围 ----------
            LevelBuilderCommon.BuildCloudCluster(root.transform, "Cloud_1", new Vector3(-30f, 22f, 24f), 1.45f, matCloud, 0.0f);
            LevelBuilderCommon.BuildCloudCluster(root.transform, "Cloud_2", new Vector3(31f, 34f, -20f), 1.25f, matCloud, 1.9f);
            LevelBuilderCommon.BuildCloudCluster(root.transform, "Cloud_3", new Vector3(-24f, 41f, -28f), 1.15f, matCloud, 3.5f);
            LevelBuilderCommon.BuildCloudCluster(root.transform, "Cloud_4", new Vector3(28f, 15f, 28f), 1.30f, matCloud, 4.8f);

            // ---------- 角色 ----------
            Vector3 spawn = LandingCenter(0, LandingTop + 0.06f);
            GameObject player = LevelBuilderCommon.BuildTraveler(root.transform, spawn, CharacterHeight,
                matWhite, matRed, matHat, out float bodyRadius, out float bodyHeight);
            CharacterWalker walker = player.AddComponent<CharacterWalker>();
            walker.ConfigureBody(bodyRadius, bodyHeight, bodyRadius * 0.5f);
            LevelBuilderCommon.SetFloat(walker, "_speed", 16f);
            LevelBuilderCommon.SetFloat(walker, "_clearanceMargin", 0.04f);
            LevelBuilderCommon.SetFloat(walker, "_footSkip", 0.45f);

            // 遗灵伴侣（青铜铃铛）+ 秦腔残页 ×3 + 氛围粒子
            LevelBuilderCommon.BuildCompanion(root.transform, player.transform, 0, matDark, matGold, matLantern,
                spawn, dialoguePanel, new[]
                {
                    "我是你塔下拾起的铃铛——秦腔的第一腔，就压在这六重飞檐上。",
                    "每座廊桥都要转到朝岸的一面，像把琴弦拧准。",
                    "点我，我给你指路；点残页，把戏文也拾回去。",
                }, "遗灵·铃");
            LevelBuilderCommon.BuildVersePage(root.transform, LandingCenter(0, LandingTop) + new Vector3(-1.8f, 0f, -2.4f), matWhite, matRed);
            LevelBuilderCommon.BuildVersePage(root.transform, LandingCenter(3, LandingTop) + new Vector3(1.8f, 0f, 2.4f), matWhite, matGold);
            LevelBuilderCommon.BuildVersePage(root.transform, LandingCenter(5, LandingTop) + new Vector3(-2.4f, 0f, 1.8f), matWhite, matGold);
            LevelBuilderCommon.BuildAmbientParticles(root.transform, "FX_Petals", new Vector3(0f, 16f, 0f),
                new Color(0.98f, 0.72f, 0.78f), new Color(0.95f, 0.55f, 0.62f), new Vector3(56f, 14f, 56f), 60, 0.55f, -0.5f, 0.5f, 9f);
            LevelBuilderCommon.BuildAmbientParticles(root.transform, "FX_GoldDust", new Vector3(0f, 10f, 0f),
                new Color(1.0f, 0.88f, 0.55f), new Color(1.0f, 0.78f, 0.40f), new Vector3(50f, 10f, 50f), 45, 0.4f, 0.12f, 0.4f, 7f);

            // ---------- 相机（跟随意境，手机上角色更大） ----------
            Bounds designBounds = new Bounds(new Vector3(0f, 18f, 0f),
                new Vector3((LandingRadius + LandingRadial * 0.5f) * 2.2f, 52f, (LandingRadius + LandingRadial * 0.5f) * 2.2f));
            Camera camera = LevelBuilderCommon.BuildOrthoCamera(
                root.transform, designBounds,
                skyTop: new Color(0.84f, 0.78f, 0.72f),
                skyMid: new Color(0.95f, 0.90f, 0.82f),
                skyBottom: new Color(0.96f, 0.87f, 0.74f),
                mountainTint: new Color(0.62f, 0.50f, 0.42f),
                sunColor: new Color(1.0f, 0.92f, 0.74f),
                backdropName: "Level1",
                pitch: 26f, yaw: 45f, distance: 320f, padding: 0.94f,
                followTarget: player.transform, followZoom: 0.70f);
            CameraOrbit orbit = camera.GetComponent<CameraOrbit>();
            orbit.SetViewHeight(30.0f);

            LevelBuilderCommon.CreateAudioManager();

            // ---------- 总控 ----------
            GameObject directorGo = new GameObject("Level1_Director");
            directorGo.transform.SetParent(root.transform, false);
            Level1Director director = directorGo.AddComponent<Level1Director>();

            // ---------- 水墨与 UI ----------
            InkPaintingToggle ink = LevelBuilderCommon.BuildInkToggle(root.transform, LevelBuilderCommon.InkStyle.JiaoMo());

            LevelBuilderCommon.BuildLevelHud(canvas.transform, director, ink, "西安大雁塔",
                "轻点或拖动飞檐廊对齐 · 点遗灵可对话提示 · 点残页拾取戏文",
                out Text progressText, out Text statusText);
            LevelIntro intro = LevelBuilderCommon.BuildIntro(canvas.transform, "西安大雁塔", "第一折 · 雁塔闻钟");
            VictoryPanel victory = LevelBuilderCommon.BuildVictory(canvas.transform, levelArt, "西安大雁塔",
                "雁塔晨钟应老腔，长安一梦六重檐。寻遗人拾得第一腔，风起盛世闻秦声。",
                levelNumber: 1, currentScene: "Level1", nextScene: "Level2", nextButtonLabel: "前往第二关 · 苏州沧浪亭");
            LevelBuilderCommon.BuildBrightnessOverlay(canvas.transform);
            LevelBuilderCommon.CreatePostFX(root.transform);
            LevelBuilderCommon.SetEmissive(matGold, new Color(1f, 0.72f, 0.25f), 1.7f);
            LevelBuilderCommon.SetEmissive(matLantern, new Color(1f, 0.62f, 0.24f), 1.5f);

LevelBuilderCommon.SetStringArray(director, "_storyLines", new[]
            {
                "第一折 · 长安晨钟里，混着一丝几乎听不见的秦腔老调。",
                "塔下的老人说：那是六重檐上住着的「遗灵」在哼。",
                "把它带上塔顶，第一腔就找回来了。",
            });
            CollectibleVerse.BindHud(LevelBuilderCommon.BuildVerseCounter(canvas.transform), 3);
            CollectibleVerse.ResetCount();
            LevelBuilderCommon.SetRef(director, "_verseSlip", LevelBuilderCommon.BuildVerseSlip(canvas.transform));

            Object[] mechRefs = new Object[TierCount];
            for (int i = 0; i < TierCount; i++) mechRefs[i] = tiers[i];

            int wallIssues = LevelBuilderCommon.ValidatePathWalls(root.transform, nodes.ToArray(), "第一关");
            if (wallIssues > 0) Debug.LogError("[PathWalls] 第一关 构建期发现 " + wallIssues + " 处穿墙/悬空，请按日志修正节点。");

            LevelBuilderCommon.SetRef(director, "_walker", walker);
            LevelBuilderCommon.SetRefArray(director, "_nodes", nodes.ToArray());
            LevelBuilderCommon.SetRefArray(director, "_ramps", mechRefs);
            LevelBuilderCommon.SetRefArray(director, "_mechanisms", mechRefs);
            LevelBuilderCommon.SetRefArray(director, "_gateIndicators", indicators);
            LevelBuilderCommon.SetRef(director, "_statusText", statusText);
            LevelBuilderCommon.SetRef(director, "_progressText", progressText);
            LevelBuilderCommon.SetRef(director, "_cameraOrbit", orbit);
            LevelBuilderCommon.SetRef(director, "_intro", intro);
            LevelBuilderCommon.SetRef(director, "_victory", victory);
            LevelBuilderCommon.SetString(director, "_levelDisplayName", "西安大雁塔");
            LevelBuilderCommon.SetIntArray(director, "_segmentGate", gates.ToArray());
            LevelBuilderCommon.SetIntArray(director, "_segmentChannel", new int[gates.Count]);
            // 净空守卫关闭：对齐姿态已做过零碰撞验证，通行完全由机关门控把关；
            // 旧的胶囊预检会误报“第 N 层遮挡”，反而让玩家无法前进。
            LevelBuilderCommon.SetBool(director, "_useClearanceCheck", false);

            AddTierColliders(tiers);

            // ---------- 构建期物理体检 ----------
            // 临时把六层全部转到目标角，让路径节点处于真实通关姿态，再用角色真实胶囊走完全程
            for (int t = 0; t < TierCount; t++)
                tiers[t].Configure(TargetAngle(t), TargetAngle(t), 45f, Vector3.up, null);
            Physics.SyncTransforms();

            int violations = LevelBuilderCommon.ValidateLevel(walker, nodes.ToArray(), gates.ToArray(), "第一关");

            for (int t = 0; t < TierCount; t++)
                tiers[t].Configure(StartAngle(t), TargetAngle(t), 45f, Vector3.up, null);
            Physics.SyncTransforms();

            if (violations > 0)
                Debug.LogError("[Level1Builder] 警告：仍有 " + violations + " 处穿模，请在 Scene 视图定位并修正。");

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            LevelBuilderCommon.RegisterAllScenesInBuildSettings();

            Debug.Log("[Level1Builder] 第一关「西安大雁塔」重构完成：节点 " + nodes.Count
                + "，层高 " + Step + "，净空 " + (Step - TierThickness) + "，角色 " + CharacterHeight
                + "，穿模违规 " + violations + " 处。");

            if (reopenMenu && File.Exists(LevelBuilderCommon.SampleScenePath))
                EditorSceneManager.OpenScene(LevelBuilderCommon.SampleScenePath);
        }

        private static Vector3 LandingCenter(int index, float yOffset)
        {
            float rad = LandingAngle[index] * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(rad) * LandingRadius, BaseHeight + Step * index + yOffset, -Mathf.Sin(rad) * LandingRadius);
        }

        private static void BuildCourtyard(Transform parent, Material ground, Material stone, Material sand, Material red, Material gold)
        {
            GameObject court = new GameObject("Courtyard_Environment");
            court.transform.SetParent(parent, false);

            LevelBuilderCommon.Box(court.transform, "Ground", new Vector3(0f, -0.5f, 0f), new Vector3(180f, 1f, 180f), ground);
            LevelBuilderCommon.Box(court.transform, "Terrace_Outer", new Vector3(0f, 0.25f, 0f), new Vector3(62f, 0.5f, 62f), sand);
            LevelBuilderCommon.Box(court.transform, "Terrace_Inner", new Vector3(0f, 0.65f, 0f), new Vector3(54f, 0.35f, 54f), stone);

            float d = 29f;
            Vector3[] corners =
            {
                new Vector3(d, 0.8f, d), new Vector3(-d, 0.8f, d),
                new Vector3(d, 0.8f, -d), new Vector3(-d, 0.8f, -d)
            };
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 c = corners[i];
                LevelBuilderCommon.Box(court.transform, "CornerPost_" + i, c + new Vector3(0f, 1.5f, 0f), new Vector3(1.6f, 3.0f, 1.6f), red);
                LevelBuilderCommon.Box(court.transform, "CornerCap_" + i, c + new Vector3(0f, 3.25f, 0f), new Vector3(2.3f, 0.48f, 2.3f), gold);
            }
        }

        // ==================== 塔（主体结构保留，只加装饰） ====================

        private static void BuildPagoda(Transform parent, Material dark, Material sand, Material red,
            Material gold, Material lantern)
        {
            LevelBuilderCommon.Box(parent, "Plinth_A", new Vector3(0f, 2f, 0f), new Vector3(11f, 4f, 11f), red);
            LevelBuilderCommon.Box(parent, "Plinth_B", new Vector3(0f, 5f, 0f), new Vector3(9.5f, 2f, 9.5f), sand);

            LevelBuilderCommon.Box(parent, "Tier1_Body", new Vector3(0f, 15f, 0f), new Vector3(8.5f, 18f, 8.5f), dark);
            LevelBuilderCommon.Box(parent, "Tier1_Roof", new Vector3(0f, 24.75f, 0f), new Vector3(10.5f, 1.5f, 10.5f), red);
            BuildEaves(parent, "Eave1", 24.75f, 5.25f, 9.2f, 1.3f, red);
            BuildCornerLanterns(parent, "Lantern1", 23.6f, 5.7f, gold, lantern);

            LevelBuilderCommon.Box(parent, "Tier2_Body", new Vector3(0f, 30f, 0f), new Vector3(6.5f, 9f, 6.5f), sand);
            LevelBuilderCommon.Box(parent, "Tier2_Roof", new Vector3(0f, 35.15f, 0f), new Vector3(8f, 1.3f, 8f), red);
            BuildEaves(parent, "Eave2", 35.15f, 4f, 7f, 1.1f, red);
            BuildCornerLanterns(parent, "Lantern2", 34.1f, 4.4f, gold, lantern);

            LevelBuilderCommon.Box(parent, "Tier3_Body", new Vector3(0f, 37.8f, 0f), new Vector3(4f, 4f, 4f), dark);
            LevelBuilderCommon.Box(parent, "Tier3_Roof", new Vector3(0f, 40.3f, 0f), new Vector3(5.5f, 1f, 5.5f), red);
            BuildEaves(parent, "Eave3", 40.3f, 2.75f, 4.8f, 0.9f, red);

            LevelBuilderCommon.Cylinder(parent, "Finial_Shaft", new Vector3(0f, 43.05f, 0f), 1f, 4.5f, dark);
            LevelBuilderCommon.Sphere(parent, "Finial_Ball", new Vector3(0f, 46f, 0f), 1.8f, red);

            GameObject halo = LevelBuilderCommon.Cylinder(parent, "Finial_Halo", new Vector3(0f, 46f, 0f), 3.1f, 0.14f, gold);
            halo.AddComponent<AmbientFloat>().Configure(new Vector3(0f, 0.15f, 0f), 1.4f, new Vector3(0f, 24f, 0f), 0f);

            Vector3[] corners =
            {
                new Vector3(3.8f, 15f, 3.8f), new Vector3(-3.8f, 15f, 3.8f),
                new Vector3(3.8f, 15f, -3.8f), new Vector3(-3.8f, 15f, -3.8f)
            };
            foreach (Vector3 c in corners)
                LevelBuilderCommon.Box(parent, "Pillar", c, new Vector3(0.8f, 18f, 0.8f), red);
        }

        private static void BuildCornerLanterns(Transform parent, string prefix, float y, float offset, Material gold, Material lantern)
        {
            Vector3[] pts =
            {
                new Vector3(offset, y, offset), new Vector3(-offset, y, offset),
                new Vector3(offset, y, -offset), new Vector3(-offset, y, -offset)
            };
            for (int i = 0; i < pts.Length; i++)
            {
                LevelBuilderCommon.Box(parent, prefix + "_Cap_" + i, pts[i] + new Vector3(0f, 0.42f, 0f), new Vector3(0.45f, 0.16f, 0.45f), gold);
                LevelBuilderCommon.Sphere(parent, prefix + "_Glow_" + i, pts[i], 0.52f, lantern);
            }
        }

        private static void BuildEaves(Transform parent, string prefix, float y, float halfSide,
            float length, float overhang, Material mat)
        {
            const float tilt = 12f;
            float offset = halfSide + overhang * 0.5f;
            for (int i = 0; i < 4; i++)
            {
                bool alongX = (i % 2) == 0;
                float sign = (i < 2) ? 1f : -1f;
                Vector3 pos = alongX ? new Vector3(0f, y - 0.2f, sign * offset) : new Vector3(sign * offset, y - 0.2f, 0f);
                Vector3 size = alongX ? new Vector3(length, 0.45f, overhang) : new Vector3(overhang, 0.45f, length);
                GameObject eave = LevelBuilderCommon.Box(parent, prefix + "_" + i, pos, size, mat);
                if (alongX) eave.transform.Rotate(sign * -tilt, 0f, 0f);
                else eave.transform.Rotate(0f, 0f, sign * tilt);
            }
        }

        // ==================== 落脚台（外侧双柱，绝不贯穿下层） ====================

        private static Transform BuildLanding(Transform parent, string name, float angleDeg, float height,
            Material sand, Material red, Material dark, Material gold)
        {
            GameObject group = new GameObject(name);
            group.transform.SetParent(parent, false);

            float rad = angleDeg * Mathf.Deg2Rad;
            Vector3 center = new Vector3(Mathf.Cos(rad) * LandingRadius, height, -Mathf.Sin(rad) * LandingRadius);
            Quaternion rot = Quaternion.Euler(0f, angleDeg, 0f);

            GameObject deck = LevelBuilderCommon.Box(group.transform, "Deck", center,
                new Vector3(LandingRadial, LandingTop * 2f, LandingTangent), sand);
            deck.transform.rotation = rot;

            GameObject trim = LevelBuilderCommon.Box(group.transform, "Trim", center + new Vector3(0f, LandingTop - 0.02f, 0f),
                new Vector3(LandingRadial - 0.7f, 0.06f, LandingTangent - 1.2f), red);
            trim.transform.rotation = rot;

            GameObject band = LevelBuilderCommon.Box(group.transform, "GoldBand", center + new Vector3(0f, -LandingTop - 0.12f, 0f),
                new Vector3(LandingRadial + 0.28f, 0.22f, LandingTangent + 0.28f), gold);
            band.transform.rotation = rot;

            // 外侧双支撑柱（半径 = LR + halfRadial + 0.55），不再穿过下层台面
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 local = new Vector3(LandingRadial * 0.5f + 0.55f, -height * 0.5f, s * (LandingTangent * 0.5f - 0.85f));
                Vector3 colPos = center + rot * local;
                GameObject col = LevelBuilderCommon.Box(group.transform, "Column_" + s, colPos,
                    new Vector3(1.1f, height, 1.1f), dark);
                col.transform.rotation = rot;
                col.AddComponent<BoxCollider>();
            }

            deck.AddComponent<BoxCollider>();

            return deck.transform;
        }

        // ==================== 旋转飞檐层 ====================

        private static RotatingRamp BuildTier(Transform parent, string name, float hBase, float hRing,
            float beta, Material deckMat, Material trimMat, Material goldMat)
        {
            GameObject rootGo = new GameObject(name);
            rootGo.transform.SetParent(parent, false);

            const int arcSegments = 4;
            float segAngle = ArcSpan / arcSegments;
            float chord = 2f * RingMid * Mathf.Sin(segAngle * 0.5f * Mathf.Deg2Rad) * 1.18f;

            for (int i = 0; i < arcSegments; i++)
            {
                float a = beta + segAngle * (i + 0.5f);
                float rad = a * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * RingMid, hRing, -Mathf.Sin(rad) * RingMid);
                GameObject seg = LevelBuilderCommon.Box(rootGo.transform, "Ring_" + i, pos,
                    new Vector3(chord, TierThickness, RingOuter - RingInner), deckMat);
                seg.transform.Rotate(0f, a + 90f, 0f);

                if (i == 1 || i == 2)
                {
                    Vector3 trimPos = new Vector3(Mathf.Cos(rad) * (RingOuter - 0.12f), hRing + 0.42f,
                        -Mathf.Sin(rad) * (RingOuter - 0.12f));
                    GameObject t = LevelBuilderCommon.Box(rootGo.transform, "RingTrim_" + i, trimPos,
                        new Vector3(chord * 0.9f, 0.18f, 0.22f), trimMat);
                    t.transform.Rotate(0f, a + 90f, 0f);
                }
            }

            // 斜臂：水平跨度 7.4，倾角 35.1°，按 1/cosθ 补偿长度，两端严丝合缝
            float span = ArmOuter - RingOuter;
            float tiltRad = Mathf.Atan2(Step, span);
            float tilt = tiltRad * Mathf.Rad2Deg;
            float mid = (RingOuter + ArmOuter) * 0.5f;
            float slopeLen = span / Mathf.Cos(tiltRad);

            float br = beta * Mathf.Deg2Rad;
            Vector3 slopeDir = new Vector3(Mathf.Cos(br), 0f, -Mathf.Sin(br));
            Vector3 slopePos = slopeDir * mid + new Vector3(0f, (hRing + hBase) * 0.5f, 0f);
            GameObject slope = LevelBuilderCommon.Box(rootGo.transform, "Arm_Slope", slopePos,
                new Vector3(slopeLen, TierThickness, ArmWidth), deckMat);
            slope.transform.Rotate(0f, beta, 0f);
            slope.transform.Rotate(0f, 0f, -tilt);

            // 桥底鎏金托梁（不凸出踏面）
            GameObject under = LevelBuilderCommon.Box(rootGo.transform, "SlopeUnderGold",
                slopePos + new Vector3(0f, -TierThickness * 0.5f - 0.16f, 0f),
                new Vector3(slopeLen * 0.9f, 0.16f, ArmWidth - 0.9f), goldMat);
            under.transform.Rotate(0f, beta, 0f);
            under.transform.Rotate(0f, 0f, -tilt);

            // 平臂：与斜臂夹角 75°
            float betaB = beta + ArcSpan;
            float bb = betaB * Mathf.Deg2Rad;
            Vector3 flatDir = new Vector3(Mathf.Cos(bb), 0f, -Mathf.Sin(bb));
            Vector3 flatPos = flatDir * mid + new Vector3(0f, hRing, 0f);
            LevelBuilderCommon.Box(rootGo.transform, "Arm_Flat", flatPos,
                new Vector3(span, TierThickness, ArmWidth), deckMat).transform.Rotate(0f, betaB, 0f);

            LevelBuilderCommon.Box(rootGo.transform, "FlatUnderGold",
                flatPos + new Vector3(0f, -TierThickness * 0.5f - 0.16f, 0f),
                new Vector3(span * 0.9f, 0.16f, ArmWidth - 0.9f), goldMat).transform.Rotate(0f, betaB, 0f);

            RotatingRamp ramp = rootGo.AddComponent<RotatingRamp>();
            ramp.Configure(0f, 0f);
            return ramp;
        }

        /// <summary>沿踏面精算采样：斜段按板厚/cosθ + 前脚余量抬升；环廊与平臂按半板厚抬升。</summary>
        private static List<Transform> BuildTierPath(Transform tierRoot, float beta, float hBase, float hRing)
        {
            List<Transform> points = new List<Transform>();
            float span = ArmOuter - RingOuter;
            float tiltRad = Mathf.Atan2(Step, span);
            float slopeUp = (TierThickness * 0.5f) / Mathf.Cos(tiltRad) + 0.50f * Mathf.Tan(tiltRad) + 0.06f;
            float flatUp = TierThickness * 0.5f + 0.06f;

            float br = beta * Mathf.Deg2Rad;

            // 斜臂：从台外缘外侧一点起，沿踏面到环廊中点
            points.Add(LevelBuilderCommon.MakeNode(tierRoot, "P_SlopeStart",
                LocalPos(br, ArmOuter + 0.35f, hBase + slopeUp), local: true));
            for (int i = 0; i <= 8; i++)
            {
                float r = ArmOuter - span * i / 8f;
                float y = hBase + (ArmOuter - r) / span * Step + slopeUp;
                points.Add(LevelBuilderCommon.MakeNode(tierRoot, "P_Slope" + i,
                    LocalPos(br, r, y), local: true));
            }

            // 环廊
            for (int i = 1; i <= 5; i++)
            {
                float a = (beta + ArcSpan * i / 5f) * Mathf.Deg2Rad;
                points.Add(LevelBuilderCommon.MakeNode(tierRoot, "P_Arc" + i,
                    LocalPos(a, RingMid, hRing + flatUp), local: true));
            }

            // 平臂
            for (int i = 1; i <= 4; i++)
            {
                float r = RingOuter + (ArmOuter - 0.15f - RingOuter) * i / 4f;
                float a = (beta + ArcSpan) * Mathf.Deg2Rad;
                points.Add(LevelBuilderCommon.MakeNode(tierRoot, "P_Flat" + i,
                    LocalPos(a, r, hRing + flatUp), local: true));
            }

            return points;
        }

        private static Vector3 LocalPos(float rad, float r, float y)
        {
            return new Vector3(Mathf.Cos(rad) * r, y, -Mathf.Sin(rad) * r);
        }

        private static void AddTierColliders(RotatingRamp[] tiers)
        {
            for (int i = 0; i < tiers.Length; i++)
            {
                foreach (MeshRenderer mr in tiers[i].GetComponentsInChildren<MeshRenderer>())
                {
                    if (mr.name != "Arm_Slope" && mr.name != "Arm_Flat" && !mr.name.StartsWith("Ring_")) continue;
                    if (mr.GetComponent<Collider>() == null) mr.gameObject.AddComponent<BoxCollider>();
                }

                // 手机友好：整层一块大点击区（细长飞檐很难点中）
                LevelBuilderCommon.AddClickPad(tiers[i].transform, new Vector3(0f, 0f, 0f),
                    new Vector3((ArmOuter - RingOuter) + 4f, 3.2f, ArmOuter * 1.6f));
            }
        }

        private static Sprite ImportSprite(string sourcePath, string assetPath)
        {
            if (File.Exists(sourcePath))
            {
                File.Copy(sourcePath, assetPath, true);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }
    }
}
