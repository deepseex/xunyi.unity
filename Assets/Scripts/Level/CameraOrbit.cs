using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Xunyi.Level
{
    /// <summary>
    /// 绕 Y 轴环绕正交相机。拖拽空白处自由环绕，松手吸附到 90° 一档的四个等距视角。
    /// 可选「跟随意境」：镜头随行者轻微平移并放大画面（手机上角色更大更清晰），视角始终不越出关卡范围。
    /// 关键：IsOrbiting 仅在真实拖动超过阈值或吸附过渡中为 true，轻触绝不误报。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class CameraOrbit : MonoBehaviour
    {
        [Header("环绕参数")]
        [SerializeField] private Vector3 _pivot = Vector3.zero;
        [SerializeField] private float _pitch = 26f;
        [SerializeField] private float _yaw = 45f;
        [SerializeField] private float _distance = 320f;

        [Header("操作")]
        [SerializeField, Range(0.02f, 1.5f)] private float _dragSensitivity = 0.24f;
        [SerializeField] private float _snapOrigin = 45f;
        [SerializeField] private float _snapStep = 90f;
        [SerializeField, Range(0.05f, 0.8f)] private float _snapDuration = 0.22f;
        [SerializeField, Range(2f, 40f)] private float _dragThresholdPixels = 14f;

        [Header("跟随行者（手机端放大）")]
        [SerializeField] private Transform _followTarget;
        [Range(0f, 0.6f)] [SerializeField] private float _followZoom = 0.3f;
        [Range(0.5f, 8f)] [SerializeField] private float _followLerp = 2.5f;
        [SerializeField] private Vector3 _followCenter = Vector3.zero;
        [SerializeField] private Vector3 _followExtents = Vector3.zero;
        [Tooltip("恒定取景高度（世界单位）。关卡再大也不会把镜头推远，越小越近")]
        [SerializeField] private float _maxViewHeight = 28.0f;

        private Camera _camera;
        private float _fullSize;
        private Vector3 _basePivot;
        private float _defaultYaw = 45f;
        private float _snapFrom;
        private float _snapTo;
        private float _snapTime = -1f;
        private float _dragStartYaw;
        private float _dragStartX;
        private bool _dragging;
        private bool _moved;

        public bool IsOrbiting => (_dragging && _moved) || _snapTime >= 0f;
        public float Yaw => _yaw;

        public void Configure(Vector3 pivot, float distance, float pitch, float yaw)
        {
            if (_camera == null) _camera = GetComponent<Camera>();
            if (_camera != null) _fullSize = _camera.orthographicSize;
            _basePivot = pivot;
            _pivot = pivot;
            _distance = distance;
            _pitch = pitch;
            _yaw = yaw;
            _defaultYaw = yaw;
            _snapOrigin = yaw;
            Apply();
        }

        public void ConfigureFollow(Transform target, Bounds bounds, float zoom, float lerp)
        {
            if (_camera == null) _camera = GetComponent<Camera>();
            _followTarget = target;
            _followZoom = Mathf.Clamp(zoom, 0f, 0.6f);
            _followLerp = lerp;
            _followCenter = bounds.center;
            _followExtents = bounds.extents;
        }

        /// <summary>设定恒定取景高度（越小越近）。</summary>
        public void SetViewHeight(float height) { _maxViewHeight = Mathf.Max(2f, height); }

        public void ResetView()
        {
            _dragging = false;
            _moved = false;
            _snapFrom = _yaw;
            _snapTo = _defaultYaw;
            _snapTime = 0f;
        }

        /// <summary>把镜头平滑转到指定方位角（借景门拍门用）。</summary>
        public void SnapYawTo(float yaw)
        {
            _dragging = false;
            _moved = false;
            float delta = Mathf.DeltaAngle(_yaw, yaw);
            _snapFrom = _yaw;
            _snapTo = _yaw + delta;
            _snapTime = 0f;
        }

        private void Awake()
        {
            if (_camera == null) _camera = GetComponent<Camera>();
            _fullSize = _camera != null ? _camera.orthographicSize : 30f;
            _defaultYaw = _yaw;
            Apply();
        }

        private void Update()
        {
            if (_snapTime >= 0f)
            {
                _snapTime += Time.deltaTime;
                float t = Mathf.Clamp01(_snapTime / _snapDuration);
                _yaw = Mathf.Lerp(_snapFrom, _snapTo, Mathf.SmoothStep(0f, 1f, t));
                Apply();
                if (t >= 1f)
                {
                    _yaw = _snapTo;
                    _snapTime = -1f;
                }
            }

            if (PuzzleMechanism.InputBlocked)
            {
                _dragging = false;
                _moved = false;
                return;
            }

            Pointer pointer = Pointer.current;
            if (pointer == null) return;

            if (pointer.press.wasPressedThisFrame) TryBegin(pointer);
            else if (pointer.press.isPressed && _dragging) ContinueDrag(pointer);
            else if (pointer.press.wasReleasedThisFrame && _dragging) EndDrag();

            // 关键：空闲时也要每帧刷新，否则「跟随行者」的插值不会推进，镜头会定在原地
            Apply();
        }

        private void TryBegin(Pointer pointer)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            if (_camera == null) _camera = GetComponent<Camera>();
            if (_camera == null) return;

            Vector2 screen = pointer.position.ReadValue();
            Ray ray = _camera.ScreenPointToRay(screen);
            if (Physics.Raycast(ray, out RaycastHit hit, 10000f) &&
                hit.collider.GetComponentInParent<PuzzleMechanism>() != null)
                return;

            _dragging = true;
            _moved = false;
            _snapTime = -1f;
            _dragStartYaw = _yaw;
            _dragStartX = screen.x;
        }

        private void ContinueDrag(Pointer pointer)
        {
            float dx = pointer.position.ReadValue().x - _dragStartX;
            if (Mathf.Abs(dx) > _dragThresholdPixels) _moved = true;
            if (!_moved) return;

            _yaw = _dragStartYaw - dx * _dragSensitivity;
            Apply();
        }

        private void EndDrag()
        {
            bool didMove = _moved;
            _dragging = false;
            _moved = false;
            if (!didMove) return;

            float snapped = _snapOrigin + Mathf.Round((_yaw - _snapOrigin) / _snapStep) * _snapStep;
            _snapFrom = _yaw;
            _snapTo = snapped;
            _snapTime = 0f;
        }

        private void Apply()
        {
            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 forward = rotation * Vector3.forward;
            Vector3 right = rotation * Vector3.right;
            Vector3 up = rotation * Vector3.up;

            bool follow = _followTarget != null && _followZoom > 0.001f && _followExtents.sqrMagnitude > 0.001f;
            if (!follow)
            {
                _pivot = _basePivot;
            }
            else
            {
                // 按当前朝向重新量取关卡包围盒的屏幕投影，保证缩放后画面不越界
                float halfW = 0f, halfH = 0f;
                Vector3 e = _followExtents;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 d = new Vector3(((i & 1) == 0 ? -1f : 1f) * e.x,
                                            ((i & 2) == 0 ? -1f : 1f) * e.y,
                                            ((i & 4) == 0 ? -1f : 1f) * e.z);
                    halfW = Mathf.Max(halfW, Mathf.Abs(Vector3.Dot(d, right)));
                    halfH = Mathf.Max(halfH, Mathf.Abs(Vector3.Dot(d, up)));
                }
                float aspect = (Screen.width > 0 && Screen.height > 0) ? (float)Screen.width / Screen.height : 9f / 16f;
                float scale = Mathf.Max(halfH, halfW / aspect);
                halfW = halfW / scale * _fullSize;
                halfH = halfH / scale * _fullSize;

                Vector3 rel = _followTarget.position - _followCenter;
                float cu = Mathf.Clamp(Vector3.Dot(rel, up), -halfH * _followZoom, halfH * _followZoom);
                float cr = Mathf.Clamp(Vector3.Dot(rel, right), -halfW * _followZoom, halfW * _followZoom);
                Vector3 desired = _followCenter + up * cu + right * cr;
                _pivot = Vector3.Lerp(_pivot, desired, 1f - Mathf.Exp(-_followLerp * Time.deltaTime));
            }

            if (_camera == null) _camera = GetComponent<Camera>();
            if (_camera != null && _fullSize > 0.01f)
            {
                float size = _fullSize * (1f - (follow ? _followZoom * 0.7f : 0f));
                if (_maxViewHeight > 0.5f) size = Mathf.Min(size, _maxViewHeight);

                // 正交 size 是「垂直」半高：手机比 9:16 更窄，水平视野会被压缩，按比例补回来
                const float refAspect = 9f / 16f;
                float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : refAspect;
                if (aspect < refAspect) size *= refAspect / Mathf.Max(0.2f, aspect);
                _camera.orthographicSize = size;
            }

            transform.rotation = rotation;
            transform.position = _pivot - forward * _distance;
        }
    }
}


