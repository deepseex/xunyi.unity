using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Xunyi.Level
{
    /// <summary>
    /// 伴侣 NPC「遗灵」：沿行者足迹延迟跟随、悬浮起伏、整体旋转、拖尾微光。
    /// 轻点遗灵 = 对话：弹出宣纸对话卡（剧情 + 当前机关提示），它同时飞向受阻的机关。
    /// 位于 Ignore Raycast 层、无碰撞体，绝不挡路也不拦截点选。
    /// </summary>
    public sealed class CompanionFollower : MonoBehaviour
    {
        [SerializeField] private Transform _leader;
        [SerializeField, Range(0.1f, 1.5f)] private float _delay = 0.42f;
        [SerializeField] private Vector3 _hoverOffset = new Vector3(0f, 1.6f, 0f);
        [SerializeField, Range(0.5f, 8f)] private float _followLerp = 5.5f;
        [SerializeField, Range(0.5f, 4f)] private float _bobAmplitude = 2.2f;
        [SerializeField, Range(0.2f, 2.5f)] private float _bobSpeed = 1.4f;
        [SerializeField] private Transform _visual;
        [SerializeField] private TextMesh _nameTag;
        [SerializeField] private CompanionDialoguePanel _dialoguePanel;
        [SerializeField] private string[] _dialogueLines;
        [SerializeField] private string _speakerName = "遗灵";

        private readonly List<Vector3> _trail = new List<Vector3>(256);
        private float _sampleTimer;
        private float _phase;
        private Vector3 _lastTarget;
        private float _hintTimer;
        private Camera _camera;
        private float _spin;

        private const float SampleStep = 0.05f;
        private const float TapRadiusPixels = 190f;

        public void Configure(Transform leader, float delay, Vector3 hoverOffset)
        {
            _leader = leader;
            _delay = delay;
            _hoverOffset = hoverOffset;
            transform.position = leader != null ? leader.position + hoverOffset : transform.position;
            _trail.Clear();
            _trail.Add(transform.position);
            _lastTarget = transform.position;
        }

        public void ConfigureDialogue(CompanionDialoguePanel panel, string[] lines, string speakerName)
        {
            _dialoguePanel = panel;
            _dialogueLines = lines;
            _speakerName = speakerName;
        }

        public void ConfigureVisual(Transform visual, TextMesh nameTag)
        {
            _visual = visual;
            _nameTag = nameTag;
            if (_visual != null) _visualBaseScale = _visual.localScale;
        }

        private Vector3 _visualBaseScale = Vector3.one;

        private void Awake()
        {
            // _trail 是运行时列表、不参与序列化：进 Play 时它是空的。
            // 这里用领队位置（或自身位置）预填，避免第一帧就 _trail[0] 越界。
            if (_trail.Count == 0)
            {
                Vector3 seed = _leader != null ? _leader.position : transform.position;
                for (int i = 0; i < 16; i++) _trail.Add(seed);
                _lastTarget = transform.position;
            }
            if (_camera == null) _camera = Camera.main;
        }

        private void Update()
        {
            if (PuzzleMechanism.InputBlocked || Level1Director.IsCharacterMoving) return;

            Pointer pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasReleasedThisFrame) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;

            Vector3 screen = _camera.WorldToScreenPoint(transform.position);
            if (screen.z < 0f) return;
            Vector2 delta = (Vector2)screen - pointer.position.ReadValue();
            if (delta.magnitude > TapRadiusPixels) return;

            Talk();
        }

        /// <summary>与遗灵对话：弹出对话卡，并飞向当前受阻的机关。</summary>
        public void Talk()
        {
            Level1Director director = Object.FindObjectOfType<Level1Director>();
            string hint = director != null ? director.HintNext() : "往前走，我在后面跟着你。";

            if (_dialoguePanel != null)
            {
                List<string> lines = new List<string>();
                lines.Add(hint);
                if (_dialogueLines != null) lines.AddRange(_dialogueLines);
                _dialoguePanel.Open(lines.ToArray(), _speakerName);
            }

            _hintTimer = 2.4f;
            Xunyi.Audio.SfxSynth.PlayAlignedChime();
        }

        private void LateUpdate()
        {
            if (_leader == null) return;

            _sampleTimer += Time.deltaTime;
            while (_sampleTimer >= SampleStep)
            {
                _sampleTimer -= SampleStep;
                _trail.Insert(0, _leader.position);
                if (_trail.Count > 128) _trail.RemoveAt(_trail.Count - 1);
            }

            Vector3 anchor;
            if (_hintTimer > 0f && Level1Director.LastHintTarget.HasValue)
            {
                _hintTimer -= Time.deltaTime;
                anchor = Level1Director.LastHintTarget.Value + Vector3.up * 3.4f;
            }
            else
            {
                _hintTimer = 0f;
                // _trail 是运行时列表、不会被序列化：进入 Play 后可能为空，必须先兜底
                if (_trail.Count == 0)
                {
                    _trail.Add(_leader != null ? _leader.position : transform.position);
                    _lastTarget = transform.position;
                }
                int steps = Mathf.Clamp(Mathf.RoundToInt(_delay / SampleStep), 0, _trail.Count - 1);
                anchor = _trail[steps] + _hoverOffset;
                anchor.y += Mathf.Sin(Time.time * _bobSpeed * 6.2831f + _phase) * 0.07f * _bobAmplitude;
            }

            Vector3 prev = transform.position;
            float t = 1f - Mathf.Exp(-_followLerp * Time.deltaTime);
            transform.position = Vector3.Lerp(prev, anchor, t);

            Vector3 vel = anchor - _lastTarget;
            if (vel.sqrMagnitude > 0.0004f)
            {
                Vector3 flat = new Vector3(vel.x, 0f, vel.z);
                if (flat.sqrMagnitude > 0.0004f)
                {
                    Quaternion look = Quaternion.LookRotation(flat.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-4f * Time.deltaTime));
                }
            }
            _lastTarget = anchor;

            // 表现：整体慢转 + 呼吸缩放 + 名牌朝向镜头
            _spin += Time.deltaTime * 42f;
            if (_visual != null)
            {
                _visual.localRotation = Quaternion.Euler(0f, _spin, 0f);
                float breathe = 1f + Mathf.Sin(Time.time * 3.1f + _phase) * 0.07f;
                _visual.localScale = new Vector3(_visualBaseScale.x * breathe,
                                                _visualBaseScale.y * (1f + Mathf.Sin(Time.time * 3.1f + _phase) * 0.1f),
                                                _visualBaseScale.z * breathe);
            }
            if (_nameTag != null && _camera != null)
            {
                _nameTag.transform.rotation = Quaternion.LookRotation(_nameTag.transform.position - _camera.transform.position);
            }
        }
    }
}
