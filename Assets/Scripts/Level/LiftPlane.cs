using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Xunyi.Audio;

namespace Xunyi.Level
 {
    /// <summary>
    /// 可移动平面机关（荷塘水面 / 鸣沙流沙）：平面在低位与高位之间升降，浮在其上的石阶/莲台随之升降。
    /// 通道 0 = 低位（可从下层踏上浮台）；通道 1 = 高位（可从浮台走上上层）。
    /// 行者可站在浮台节点上被平面托起——必须“先登台、再升平面”才能通过。
    /// 轻点浮台或闸柄切换高低；上下拖动可直接推拉平面并吸附到最近档位。
    /// </summary>
    public sealed class LiftPlane : PuzzleMechanism
    {
        [SerializeField] private Transform _plane;
        [SerializeField] private float _lowY;
        [SerializeField] private float _highY;
        [SerializeField] private bool _startHigh;
        [SerializeField] private float _duration = 1.1f;
        [SerializeField, Range(0.0005f, 0.02f)] private float _dragSensitivity = 0.006f;

        private float _y;
        private float _targetY;
        private float _animFrom;
        private float _animTime;
        private bool _animating;
        private bool _dragging;
        private bool _moved;
        private float _dragStartScreenY;
        private float _dragStartY;
        private Camera _camera;

        public override bool IsAligned => !_animating && Mathf.Abs(_y - _lowY) < 0.02f;
        public override bool IsInteracting => _animating || _dragging;
        public override bool IsOpen(int channel) =>
            channel == 1 ? (!_animating && Mathf.Abs(_y - _highY) < 0.02f) : IsAligned;
        public override bool HasAnyOpenChannel => !_animating;

        protected override void Awake()
        {
            base.Awake();
            _y = _targetY = _startHigh ? _highY : _lowY;
            Apply();
            ForceRefreshTint();
        }

        public override void SnapImmediately()
        {
            if (!_animating) return;
            _y = _targetY;
            _animating = false;
            Apply();
            SetInteractingCounted(false);
            NotifyStateChanged();
        }

        public void Configure(Transform plane, float lowY, float highY, bool startHigh)
        {
            _plane = plane;
            _lowY = lowY;
            _highY = highY;
            _startHigh = startHigh;
            _y = _targetY = startHigh ? highY : lowY;
            _animating = false;
            Apply();
        }

        private void Update()
        {
            if (_animating)
            {
                _animTime += Time.deltaTime / Mathf.Max(0.05f, _duration);
                float t = Mathf.Clamp01(_animTime);
                _y = Mathf.Lerp(_animFrom, _targetY, Mathf.SmoothStep(0f, 1f, t));
                Apply();
                if (t >= 1f)
                {
                    _y = _targetY;
                    _animating = false;
                    SfxSynth.PlayAlignedChime();
                    NotifyStateChanged();
                }
            }

            SetInteractingCounted(IsInteracting);
            TickVisualFeedback();

            if (InputBlocked || Level1Director.IsCharacterMoving)
            {
                if (_dragging) EndDrag(true);
                return;
            }

            Pointer pointer = Pointer.current;
            if (pointer == null) return;

            if (pointer.press.wasPressedThisFrame) TryBeginDrag(pointer);
            else if (pointer.press.isPressed && _dragging) ContinueDrag(pointer);
            else if (pointer.press.wasReleasedThisFrame && _dragging) EndDrag(false);
        }

        private void Apply()
        {
            if (_plane == null) return;
            Vector3 p = _plane.position;
            p.y = _y;
            _plane.position = p;
        }

        private void TryBeginDrag(Pointer pointer)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            if (_plane == null) return;
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;

            Vector2 screen = pointer.position.ReadValue();
            Ray ray = _camera.ScreenPointToRay(screen);
            if (!Physics.Raycast(ray, out RaycastHit hit, 10000f)) return;
            if (hit.collider.transform != transform && !hit.collider.transform.IsChildOf(transform)) return;

            _dragging = true;
            _moved = false;
            _animating = false;
            _dragStartScreenY = screen.y;
            _dragStartY = _y;
        }

        private void ContinueDrag(Pointer pointer)
        {
            float dy = pointer.position.ReadValue().y - _dragStartScreenY;
            if (Mathf.Abs(dy) > 7f) _moved = true;
            if (!_moved) return;

            // 屏幕向上拖 = 平面升高
            _y = Mathf.Clamp(_dragStartY + dy * _dragSensitivity, Mathf.Min(_lowY, _highY), Mathf.Max(_lowY, _highY));
            Apply();
        }

        private void EndDrag(bool cancel)
        {
            bool tap = !_moved;
            _dragging = false;
            _moved = false;

            if (cancel)
            {
                _targetY = _y > (_lowY + _highY) * 0.5f ? _highY : _lowY;
            }
            else if (tap)
            {
                _targetY = Mathf.Abs(_y - _lowY) < Mathf.Abs(_y - _highY) ? _highY : _lowY;
                SfxSynth.PlaySlideMove();
            }
            else
            {
                _targetY = _y > (_lowY + _highY) * 0.5f ? _highY : _lowY;
                SfxSynth.PlaySlideMove();
            }
            _animating = true;
            _animFrom = _y;
            _animTime = 0f;
        }
    }
}
