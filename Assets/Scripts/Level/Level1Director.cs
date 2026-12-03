using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Xunyi.Audio;

namespace Xunyi.Level
{
    /// <summary>
    /// 通用国风解谜关卡总控（第 1~4 关共用，保留类名以兼容既有场景）。
    /// 重构要点：
    /// 1) 路段门控支持「机关索引 + 通道号」（_segmentGate / _segmentChannel），同一机关可在不同状态放行不同路段；
    /// 2) 角色按节点 Transform 实时行走，可站在摆渡船/浮石等移动节点上被载运；
    /// 3) 第一关启用「净空守卫」：进入某段路之前用角色胶囊检测整段头顶/身周净空，
    ///    任何玩家造成的悬臂遮挡都会被安全拦截并明确提示，绝不走进几何体；
    /// 4) 角色始终只在落脚台（门控节点）停留，不会停在机关中途。
    /// </summary>
    public sealed class Level1Director : MonoBehaviour
    {
        [Header("角色")]
        [SerializeField] private CharacterWalker _walker;

        [Header("路径")]
        [SerializeField] private Transform[] _nodes;
        [Tooltip("长度 = 节点数-1；-1 表示该段永远可走，>=0 表示需要对应机关放行")]
        [SerializeField] private int[] _segmentGate;
        [Tooltip("与 _segmentGate 对齐的通道号；缺省为 0")]
        [SerializeField] private int[] _segmentChannel;

        [Header("机关")]
        [SerializeField] private RotatingRamp[] _ramps;
        [SerializeField] private PuzzleMechanism[] _mechanisms;

        [Header("净空守卫（第一关启用）")]
        [SerializeField] private bool _useClearanceCheck;
        [SerializeField, Range(0.2f, 1.5f)] private float _clearanceSampleStep = 0.5f;

        [Header("视觉反馈与 UI")]
        [SerializeField] private PathLinkIndicator[] _gateIndicators;
        [SerializeField] private Text _statusText;
        [SerializeField] private Text _progressText;
        [SerializeField] private CameraOrbit _cameraOrbit;

        [Header("流程")]
        [SerializeField] private LevelIntro _intro;
        [SerializeField] private VictoryPanel _victory;
        [SerializeField] private string _levelDisplayName = "西安大雁塔";

        [Header("输入")]
        [SerializeField, Range(2f, 50f)] private float _clickThresholdPixels = 18f;

        [Header("剧情（点遗灵伴侣轮播）")]
        [SerializeField] private string[] _storyLines;
        [Tooltip("题签：拾得残页时逐字写出唱词并盖印")]
        [SerializeField] private VerseSlip _verseSlip;

        private PuzzleMechanism[] _activeMechanisms;
        private int _current;
        private bool _moving;
        private bool _won;
        private bool _pendingAdvance;
        private Camera _camera;
        private bool _pressValid;
        private Vector2 _pressPosition;
        private float _statusFlashTimer;
        private int _storyIndex;

        /// <summary>最近一次提示指向的机关位置（伴侣飞过去用）。</summary>
        public static System.Nullable<Vector3> LastHintTarget { get; private set; }

        public static bool IsCharacterMoving { get; private set; }
        public static Transform CurrentNode { get; private set; }
        public static int CurrentNodeIndex { get; private set; } = -1;

        public static void ResetStaticState()
        {
            IsCharacterMoving = false;
            CurrentNode = null;
            CurrentNodeIndex = -1;
            PuzzleMechanism.ResetGlobalInteractionState();
        }

        public void TeleportToStart()
        {
            _current = 0;
            _moving = false;
            _won = false;
            _pendingAdvance = false;
            IsCharacterMoving = false;
            UpdateCurrentNodeRef();

            if (_walker != null && _nodes != null && _nodes.Length > 0 && _nodes[0] != null)
                _walker.transform.position = _nodes[0].position;
        }

        private void Awake()
        {
            ResetStaticState();
            if (_mechanisms != null && _mechanisms.Length > 0) _activeMechanisms = _mechanisms;
            else if (_ramps != null && _ramps.Length > 0) _activeMechanisms = _ramps;
            else _activeMechanisms = System.Array.Empty<PuzzleMechanism>();
        }

        private void Start()
        {
            _camera = Camera.main;
            if (_cameraOrbit == null && _camera != null)
                _cameraOrbit = _camera.GetComponent<CameraOrbit>();

            TeleportToStart();
            BindMechanismEvents(true);
            RefreshAllIndicatorsAndHud(forcePrompt: true);

            // 开场题签：本关第一句唱词逐字写出并落印
            if (_verseSlip != null && _storyLines != null && _storyLines.Length > 0)
            {
                _verseSlip.Play(_levelDisplayName, _storyLines[0]);
                _storyIndex = 1;
            }
        }

        private void OnDisable()
        {
            BindMechanismEvents(false);
            ResetStaticState();
        }

        private void OnDestroy()
        {
            BindMechanismEvents(false);
            ResetStaticState();
        }

        private void UpdateCurrentNodeRef()
        {
            CurrentNodeIndex = _current;
            CurrentNode = (_nodes != null && _current >= 0 && _current < _nodes.Length) ? _nodes[_current] : null;
        }

        private void BindMechanismEvents(bool bind)
        {
            if (_activeMechanisms == null) return;
            for (int i = 0; i < _activeMechanisms.Length; i++)
            {
                PuzzleMechanism m = _activeMechanisms[i];
                if (m == null) continue;
                m.OnAlignmentChanged -= HandleMechanismAlignmentChanged;
                if (bind) m.OnAlignmentChanged += HandleMechanismAlignmentChanged;
            }
        }

        private void HandleMechanismAlignmentChanged(PuzzleMechanism mechanism, bool aligned)
        {
            RefreshAllIndicatorsAndHud(forcePrompt: true);
        }

        private void Update()
        {
            StickToCurrentNode();

            if (_statusFlashTimer > 0f)
            {
                _statusFlashTimer = Mathf.Max(0f, _statusFlashTimer - Time.deltaTime);
                if (_statusFlashTimer <= 0f) RefreshAllIndicatorsAndHud(forcePrompt: false);
            }

            if (_won) return;

            // 机关吸附动画期间收到的前进指令先暂存，动画一结束立刻执行，避免“点了没反应”
            if (_pendingAdvance && !_moving && !PuzzleMechanism.IsAnyInteracting
                && (_intro == null || !_intro.IsPlaying) && (_victory == null || !_victory.IsOpen))
            {
                _pendingAdvance = false;
                Advance();
                if (_moving) return;
            }

            if (_moving) return;
            if (_intro != null && _intro.IsPlaying) return;
            if (_victory != null && _victory.IsOpen) return;

            Pointer pointer = Pointer.current;
            if (pointer == null) return;

            if (pointer.press.wasPressedThisFrame)
            {
                _pressValid = IsPressOnPlayfield(pointer);
                _pressPosition = pointer.position.ReadValue();
            }
            else if (pointer.press.wasReleasedThisFrame)
            {
                bool valid = _pressValid;
                _pressValid = false;
                if (!valid) return;
                if ((pointer.position.ReadValue() - _pressPosition).magnitude > _clickThresholdPixels) return;
                if (_cameraOrbit != null && _cameraOrbit.IsOrbiting) return;

                if (PuzzleMechanism.IsAnyInteracting) _pendingAdvance = true;
                else
                {
                    // 纪念碑谷式交互：点到哪个落脚台就走到哪（取路径可达的最近节点）
                    int target = ResolveTapTarget(pointer);
                    if (target > _current) AdvanceTo(target);
                    else Advance();
                }
            }
        }

        /// <summary>把点击位置解析为路径上的目标节点（取当前节点之后最近的落脚台）。</summary>
        private int ResolveTapTarget(Pointer pointer)
        {
            if (_nodes == null || _nodes.Length == 0) return -1;
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return -1;

            Ray ray = _camera.ScreenPointToRay(pointer.position.ReadValue());
            if (!Physics.Raycast(ray, out RaycastHit hit, 10000f)) return -1;

            Vector3 p = hit.point;
            int best = -1;
            float bestScore = 3.4f;
            for (int i = _current + 1; i < _nodes.Length; i++)
            {
                if (_nodes[i] == null) continue;
                Vector3 q = _nodes[i].position;
                if (Mathf.Abs(q.y - p.y) > 2.2f) continue;
                float d = Vector3.Distance(new Vector3(q.x, p.y, q.z), new Vector3(p.x, p.y, p.z));
                if (d < bestScore) { bestScore = d; best = i; }
            }
            return best;
        }

        /// <summary>走向指定节点（沿途机关未放行则停在最后一个可达节点）。</summary>
        public void AdvanceTo(int targetIndex)
        {
            if (_nodes == null || _nodes.Length < 2 || _walker == null) return;
            if (_moving || _won) return;
            if (_intro != null && _intro.IsPlaying) return;
            if (_victory != null && _victory.IsOpen) return;

            targetIndex = Mathf.Clamp(targetIndex, _current + 1, _nodes.Length - 1);

            for (int i = 0; i < _activeMechanisms.Length; i++)
                _activeMechanisms[i]?.SnapImmediately();

            List<Transform> path = new List<Transform>();
            int index = _current;
            int arrived = _current;
            PuzzleMechanism blocker = null;
            bool byClearance = false;

            while (index < targetIndex && index < _nodes.Length - 1)
            {
                if (!IsStretchPassable(index, out blocker, out byClearance)) break;

                int end = index + 1;
                while (end < _nodes.Length - 1 && GateAt(end) < 0) end++;
                if (end > targetIndex) end = targetIndex;
                for (int i = index + 1; i <= end; i++) path.Add(_nodes[i]);
                arrived = end;
                index = end;
            }

            if (path.Count == 0)
            {
                TriggerBlockedFeedback(blocker, byClearance);
                return;
            }

            _moving = true;
            IsCharacterMoving = true;
            SetStatusMessage("寻遗前行中…", new Color(0.18f, 0.44f, 0.30f, 0.98f));

            _walker.Walk(path, () =>
            {
                _moving = false;
                IsCharacterMoving = false;
                _current = arrived;
                UpdateCurrentNodeRef();
                RefreshAllIndicatorsAndHud(forcePrompt: true);
                if (_current >= _nodes.Length - 1) Win();
            });
        }

        private void StickToCurrentNode()
        {
            if (_moving || _walker == null || _nodes == null) return;
            if (CurrentNode == null) return;

            Vector3 target = CurrentNode.position;
            float t = 1f - Mathf.Exp(-25f * Time.deltaTime);
            _walker.transform.position = Vector3.Lerp(_walker.transform.position, target, t);
        }

        private bool IsPressOnPlayfield(Pointer pointer)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return false;
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return true;

            Ray ray = _camera.ScreenPointToRay(pointer.position.ReadValue());
            if (Physics.Raycast(ray, out RaycastHit hit, 10000f) &&
                hit.collider.GetComponentInParent<PuzzleMechanism>() != null)
                return false;   // 点在机关上：交由机关自己响应

            return true;
        }

        private int GateAt(int index) => (index >= 0 && index < _segmentGate.Length) ? _segmentGate[index] : -1;
        private int ChannelAt(int index) => (index >= 0 && index < _segmentChannel.Length) ? _segmentChannel[index] : 0;

        private bool IsGateOpen(int gate, int channel)
        {
            if (_activeMechanisms == null || gate < 0 || gate >= _activeMechanisms.Length) return false;
            PuzzleMechanism m = _activeMechanisms[gate];
            return m != null && m.IsOpen(channel);
        }

        /// <summary>从门控节点 start 起，到下一个门控节点（含）为止的整段路，机关与净空是否都放行。</summary>
        private bool IsStretchPassable(int start, out PuzzleMechanism blocker, out bool byClearance)
        {
            blocker = null;
            byClearance = false;
            int gate = GateAt(start);
            if (gate >= 0 && !IsGateOpen(gate, ChannelAt(start)))
            {
                blocker = gate < _activeMechanisms.Length ? _activeMechanisms[gate] : null;
                return false;
            }

            if (!_useClearanceCheck || _walker == null) return true;

            int end = start + 1;
            while (end < _nodes.Length - 1 && GateAt(end) < 0) end++;

            for (int i = start; i < end; i++)
            {
                Transform a = _nodes[i];
                Transform b = _nodes[i + 1];
                if (a == null || b == null) continue;
                Vector3 pa = a.position;
                Vector3 pb = b.position;
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(pa, pb) / _clearanceSampleStep));
                for (int s = 0; s <= steps; s++)
                {
                    Vector3 p = Vector3.Lerp(pa, pb, s / (float)steps);
                    if (_walker.IsClear(p, out Collider c)) continue;
                    byClearance = true;
                    blocker = c != null ? c.GetComponentInParent<PuzzleMechanism>() : null;
                    return false;
                }
            }
            return true;
        }

        /// <summary>沿当前可通行路段前进；被机关或净空拦截时给出明确反馈。</summary>
        public void Advance()
        {
            if (_nodes == null || _nodes.Length < 2 || _walker == null) return;
            if (_moving || _won) return;
            if (_intro != null && _intro.IsPlaying) return;
            if (_victory != null && _victory.IsOpen) return;
            if (_current >= _nodes.Length - 1) return;

            for (int i = 0; i < _activeMechanisms.Length; i++)
                _activeMechanisms[i]?.SnapImmediately();

            List<Transform> path = new List<Transform>();
            int index = _current;
            PuzzleMechanism blocker = null;
            bool byClearance = false;

            while (index < _nodes.Length - 1)
            {
                if (!IsStretchPassable(index, out blocker, out byClearance)) break;

                int end = index + 1;
                while (end < _nodes.Length - 1 && GateAt(end) < 0) end++;
                for (int i = index + 1; i <= end; i++) path.Add(_nodes[i]);
                index = end;
            }

            if (path.Count == 0)
            {
                TriggerBlockedFeedback(blocker, byClearance);
                return;
            }

            _moving = true;
            IsCharacterMoving = true;
            SetStatusMessage("寻遗前行中…", new Color(0.18f, 0.44f, 0.30f, 0.98f));

            int arrived = index;
            _walker.Walk(path, () =>
            {
                _moving = false;
                IsCharacterMoving = false;
                _current = arrived;
                UpdateCurrentNodeRef();
                RefreshAllIndicatorsAndHud(forcePrompt: true);
                if (_current >= _nodes.Length - 1) Win();
            });
        }

        private void TriggerBlockedFeedback(PuzzleMechanism blocker, bool byClearance)
        {
            SfxSynth.PlayBlocked();
            if (_walker != null) _walker.PlayBlockedFeedback();

            if (blocker != null)
            {
                blocker.PulseHint();
                int idx = System.Array.IndexOf(_activeMechanisms, blocker);
                if (idx >= 0 && _gateIndicators != null && idx < _gateIndicators.Length && _gateIndicators[idx] != null)
                    _gateIndicators[idx].PulseBlocked();
            }

            _statusFlashTimer = 2.2f;
            if (byClearance)
            {
                int n = System.Array.IndexOf(_activeMechanisms, blocker) + 1;
                SetStatusMessage(n >= 1
                        ? "上方飞檐遮挡前路 · 请先转开遮挡的第 " + n + " 层"
                        : "前方有遮挡 · 转动对应机关让出道路",
                    new Color(0.72f, 0.16f, 0.12f, 0.98f));
            }
            else
            {
                SetStatusMessage("前路未通 · 点击或拖动高亮机关接续", new Color(0.72f, 0.16f, 0.12f, 0.98f));
            }
        }

        /// <summary>遗灵提示：高亮当前受阻的机关，并轮播一句本关剧情。返回一句提示台词。</summary>
        public string HintNext()
        {
            PuzzleMechanism target = null;
            int gate = GateAt(_current);
            if (gate >= 0 && gate < _activeMechanisms.Length)
            {
                PuzzleMechanism m = _activeMechanisms[gate];
                if (m != null && !m.IsOpen(ChannelAt(_current))) target = m;
            }

            string hint;
            if (target != null)
            {
                target.PulseHint();
                int idx = System.Array.IndexOf(_activeMechanisms, target);
                if (_gateIndicators != null && idx >= 0 && idx < _gateIndicators.Length && _gateIndicators[idx] != null)
                    _gateIndicators[idx].PulseBlocked();
                LastHintTarget = target.transform.position;
                SfxSynth.PlayRotateTick();
                hint = "看那边——机关还没转到位。点它一下，让它转到朝向岸边的一面。";
            }
            else
            {
                LastHintTarget = null;
                hint = "这一段已经通了。往前走，我在后面跟着你。";
            }

            if (_storyLines != null && _storyLines.Length > 0)
            {
                SetStatusMessage(_storyLines[_storyIndex % _storyLines.Length], new Color(0.34f, 0.22f, 0.08f, 0.99f));
                _storyIndex++;
                _statusFlashTimer = 4.5f;
            }
            return hint;
        }

        private void RefreshAllIndicatorsAndHud(bool forcePrompt)
        {
            int alignedCount = 0;
            int total = _activeMechanisms != null ? _activeMechanisms.Length : 0;

            for (int i = 0; i < total; i++)
            {
                PuzzleMechanism m = _activeMechanisms[i];
                if (m == null) continue;
                bool open = m.HasAnyOpenChannel;
                if (open) alignedCount++;

                if (_gateIndicators != null && i < _gateIndicators.Length && _gateIndicators[i] != null)
                    _gateIndicators[i].SetOpen(open);
            }

            if (_progressText != null)
                _progressText.text = _levelDisplayName + "  ·  机关连通 " + alignedCount + "/" + total;

            if (!forcePrompt && _statusFlashTimer > 0f) return;

            if (_won)
            {
                SetStatusMessage("已登绝顶 · 寻遗礼成", new Color(0.76f, 0.52f, 0.10f, 1f));
            }
            else if (IsStretchPassable(_current, out _, out _))
            {
                SetStatusMessage("路径已通 · 轻触空白处或点「前行」", new Color(0.14f, 0.46f, 0.28f, 0.98f));
            }
            else
            {
                SetStatusMessage("前路暂未通畅 · 点击或拖动机关接续道路", new Color(0.36f, 0.24f, 0.16f, 0.92f));
            }
        }

        private void SetStatusMessage(string msg, Color color)
        {
            if (_statusText == null) return;
            _statusText.text = msg;
            _statusText.color = color;
        }

        private void Win()
        {
            if (_won) return;
            _won = true;
            RefreshAllIndicatorsAndHud(forcePrompt: true);
            if (_walker != null) _walker.PlayVictoryCelebration();
            if (_victory != null) _victory.Show();
        }

        public void OnClickAdvance() => Advance();

        /// <summary>拾得残页时给一句短反馈（不打断进度提示太久）。</summary>
        public void PulseCollectFeedback()
        {
            SetStatusMessage("拾得一页秦腔残页 · 遗音渐近", new Color(0.62f, 0.42f, 0.10f, 0.98f));
            _statusFlashTimer = 1.8f;

            if (_verseSlip != null && _storyLines != null && _storyLines.Length > 0)
            {
                int i = _storyIndex % _storyLines.Length;
                _storyIndex++;
                _verseSlip.Play(_levelDisplayName, _storyLines[i]);
            }
        }

        public void OnClickRestart()
        {
            SfxSynth.PlayUiClick();
            ResetStaticState();
            SceneManager.LoadScene(SceneManager.GetActiveScene().name, LoadSceneMode.Single);
        }

        public void OnClickReturnMenu()
        {
            SfxSynth.PlayUiClick();
            ResetStaticState();
            if (Application.CanStreamedLevelBeLoaded("SampleScene"))
                SceneManager.LoadScene("SampleScene", LoadSceneMode.Single);
        }

        public void OnClickResetCamera()
        {
            SfxSynth.PlayUiClick();
            if (_cameraOrbit != null) _cameraOrbit.ResetView();
        }

        public bool IsRouteComplete()
        {
            if (_nodes == null) return false;
            for (int i = 0; i < _nodes.Length - 1; i++)
            {
                int gate = GateAt(i);
                if (gate >= 0 && !IsGateOpen(gate, ChannelAt(i))) return false;
            }
            return true;
        }
    }
}
