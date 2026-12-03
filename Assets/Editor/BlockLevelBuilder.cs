using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Xunyi.Level;

namespace Xunyi.EditorTools
{
    /// <summary>
    /// 「块 + 连接」关卡构建器（参考开源 Qube-JS-Game 的 block / connection 模型）。
    ///
    /// 关键约定：
    /// 1. 只声明落脚块（平台）的位置与尺寸；
    /// 2. 机关几何全部由「两端块」推导——转盘半径、栈道长度、渡船停点、浮石位置都不手写；
    /// 3. 路径由连接图生成：块 → 机关随动节点 → 块；
    /// 4. 构建期自检：连接间距、落差、机关扫掠范围一旦不满足就报错并指名道姓。
    /// 这样「路径穿过墙/悬空」这类问题在构建时就会被拦下，而不是玩家撞上去才发现。
    /// </summary>
    public class BlockLevelBuilder
    {
        public class Block
        {
            public string Name;
            public Vector3 Center;      // 块中心（顶面 = Center.y + Size.y * 0.5）
            public Vector3 Size;
            public Transform Node;       // 站立点（块顶面中心）
        }

        public class Conn
        {
            public string Name;
            public int MechIndex = -1;                  // -1 = 固定连接（石阶）
            public Transform[] PathNodes = new Transform[0];
            public int EntryCh, ExitCh;                 // 进入段 / 离开段 的通道
            public PuzzleMechanism Mech;
        }

        public readonly Transform Root;
        private readonly List<Block> _blocks = new List<Block>();
        private readonly List<Conn> _conns = new List<Conn>();
        private readonly List<PuzzleMechanism> _mechs = new List<PuzzleMechanism>();
        private readonly List<PathLinkIndicator> _indicators = new List<PathLinkIndicator>();
        private readonly List<(Transform node, int gate, int ch)> _path = new List<(Transform, int, int)>();

        public IReadOnlyList<PuzzleMechanism> Mechanisms => _mechs;
        public IReadOnlyList<PathLinkIndicator> Indicators => _indicators;
        public List<Transform> Nodes { get; private set; } = new List<Transform>();
        public List<int> Gates { get; private set; } = new List<int>();
        public List<int> Channels { get; private set; } = new List<int>();

        public BlockLevelBuilder(Transform root) { Root = root; }

        // ---------------------------------------------------------------- 块

        public Block AddBlock(string name, Vector3 center, Vector3 size, Material deck, Material trim, Material support)
        {
            Block b = new Block { Name = name, Center = center, Size = size };

            GameObject go = new GameObject(name);
            go.transform.SetParent(Root, false);
            go.transform.position = center;

            LevelBuilderCommon.Box(go.transform, "Deck", Vector3.zero, size, deck, local: true).AddComponent<BoxCollider>();
            LevelBuilderCommon.Box(go.transform, "Trim", new Vector3(0f, -size.y * 0.56f, 0f),
                new Vector3(size.x + 0.35f, 0.30f, size.z + 0.35f), trim, local: true);
            float h = Mathf.Max(0.8f, center.y);
            LevelBuilderCommon.Box(go.transform, "Support", new Vector3(0f, -center.y * 0.5f - 0.4f, 0f),
                new Vector3(Mathf.Min(size.x * 0.58f, 3.6f), h, Mathf.Min(size.z * 0.58f, 3.6f)), support, local: true);

            b.Node = LevelBuilderCommon.MakeNode(go.transform, "Stand_" + name, new Vector3(0f, size.y * 0.5f, 0f), local: true);
            _blocks.Add(b);
            return b;
        }

        public Block BlockAt(int index) => _blocks[index];

        // ---------------------------------------------------------------- 几何工具

        private static Vector3 Dir(Block a, Block b)
        {
            Vector3 d = b.Center - a.Center;
            d.y = 0f;
            return d.sqrMagnitude < 0.0001f ? Vector3.right : d.normalized;
        }

        /// <summary>块沿方向 d 的半宽（支撑函数）。</summary>
        private static float HalfAlong(Block a, Vector3 d)
            => Mathf.Abs(d.x) * a.Size.x * 0.5f + Mathf.Abs(d.z) * a.Size.z * 0.5f;

        /// <summary>让局部 +X 指向 d 的偏航角（Unity yaw：+X → (cosθ, 0, -sinθ)）。</summary>
        private static float YawOf(Vector3 d) => Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg;

        private static float Top(Block b) => b.Center.y + b.Size.y * 0.5f;

        private void Report(string level, string msg, Object ctx = null)
        {
            Debug.LogError("[BlockLevel] " + level + " · " + msg, ctx);
        }

        // ---------------------------------------------------------------- 连接：旋转桥

        /// <summary>
        /// 旋转桥：桥身架在两台之间的枢轴上，转到位才搭上两台（与第一、二关同一套操作直觉）。
        /// 几何由两端块推导：桥长 = 间隙/2 - 余量，桥两端与台沿各留一个可跨越的小缺口，
        /// 桥身扫掠半径小于台座间隙，旋转时绝不与台座相交。
        /// </summary>
        public Conn AddSwing(string name, int ai, int bi, Material deckMat, Material railMat, Material goldMat, string level)
        {
            Block a = _blocks[ai];
            Block b = _blocks[bi];
            Vector3 d = Dir(a, b);
            float dist = Vector3.Distance(new Vector3(a.Center.x, 0f, a.Center.z), new Vector3(b.Center.x, 0f, b.Center.z));
            float gap = dist - HalfAlong(a, d) - HalfAlong(b, d);

            float half = gap * 0.5f - 0.85f;           // 桥的半长：两端各留 0.85 的缺口
            if (half < 1.6f)
            {
                Report(level, "旋转桥「" + name + "」两台太近（间隙 " + gap.ToString("F2") + "），请拉开到 4.3 单位以上");
                half = 1.6f;
            }
            if (Mathf.Abs(Top(a) - Top(b)) > 0.35f)
                Report(level, "旋转桥「" + name + "」两端台面高度不等，请对齐");

            Vector3 pivot = (a.Center + b.Center) * 0.5f;
            pivot.y = Top(a);
            float yaw = YawOf(d);                     // 桥沿 A→B 方向

            Transform[] nodes;
            RotatingRamp ramp = LevelBuilderCommon.BuildSwingBridge(Root, name, pivot, half, 3.2f,
                yaw + 90f, yaw, deckMat, railMat, goldMat, out nodes);

            // 路径节点放在桥的两端外沿（BuildSwingBridge 默认内缩 0.5），让跨台更顺
            Transform endA = LevelBuilderCommon.MakeNode(ramp.transform, "P_EndA", new Vector3(-half, 0.46f, 0f), local: true);
            Transform endB = LevelBuilderCommon.MakeNode(ramp.transform, "P_EndB", new Vector3(half, 0.46f, 0f), local: true);

            Conn conn = new Conn { Name = name, MechIndex = _mechs.Count, EntryCh = 0, ExitCh = 0, Mech = ramp };
            conn.PathNodes = new[] { endA, endB };
            _mechs.Add(ramp);
            _conns.Add(conn);

            Vector3 posA = pivot + d * (-half);
            Vector3 posB = pivot + d * (half);
            CheckStep(level, name, a, posA);
            CheckStep(level, name, b, posB);
            return conn;
        }

        // ---------------------------------------------------------------- 连接：旋转圆台

        /// <summary>旋转圆台：石盘带着行者从一侧转到另一侧。通道 1 = 靠来台，通道 0 = 靠去台。</summary>
        public Conn AddTurntable(string name, int ai, int bi, Material discMat, Material trimMat, Material goldMat, string level)
        {
            Block a = _blocks[ai];
            Block b = _blocks[bi];
            Vector3 d = Dir(a, b);
            float dist = Vector3.Distance(new Vector3(a.Center.x, 0f, a.Center.z), new Vector3(b.Center.x, 0f, b.Center.z));
            float gap = dist - HalfAlong(a, d) - HalfAlong(b, d);

            float radius = Mathf.Min(2.6f, gap * 0.5f - 0.55f);
            if (radius < 1.1f)
            {
                Report(level, "圆台「" + name + "」两台间距过近（间隙 " + gap.ToString("F2") + "），请拉开至少 3.4 单位");
                radius = 1.1f;
            }
            if (Mathf.Abs(Top(a) - Top(b)) > 0.35f)
                Report(level, "圆台「" + name + "」两端台面高度不等（" + Top(a).ToString("F2") + " / " + Top(b).ToString("F2") + "），请对齐");

            Vector3 c = (a.Center + b.Center) * 0.5f;
            c.y = Top(a) - 0.42f;

            float thetaA = YawOf(a.Center - c);
            float thetaB = thetaA + 180f;

            GameObject go = new GameObject(name);
            go.transform.SetParent(Root, false);
            go.transform.position = c;
            LevelBuilderCommon.Cylinder(go.transform, "Disc", Vector3.zero, radius * 2f, 0.8f, discMat, local: true);
            LevelBuilderCommon.Cylinder(go.transform, "Rim", new Vector3(0f, 0.38f, 0f), radius * 2.04f, 0.10f, goldMat, local: true);
            LevelBuilderCommon.Cylinder(go.transform, "Hub", new Vector3(0f, 0.46f, 0f), 1.2f, 0.3f, goldMat, local: true);
            LevelBuilderCommon.AddBoxCollidersToChildren(go.transform, new[] { "Disc" });

            Transform rim = LevelBuilderCommon.MakeNode(go.transform, "P_Rim", new Vector3(radius - 0.45f, 0.46f, 0f), local: true);

            RotatingRamp ramp = go.AddComponent<RotatingRamp>();
            ramp.Configure(thetaA + 90f, thetaB, 45f, Vector3.up, new[] { thetaA });
            LevelBuilderCommon.SetFloat(ramp, "_tolerance", 4f);
            EditorUtility.SetDirty(ramp);

            Conn conn = new Conn { Name = name, MechIndex = _mechs.Count, EntryCh = 1, ExitCh = 0, Mech = ramp };
            conn.PathNodes = new[] { rim };
            _mechs.Add(ramp);
            _conns.Add(conn);

            // 连接自检：节点在「朝来台」与「朝去台」两个姿态下到两端站立点的距离
            float nodeR = radius - 0.45f;
            Vector3 nodeAtA = c + new Vector3(Mathf.Cos(thetaA * Mathf.Deg2Rad), 0f, -Mathf.Sin(thetaA * Mathf.Deg2Rad)) * nodeR;
            Vector3 nodeAtB = c + new Vector3(Mathf.Cos(thetaB * Mathf.Deg2Rad), 0f, -Mathf.Sin(thetaB * Mathf.Deg2Rad)) * nodeR;
            CheckStep(level, name, a, nodeAtA);
            CheckStep(level, name, b, nodeAtB);
            return conn;
        }

        // ---------------------------------------------------------------- 连接：竖直悬臂（Qube L1 的做法）

        /// <summary>
        /// 竖直悬臂：悬臂绕水平轴在立面内摆动，放平时才架通两座等高台地。
        /// 直接对应开源 Qube-JS-Game 第一关的 `rotation(θ, 0, 0, -1)` 可动段。
        /// </summary>
        public Conn AddVerticalArm(string name, int ai, int bi, Material deckMat, Material railMat, Material goldMat, string level)
        {
            Block a = _blocks[ai];
            Block b = _blocks[bi];
            Vector3 d = Dir(a, b);
            float dist = Vector3.Distance(new Vector3(a.Center.x, 0f, a.Center.z), new Vector3(b.Center.x, 0f, b.Center.z));
            float gap = dist - HalfAlong(a, d) - HalfAlong(b, d);

            // 枢轴在 A 台沿内 0.2，到 B 台沿的水平距离 = 间隙 + 0.2；臂长再留 0.6 的搭接量
            float length = Mathf.Max(2.2f, gap + 0.8f);
            if (Mathf.Abs(Top(a) - Top(b)) > 0.35f)
                Report(level, "悬臂「" + name + "」两端台面必须等高（" + Top(a).ToString("F2") + " / " + Top(b).ToString("F2") + "）");

            Vector3 pivot = a.Center + d * (HalfAlong(a, d) - 0.2f);
            pivot.y = Top(a) - 0.35f;

            Transform[] nodes;
            RotatingRamp ramp = LevelBuilderCommon.BuildVerticalArm(Root, name, pivot, YawOf(d), length, 2.6f,
                deckMat, railMat, goldMat, out nodes);

            Conn conn = new Conn { Name = name, MechIndex = _mechs.Count, EntryCh = 0, ExitCh = 0, Mech = ramp };
            conn.PathNodes = nodes;
            _mechs.Add(ramp);
            _conns.Add(conn);

            Vector3 tipWorld = pivot + d * (length - 0.35f);
            tipWorld.y = Top(a) + 0.07f;
            CheckStep(level, name, a, tipWorld);
            CheckStep(level, name, b, tipWorld);
            return conn;
        }

        // ---------------------------------------------------------------- 连接：旋转方台（Qube L2 的做法）

        /// <summary>
        /// 旋转方台：中央方台带一根贯通的横臂，45° 起始、轻点转正即接通两侧台地。
        /// 对应开源 Qube-JS-Game 第二关的中央转盘（`rotation(θ,0,1,0)` + 连通索引）。
        /// </summary>
        public Conn AddRotaryPlatform(string name, int blockIndex, float reach, Material deckMat, Material trimMat, Material goldMat, string level)
        {
            Block b = _blocks[blockIndex];
            Vector3 c = b.Center;
            c.y = Top(b) + 0.02f;

            Transform[] nodes;
            RotatingRamp ramp = LevelBuilderCommon.BuildRotaryBar(Root, name, c, reach, trimMat, deckMat, goldMat, out nodes);

            Conn conn = new Conn { Name = name, MechIndex = _mechs.Count, EntryCh = 0, ExitCh = 0, Mech = ramp };
            conn.PathNodes = nodes;
            _mechs.Add(ramp);
            _conns.Add(conn);
            return conn;
        }

        // ---------------------------------------------------------------- 连接：平桥（固定）

        /// <summary>平桥：同高两座台之间的固定桥面（长堤/回廊）。不是机关，始终可通行。</summary>
        public Conn AddWalk(string name, int ai, int bi, float width, Material deckMat, Material railMat, string level)
        {
            Block a = _blocks[ai];
            Block b = _blocks[bi];
            Vector3 d = Dir(a, b);
            float dist = Vector3.Distance(new Vector3(a.Center.x, 0f, a.Center.z), new Vector3(b.Center.x, 0f, b.Center.z));
            float gap = dist - HalfAlong(a, d) - HalfAlong(b, d);

            if (Mathf.Abs(Top(a) - Top(b)) > 0.35f)
                Report(level, "平桥「" + name + "」两端必须等高");

            Vector3 c = (a.Center + b.Center) * 0.5f;
            c.y = Top(a) - 0.22f;

            GameObject go = new GameObject(name);
            go.transform.SetParent(Root, false);
            go.transform.position = c;
            go.transform.rotation = Quaternion.Euler(0f, YawOf(d), 0f);

            float len = Mathf.Max(0.8f, gap + 1.2f);
            LevelBuilderCommon.Box(go.transform, "Deck", Vector3.zero, new Vector3(len, 0.44f, width), deckMat, local: true)
                .AddComponent<BoxCollider>();
            for (int sSide = -1; sSide <= 1; sSide += 2)
                LevelBuilderCommon.Box(go.transform, "Rail_" + sSide, new Vector3(0f, 0.42f, sSide * (width * 0.5f - 0.14f)),
                    new Vector3(len - 0.2f, 0.3f, 0.16f), railMat, local: true);

            Transform mid = LevelBuilderCommon.MakeNode(go.transform, "P_Mid", new Vector3(0f, 0.2f, 0f), local: true);

            Conn conn = new Conn { Name = name, MechIndex = -1, EntryCh = 0, ExitCh = 0, PathNodes = new[] { mid } };
            _conns.Add(conn);
            return conn;
        }

        // ---------------------------------------------------------------- 连接：折纸栈道

        /// <summary>折纸栈道：一段可展开的纸桥，展开后可通行。</summary>
        public Conn AddOrigami(string name, int ai, int bi, Material deckMat, Material hingeMat, Material goldMat, string level)
        {
            Block a = _blocks[ai];
            Block b = _blocks[bi];
            Vector3 d = Dir(a, b);
            float dist = Vector3.Distance(new Vector3(a.Center.x, 0f, a.Center.z), new Vector3(b.Center.x, 0f, b.Center.z));
            float gap = dist - HalfAlong(a, d) - HalfAlong(b, d);

            float length = Mathf.Max(3.0f, gap - 0.3f);
            int segs = Mathf.Max(3, Mathf.RoundToInt(length / 2.2f));
            float segLen = length / segs;

            Vector3 root = a.Center + d * (HalfAlong(a, d) + 0.12f);
            root.y = Top(a) - 0.10f;

            Transform[] nodes;
            OrigamiBridge bridge = LevelBuilderCommon.BuildOrigamiBridge(Root, name, root, YawOf(d), segs, segLen, 3.2f,
                deckMat, hingeMat, goldMat, out nodes, startUnfolded: false);

            Conn conn = new Conn { Name = name, MechIndex = _mechs.Count, EntryCh = 0, ExitCh = 0, Mech = bridge };
            conn.PathNodes = nodes;
            _mechs.Add(bridge);
            _conns.Add(conn);

            CheckStep(level, name, a, nodes[0].position);
            CheckStep(level, name, b, nodes[nodes.Length - 1].position);
            return conn;
        }

        // ---------------------------------------------------------------- 连接：摆渡

        /// <summary>摆渡船：往返两处码头。通道 0 = 靠来台（可登船），通道 1 = 靠去台（可下船）。</summary>
        public Conn AddShuttle(string name, int ai, int bi, Material deckMat, Material accentMat, Material goldMat, string level)
        {
            Block a = _blocks[ai];
            Block b = _blocks[bi];
            Vector3 d = Dir(a, b);
            float dist = Vector3.Distance(new Vector3(a.Center.x, 0f, a.Center.z), new Vector3(b.Center.x, 0f, b.Center.z));
            float gap = dist - HalfAlong(a, d) - HalfAlong(b, d);

            float raftLen = Mathf.Clamp(gap * 0.45f, 2.5f, 7.0f);   // 短船：停靠时船头正好抵住码头边，摆渡时真正划过水面
            float half = raftLen * 0.5f;

            Vector3 nearPos = a.Center + d * (HalfAlong(a, d) + half - 0.4f);
            nearPos.y = Top(a) + 0.33f;
            Vector3 farPos = b.Center - d * (HalfAlong(b, d) + half - 0.4f);
            farPos.y = Top(b) + 0.33f;

            GameObject raft = new GameObject(name);
            raft.transform.SetParent(Root, false);
            raft.transform.position = farPos;
            raft.transform.rotation = Quaternion.Euler(0f, YawOf(d), 0f);

            LevelBuilderCommon.Box(raft.transform, "RaftDeck", Vector3.zero, new Vector3(raftLen, 0.34f, 4.0f), deckMat, local: true);
            int planks = Mathf.Max(3, Mathf.RoundToInt(raftLen / 1.4f));
            for (int i = 0; i < planks; i++)
            {
                float x = -half + raftLen * (i + 0.5f) / planks;
                LevelBuilderCommon.Box(raft.transform, "Plank_" + i, new Vector3(x, 0.2f, 0f),
                    new Vector3(raftLen / planks * 0.86f, 0.14f, 3.9f), accentMat, local: true);
            }
            LevelBuilderCommon.Box(raft.transform, "Bow", new Vector3(half - 0.5f, 0.16f, 0f), new Vector3(1.1f, 0.22f, 3.2f), goldMat, local: true);
            LevelBuilderCommon.AddBoxCollidersToChildren(raft.transform, new[] { "RaftDeck" });

            // 蓑笠翁
            GameObject boatman = new GameObject("Boatman");
            boatman.transform.SetParent(raft.transform, false);
            boatman.transform.localPosition = new Vector3(-half + 0.8f, 0.17f, 0f);
            LevelBuilderCommon.Sphere(boatman.transform, "Head", new Vector3(0f, 1.30f, 0f), 0.46f, accentMat, local: true);
            Mesh cone = LevelBuilderCommon.GetConeMesh("BoatmanRobe", 0.40f, 1.15f, 16);
            GameObject robe = new GameObject("Robe");
            robe.transform.SetParent(boatman.transform, false);
            robe.AddComponent<MeshFilter>().sharedMesh = cone;
            robe.AddComponent<MeshRenderer>().sharedMaterial = accentMat;
            LevelBuilderCommon.Cylinder(boatman.transform, "Pole", new Vector3(0.75f, 1.0f, 0.2f), 0.10f, 3.4f, goldMat, local: true)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 16f);

            Transform boardNode = LevelBuilderCommon.MakeNode(raft.transform, "RaftBoardNode", new Vector3(-half + 0.4f, 0.24f, 0f), local: true);
            Transform exitNode = LevelBuilderCommon.MakeNode(raft.transform, "RaftExitNode", new Vector3(half - 0.4f, 0.24f, 0f), local: true);

            Transform nearGo = LevelBuilderCommon.MakeNode(Root, name + "_NearPoint", nearPos);
            Transform farGo = LevelBuilderCommon.MakeNode(Root, name + "_FarPoint", farPos);

            ShuttleNpc shuttle = raft.AddComponent<ShuttleNpc>();
            LevelBuilderCommon.SetRef(shuttle, "_raft", raft.transform);
            LevelBuilderCommon.SetRef(shuttle, "_nearPoint", nearGo.transform);
            LevelBuilderCommon.SetRef(shuttle, "_farPoint", farGo.transform);
            LevelBuilderCommon.SetIntArray(shuttle, "_callNodeIndices", new[] { 0 });

            Conn conn = new Conn { Name = name, MechIndex = _mechs.Count, EntryCh = 0, ExitCh = 1, Mech = shuttle };
            conn.PathNodes = new[] { boardNode, exitNode };
            _mechs.Add(shuttle);
            _conns.Add(conn);

            CheckStep(level, name, a, nearPos + Vector3.up * 0.24f);
            CheckStep(level, name, b, farPos + Vector3.up * 0.24f);
            return conn;
        }

        // ---------------------------------------------------------------- 连接：借景门

        /// <summary>借景月洞门：镜头转到指定方位角才接通。门前自动生成浮石。</summary>
        public Conn AddGate(string name, int ai, int bi, float requiredYaw, Material wallMat, Material tileMat, Material goldMat, string level)
        {
            Block a = _blocks[ai];
            Block b = _blocks[bi];
            Vector3 d = Dir(a, b);
            float dist = Vector3.Distance(new Vector3(a.Center.x, 0f, a.Center.z), new Vector3(b.Center.x, 0f, b.Center.z));
            float gap = dist - HalfAlong(a, d) - HalfAlong(b, d);

            Vector3 c = (a.Center + b.Center) * 0.5f;
            c.y = Top(a);

            // 浮石：两块小平台铺在门前，角色踩石而过
            float stoneOffset = gap * 0.22f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 p = c + d * (stoneOffset * s);
                p.y = Top(a) - 0.4f;
                LevelBuilderCommon.Box(Root, name + "_Stone_" + s, p, new Vector3(1.7f, 0.8f, 1.7f), wallMat).AddComponent<BoxCollider>();
            }

            PerspectiveGate gate = LevelBuilderCommon.BuildPerspectiveGate(Root, name, c, requiredYaw, 2.4f,
                wallMat, tileMat, goldMat, YawOf(d) + 90f);

            Conn conn = new Conn { Name = name, MechIndex = _mechs.Count, EntryCh = 0, ExitCh = 0, Mech = gate };
            conn.PathNodes = new Transform[0];
            _mechs.Add(gate);
            _conns.Add(conn);
            return conn;
        }

        // ---------------------------------------------------------------- 连接：固定石阶

        /// <summary>固定石阶（不是机关）：两端块之间自动生成台阶与台阶节点。</summary>
        public Conn AddStairs(string name, int ai, int bi, float width, Material stepMat, Material trimMat, string level)
        {
            Block a = _blocks[ai];
            Block b = _blocks[bi];
            Vector3 d = Dir(a, b);
            float dist = Vector3.Distance(new Vector3(a.Center.x, 0f, a.Center.z), new Vector3(b.Center.x, 0f, b.Center.z));
            float gap = dist - HalfAlong(a, d) - HalfAlong(b, d);

            Vector3 start = a.Center + d * (HalfAlong(a, d) - 0.25f);
            start.y = Top(a);
            Vector3 end = b.Center - d * (HalfAlong(b, d) - 0.25f);
            end.y = Top(b);

            int steps = Mathf.Max(4, Mathf.RoundToInt(Mathf.Abs(end.y - start.y) / 0.42f));
            Transform[] stairNodes;
            LevelBuilderCommon.BuildStairs(Root, name, start, end, width, stepMat, trimMat, steps, out stairNodes);

            Conn conn = new Conn { Name = name, MechIndex = -1, EntryCh = 0, ExitCh = 0 };
            conn.PathNodes = stairNodes;
            _conns.Add(conn);
            return conn;
        }

        // ---------------------------------------------------------------- 提示灯

        public void AddIndicator(string name, Vector3 pos, float scale, Material baseMat, Material goldMat)
        {
            _indicators.Add(LevelBuilderCommon.BuildLotusIndicator(Root, name, pos, scale, baseMat, goldMat));
        }

        // ---------------------------------------------------------------- 路径生成 + 自检

        private void CheckStep(string level, string connName, Block block, Vector3 point)
        {
            Vector3 top = block.Node.position;
            float dy = Mathf.Abs(point.y - top.y);
            float dist = Vector3.Distance(new Vector3(point.x, top.y, point.z), new Vector3(top.x, top.y, top.z));
            if (dy > 1.2f)
                Report(level, "连接「" + connName + "」到 " + block.Name + " 的落差过大（" + dy.ToString("F2") + "），角色会爬不上");
            if (dist > 3.4f)
                Report(level, "连接「" + connName + "」到 " + block.Name + " 的水平距离过大（" + dist.ToString("F2") + "），会走出悬空");
        }

        /// <summary>按连接图生成行走节点序列与门控表。</summary>
        public void GeneratePath(string level)
        {
            _path.Clear();
            if (_blocks.Count == 0) return;

            _path.Add((_blocks[0].Node, -1, 0));
            for (int i = 0; i < _conns.Count; i++)
            {
                Conn conn = _conns[i];
                // 进入段：上一节点（块）→ 机关首节点
                var last = _path[_path.Count - 1];
                _path[_path.Count - 1] = (last.node, conn.MechIndex, conn.EntryCh);

                for (int j = 0; j < conn.PathNodes.Length; j++)
                    _path.Add((conn.PathNodes[j], conn.MechIndex, conn.ExitCh));

                if (i + 1 < _blocks.Count)
                    _path.Add((_blocks[i + 1].Node, -1, 0));
            }

            Nodes = new List<Transform>();
            Gates = new List<int>();
            Channels = new List<int>();
            for (int i = 0; i < _path.Count; i++)
            {
                Nodes.Add(_path[i].node);
                Gates.Add(_path[i].gate);
                Channels.Add(_path[i].ch);
            }

            // 末端块不设门
            if (Gates.Count > 0) { Gates[Gates.Count - 1] = -1; Channels[Channels.Count - 1] = 0; }
        }
    }
}
