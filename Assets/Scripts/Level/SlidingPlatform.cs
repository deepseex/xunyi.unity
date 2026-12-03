using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Xunyi.Audio;

namespace Xunyi.Level
{
    /// <summary>
    /// 可升降 / 横移的国风石台或木栈机关（如太湖石升降台、莫高窟悬崖滑栈、紫禁丹陛玉阶）。
    /// 支持轻点在预设档位间切换，也支持沿屏幕投影方向平滑拖拽并自动磁吸到最近档位。
    /// 当落定于目标档位（_targetStopIndex）时，对应路段连通。
    /// </summary>
    public sealed class SlidingPlatform : PuzzleMechanism
    {
        [Header("位移动画与档位")]
        [Tooltip("相对初始位置的局部偏移档位（至少 2 个）")]
        [SerializeField] private Vector3[] _stops = { Vector3.zero, new Vector3(0f, 4f, 0f) };
        [SerializeField] private int _startStopIndex;
        [SerializeField] private int _targetStopIndex = 1;
        [SerializeField, Range(0.08f, 0.8f)] private float _snapDuration = 0.24f;
        [SerializeField, Range(0.02f, 0.6f)] private float _alignmentTolerance = 0.25f;

        private Vector3 _originLocalPos;
        private int _currentStop;
        private bool _dragging;
        private bool _moved;
        private Vector2 _dragStartScreen;
        private Vector3 _dragStartLocal;
        private Vector3 _snapFrom;
        private Vector3 _snapTo;
        private float _snapTime = -1f;
        private Camera _camera;

        public override bool IsAligned
        {
            get
            {
                if (_stops == null || _stops.Length == 0) return true;
                int target = Mathf.Clamp(_targetStopIndex, 0, _stops.Length - 1);
                Vector3 goal = _originLocalPos + _stops[target];
                return Vector3.Distance(transform.localPosition, goal) <= _alignmentTolerance;
            }
        }

        /// <summary>通道 0 = 停在起始档（供登台）；通道 1 = 停在目标档（供下台）。</summary>
        public override bool IsOpen(int channel)
        {
            if (_stops == null || _stops.Length == 0) return false;
            if (_dragging || _snapTime >= 0f) return false;
            if (channel == 0)
            {
                int start = Mathf.Clamp(_startStopIndex, 0, _stops.Length - 1);
                Vector3 goal = _originLocalPos + _stops[start];
                return Vector3.Distance(transform.localPosition, goal) <= _alignmentTolerance;
            }
            return IsAligned;
        }

        public override bool HasAnyOpenChannel => IsOpen(0) || IsOpen(1);

        public override bool IsInteracting => _dragging || _snapTime >= 0f;

        public void Configure(Vector3 originLocalPos, Vector3[] stops, int startIndex, int targetIndex)
        {
            _originLocalPos = originLocalPos;
            _stops = stops;
            _startStopIndex = Mathf.Clamp(startIndex, 0, stops.Length - 1);
            _targetStopIndex = Mathf.Clamp(targetIndex, 0, stops.Length - 1);
            _currentStop = _startStopIndex;
            transform.localPosition = _originLocalPos + _stops[_currentStop];
        }

        protected override void Awake()
        {
            base.Awake();
            if (_camera == null) _camera = Camera.main;

            if (_stops != null && _stops.Length > 0)
            {
                _startStopIndex = Mathf.Clamp(_startStopIndex, 0, _stops.Length - 1);
                _targetStopIndex = Mathf.Clamp(_targetStopIndex, 0, _stops.Length - 1);
                // 保持编辑器中已配置好的 origin（用当前位置反推，确保场景序列化无漂移）
                _originLocalPos = transform.localPosition - _stops[_startStopIndex];
                _currentStop = _startStopIndex;
            }
            else
            {
                _originLocalPos = transform.localPosition;
            }

            ForceRefreshTint();
        }

        public override void SnapImmediately()
        {
            if (_snapTime < 0f) return;
            transform.localPosition = _snapTo;
            _snapTime = -1f;
            SetInteractingCounted(false);
        }

        private void Update()
        {
            UpdateSnap();
            SetInteractingCounted(IsInteracting);
            TickVisualFeedback();

            if (InputBlocked || Level1Director.IsCharacterMoving)
            {
                if (_dragging) EndDrag(cancelMove: true);
                return;
            }

            Pointer pointer = Pointer.current;
            if (pointer == null) return;

            if (pointer.press.wasPressedThisFrame) TryBeginDrag(pointer);
            else if (pointer.press.isPressed && _dragging) ContinueDrag(pointer);
            else if (pointer.press.wasReleasedThisFrame && _dragging) EndDrag(cancelMove: false);
        }

        private void UpdateSnap()
        {
            if (_snapTime < 0f) return;

            _snapTime += Time.deltaTime;
            float t = Mathf.Clamp01(_snapTime / _snapDuration);
            float ease = Mathf.SmoothStep(0f, 1f, t);
            transform.localPosition = Vector3.Lerp(_snapFrom, _snapTo, ease);

            if (t >= 1f)
            {
                transform.localPosition = _snapTo;
                _snapTime = -1f;
            }
        }

        private void TryBeginDrag(Pointer pointer)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            if (_stops == null || _stops.Length < 2) return;

            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;

            Vector2 screen = pointer.position.ReadValue();
            Ray ray = _camera.ScreenPointToRay(screen);
            if (!Physics.Raycast(ray, out RaycastHit hit, 10000f)) return;
            if (hit.collider.transform != transform && !hit.collider.transform.IsChildOf(transform)) return;

            _dragging = true;
            _moved = false;
            _snapTime = -1f;
            _dragStartScreen = screen;
            _dragStartLocal = transform.localPosition;
        }

        private void ContinueDrag(Pointer pointer)
        {
            if (_stops == null || _stops.Length < 2 || _camera == null) return;

            Vector2 screen = pointer.position.ReadValue();
            Vector2 delta = screen - _dragStartScreen;
            if (delta.magnitude > 8f) _moved = true;
            if (!_moved) return;

            // 把局部起止段投影到屏幕空间，确保不同环绕视角下拖拽方向都完全直觉跟手
            Vector3 localA = _originLocalPos + _stops[0];
            Vector3 localB = _originLocalPos + _stops[_stops.Length - 1];
            Transform p = transform.parent;
            Vector3 worldA = p != null ? p.TransformPoint(localA) : localA;
            Vector3 worldB = p != null ? p.TransformPoint(localB) : localB;

            Vector2 screenA = _camera.WorldToScreenPoint(worldA);
            Vector2 screenB = _camera.WorldToScreenPoint(worldB);
            Vector2 screenAxis = screenB - screenA;
            float axisLenSq = screenAxis.sqrMagnitude;
            if (axisLenSq < 16f) return;

            float startProj = Vector3.Dot(_dragStartLocal - localA, localB - localA) / Mathf.Max(0.0001f, (localB - localA).sqrMagnitude);
            float deltaProj = Vector2.Dot(delta, screenAxis) / axisLenSq;
            float u = Mathf.Clamp01(startProj + deltaProj);

            transform.localPosition = Vector3.Lerp(localA, localB, u);
        }

        private void EndDrag(bool cancelMove)
        {
            _dragging = false;
            if (_stops == null || _stops.Length < 2) return;

            int nextStop;
            if (cancelMove)
            {
                nextStop = _currentStop;
            }
            else if (!_moved)
            {
                // 轻点循环切换下一档位，单手操作轻松直观
                nextStop = (_currentStop + 1) % _stops.Length;
            }
            else
            {
                nextStop = FindClosestStop(transform.localPosition);
            }

            if (nextStop != _currentStop)
                SfxSynth.PlaySlideMove();

            _currentStop = nextStop;
            _snapFrom = transform.localPosition;
            _snapTo = _originLocalPos + _stops[_currentStop];
            _snapTime = 0f;
        }

        private int FindClosestStop(Vector3 localPos)
        {
            int best = 0;
            float bestDist = float.MaxValue;
            for (int i = 0; i < _stops.Length; i++)
            {
                float d = (localPos - (_originLocalPos + _stops[i])).sqrMagnitude;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = i;
                }
            }
            return best;
        }
    }
}
