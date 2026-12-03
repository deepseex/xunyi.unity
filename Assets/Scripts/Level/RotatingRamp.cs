using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Xunyi.Audio;

namespace Xunyi.Level
{
    /// <summary>
    /// 可旋转的国风机关件（如西安大雁塔飞檐回廊、苏州九曲桥、敦煌藻井转轮、紫禁金水玉桥）。
    /// 支持拖拽旋转与轻点按步长步进，松手自动磁吸到网格；
    /// 对齐目标角时触发玉磬和鸣并保持原材质层次叠鎏金高光。
    /// </summary>
    public sealed class RotatingRamp : PuzzleMechanism
    {
        // 保留原有序列化字段名，确保既有场景与预设零兼容损失
        [SerializeField] private float _targetAngle;
        [SerializeField] private float _angle;
        [SerializeField, Range(1f, 30f)] private float _tolerance = 12f;
        [SerializeField, Range(15f, 90f)] private float _snapStep = 45f;
        [SerializeField, Range(0.05f, 1.5f)] private float _dragSensitivity = 0.35f;
        [SerializeField, Range(0.05f, 0.6f)] private float _snapDuration = 0.18f;

        [Header("双态切换（吊桥式：只有「垂下 / 放平」两态）")]
        [SerializeField] private bool _twoStateToggle;
        [SerializeField] private float _toggleA;
        [SerializeField] private float _toggleB;

        [Header("扩展旋转配置")]
        [Tooltip("旋转轴，默认 (0,1,0) 绕中轴水平旋转；设为 (0,0,1) 可做立面藻井转轮")]
        [SerializeField] private Vector3 _rotationAxis = Vector3.up;
        [Tooltip("可选额外等效对齐角度（例如对称桥面 180° 也可连通）")]
        [SerializeField] private float[] _extraTargetAngles;
        [Tooltip("与《纪念碑谷》一致的横向拖动旋转手势方向")]
        [SerializeField] private bool _invertDrag = true;

        [Header("对齐反馈（兼容旧字段）")]
        [SerializeField] private Color _alignedTint = new Color(0.92f, 0.72f, 0.32f, 1f);

        private float _dragStartAngle;
        private float _dragStartCoord;
        private int _lastDragStepBucket;
        private float _snapFrom;
        private float _snapTo;
        private float _snapTime = -1f;
        private bool _dragging;
        private bool _moved;
        private Camera _camera;

        public override bool IsAligned
        {
            get
            {
                if (Mathf.Abs(Mathf.DeltaAngle(_angle, _targetAngle)) <= _tolerance)
                    return true;

                if (_extraTargetAngles != null)
                {
                    for (int i = 0; i < _extraTargetAngles.Length; i++)
                    {
                        if (Mathf.Abs(Mathf.DeltaAngle(_angle, _extraTargetAngles[i])) <= _tolerance)
                            return true;
                    }
                }
                return false;
            }
        }

        public bool IsDragging => _dragging;
        public override bool IsInteracting => _dragging || _snapTime >= 0f;
        public float CurrentAngle => _angle;
        public float TargetAngle => _targetAngle;

        /// <summary>通道 0 = 主目标角；通道 1 起依次对应额外等效角（对称桥/旋转圆台的多向放行）。</summary>
        public override bool IsOpen(int channel)
        {
            if (channel == 0) return IsAligned;
            if (_extraTargetAngles != null && channel - 1 < _extraTargetAngles.Length)
                return Mathf.Abs(Mathf.DeltaAngle(_angle, _extraTargetAngles[channel - 1])) <= _tolerance;
            return false;
        }

        public override bool HasAnyOpenChannel
        {
            get
            {
                if (IsAligned) return true;
                if (_extraTargetAngles != null)
                {
                    for (int i = 0; i < _extraTargetAngles.Length; i++)
                    {
                        if (Mathf.Abs(Mathf.DeltaAngle(_angle, _extraTargetAngles[i])) <= _tolerance) return true;
                    }
                }
                return false;
            }
        }

        public void Configure(float startAngle, float targetAngle)
        {
            Configure(startAngle, targetAngle, 45f, Vector3.up, null);
        }

        /// <summary>双态切换：轻点在两态之间来回，不会出现「转错一格」。</summary>
        public void ConfigureToggle(float stateA, float stateB, Vector3 axis)
        {
            _twoStateToggle = true;
            _toggleA = stateA;
            _toggleB = stateB;
            _targetAngle = stateB;
            _angle = stateA;
            _snapStep = 45f;
            _rotationAxis = axis.sqrMagnitude > 0.001f ? axis.normalized : Vector3.up;
            _extraTargetAngles = null;
            ApplyRotation();
        }

        private float OtherToggleState()
        {
            return Mathf.Abs(Mathf.DeltaAngle(_angle, _toggleB)) <= Mathf.Abs(Mathf.DeltaAngle(_angle, _toggleA))
                ? _toggleA : _toggleB;
        }

        public void Configure(float startAngle, float targetAngle, float snapStep, Vector3 axis, float[] extraTargets = null)
        {
            _targetAngle = targetAngle;
            _angle = startAngle;
            _snapStep = Mathf.Clamp(snapStep, 15f, 90f);
            _rotationAxis = axis.sqrMagnitude > 0.001f ? axis.normalized : Vector3.up;
            _extraTargetAngles = extraTargets;
            ApplyRotation();
        }

        protected override void Awake()
        {
            _alignedAccent = _alignedTint;
            base.Awake();

            if (_camera == null) _camera = Camera.main;
            if (_rotationAxis.sqrMagnitude < 0.001f) _rotationAxis = Vector3.up;
            else _rotationAxis.Normalize();

            ApplyRotation();
            ForceRefreshTint();
        }

        public override void SnapImmediately()
        {
            if (_snapTime < 0f) return;
            _angle = NormalizeAngle(_snapTo);
            _snapTime = -1f;
            ApplyRotation();
            SetInteractingCounted(false);
            TickVisualFeedback(suppressAudio: true);
        }

        private void Update()
        {
            UpdateSnap();
            SetInteractingCounted(IsInteracting);
            TickVisualFeedback();

            if (InputBlocked || Level1Director.IsCharacterMoving)
            {
                if (_dragging) EndDrag(cancelStep: true);
                return;
            }

            Pointer pointer = Pointer.current;
            if (pointer == null) return;

            if (pointer.press.wasPressedThisFrame) TryBeginDrag(pointer);
            else if (pointer.press.isPressed && _dragging) ContinueDrag(pointer);
            else if (pointer.press.wasReleasedThisFrame && _dragging) EndDrag(cancelStep: false);
        }

        private void UpdateSnap()
        {
            if (_snapTime < 0f) return;

            _snapTime += Time.deltaTime;
            float t = Mathf.Clamp01(_snapTime / _snapDuration);
            float ease = Mathf.SmoothStep(0f, 1f, t);
            _angle = Mathf.Lerp(_snapFrom, _snapTo, ease);
            ApplyRotation();

            if (t >= 1f)
            {
                _angle = NormalizeAngle(_snapTo);
                ApplyRotation();
                _snapTime = -1f;
            }
        }

        private void TryBeginDrag(Pointer pointer)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;

            Vector2 screen = pointer.position.ReadValue();
            Ray ray = _camera.ScreenPointToRay(screen);
            if (!Physics.Raycast(ray, out RaycastHit hit, 10000f)) return;
            if (hit.collider.transform != transform && !hit.collider.transform.IsChildOf(transform)) return;

            _dragging = true;
            _moved = false;
            _snapTime = -1f;
            _dragStartAngle = _angle;
            _dragStartCoord = GetDragCoord(screen);
            _lastDragStepBucket = Mathf.RoundToInt(_angle / _snapStep);
        }

        private void ContinueDrag(Pointer pointer)
        {
            float coord = GetDragCoord(pointer.position.ReadValue());
            float delta = coord - _dragStartCoord;
            if (Mathf.Abs(delta) > 7f) _moved = true;
            if (!_moved) return;

            float dir = _invertDrag ? -1f : 1f;
            _angle = _dragStartAngle + delta * _dragSensitivity * dir;
            ApplyRotation();

            int bucket = Mathf.RoundToInt(_angle / _snapStep);
            if (bucket != _lastDragStepBucket)
            {
                _lastDragStepBucket = bucket;
                SfxSynth.PlayRotateTick();
            }
        }

        private void EndDrag(bool cancelStep)
        {
            _dragging = false;

            float targetSnap;
            if (cancelStep)
            {
                targetSnap = Mathf.Round(_angle / _snapStep) * _snapStep;
            }
            else if (!_moved)
            {
                if (_twoStateToggle)
                {
                    targetSnap = OtherToggleState();
                }
                else
                {
                    // 轻点时先对齐到网格再步进一格，即使初始角偏离网格也能精准步进到目标角
                    float nearestGrid = Mathf.Round(_angle / _snapStep) * _snapStep;
                    if (Mathf.Abs(Mathf.DeltaAngle(_angle, nearestGrid)) > 1f)
                        targetSnap = nearestGrid;
                    else
                        targetSnap = nearestGrid + _snapStep;
                }

                SfxSynth.PlayRotateTick();
            }
            else
            {
                targetSnap = _twoStateToggle ? OtherToggleState() : Mathf.Round(_angle / _snapStep) * _snapStep;
                SfxSynth.PlayRotateTick();
            }

            _snapFrom = _angle;
            _snapTo = targetSnap;
            _snapTime = 0f;
        }

        private float GetDragCoord(Vector2 screen)
        {
            // 立面转轮（绕 Z 或 X 轴）响应横纵合力，水平转桥响应横向拖动
            if (Mathf.Abs(_rotationAxis.y) < 0.5f)
                return screen.x + screen.y * 0.5f;
            return screen.x;
        }

        private void ApplyRotation()
        {
            transform.localRotation = Quaternion.AngleAxis(_angle, _rotationAxis);
        }

        private static float NormalizeAngle(float deg)
        {
            while (deg > 180f) deg -= 360f;
            while (deg <= -180f) deg += 360f;
            return deg;
        }
    }
}
