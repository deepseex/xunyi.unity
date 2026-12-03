using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Xunyi.Audio;

namespace Xunyi.Level
{
    /// <summary>
    /// 折纸式三维展开机关（折扇桥 / 折叠栈道 / 折纸御道）。
    /// 由多段铰接板链组成：合拢时手风琴式来回折叠成一叠，轻点后逐段展开成直桥。
    /// 完全展开（通道 0）时两端接通，角色方可通行；节点挂在各段末端，随展开自动连成直线。
    /// </summary>
    public sealed class OrigamiBridge : PuzzleMechanism
    {
        [SerializeField] private Transform[] _segments;
        [SerializeField] private float _foldAngle = 138f;
        [SerializeField] private float _duration = 1.15f;
        [SerializeField] private float _startAmount = 1f;
        [SerializeField, Range(0.0005f, 0.02f)] private float _dragSensitivity = 0.004f;

        private float _amount = 1f;
        private float _target = 1f;
        private bool _animating;
        private bool _dragging;
        private bool _moved;
        private float _dragStartX;
        private float _dragStartAmount;
        private Camera _camera;

        public bool IsUnfolded => _amount >= 0.999f;
        public override bool IsAligned => IsUnfolded;
        public override bool IsInteracting => _animating || _dragging;

        public void Configure(Transform[] segments, bool startUnfolded)
        {
            _segments = segments;
            _startAmount = startUnfolded ? 1f : 0f;
            _amount = _target = _startAmount;
            _animating = false;
            ApplyFold();
        }

        protected override void Awake()
        {
            base.Awake();
            _amount = _target = _startAmount;
            ApplyFold();
            ForceRefreshTint();
        }

        public override void SnapImmediately()
        {
            if (!_animating) return;
            _amount = _target;
            _animating = false;
            ApplyFold();
            SetInteractingCounted(false);
            TickVisualFeedback(suppressAudio: true);
        }

        private void Update()
        {
            if (_animating)
            {
                _amount = Mathf.MoveTowards(_amount, _target, Time.deltaTime / Mathf.Max(0.05f, _duration));
                ApplyFold();
                if (Mathf.Approximately(_amount, _target))
                {
                    _amount = _target;
                    _animating = false;
                    SfxSynth.PlaySlideMove();
                }
            }

            SetInteractingCounted(IsInteracting);
            TickVisualFeedback();

            if (InputBlocked || Level1Director.IsCharacterMoving)
            {
                if (_dragging) CancelDrag();
                return;
            }

            Pointer pointer = Pointer.current;
            if (pointer == null) return;

            if (pointer.press.wasPressedThisFrame) TryBeginDrag(pointer);
            else if (pointer.press.isPressed && _dragging) ContinueDrag(pointer);
            else if (pointer.press.wasReleasedThisFrame && _dragging) EndDrag();
        }

        private void ApplyFold()
        {
            if (_segments == null) return;
            for (int i = 0; i < _segments.Length; i++)
            {
                if (_segments[i] == null) continue;
                float a = (1f - _amount) * _foldAngle * ((i % 2 == 0) ? 1f : -1f);
                _segments[i].localRotation = Quaternion.Euler(0f, 0f, a);
            }
        }

        private void TryBeginDrag(Pointer pointer)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            if (_segments == null || _segments.Length == 0) return;
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;

            Vector2 screen = pointer.position.ReadValue();
            Ray ray = _camera.ScreenPointToRay(screen);
            if (!Physics.Raycast(ray, out RaycastHit hit, 10000f)) return;
            if (hit.collider.transform != transform && !hit.collider.transform.IsChildOf(transform)) return;

            _dragging = true;
            _moved = false;
            _animating = false;
            _dragStartX = screen.x;
            _dragStartAmount = _amount;
        }

        private void ContinueDrag(Pointer pointer)
        {
            float dx = pointer.position.ReadValue().x - _dragStartX;
            if (Mathf.Abs(dx) > 7f) _moved = true;
            if (!_moved) return;

            _amount = Mathf.Clamp01(_dragStartAmount + dx * _dragSensitivity);
            ApplyFold();
        }

        private void EndDrag()
        {
            bool tap = !_moved;
            _dragging = false;
            _moved = false;

            // 轻点：合拢 <-> 展开；拖动：吸附到最近的完全展开/合拢状态
            _target = tap ? (_target > 0.5f ? 0f : 1f) : (_amount > 0.5f ? 1f : 0f);
            _animating = true;
            SfxSynth.PlayRotateTick();
        }

        private void CancelDrag()
        {
            _dragging = false;
            _moved = false;
            _target = _target > 0.5f ? 1f : 0f;
            _animating = true;
        }
    }
}
