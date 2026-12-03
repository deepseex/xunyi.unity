using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Xunyi.Audio;

namespace Xunyi.Level
{
    /// <summary>
    /// 「借景」视错觉门（中国园林对景/借景 + 纪念碑谷式透视谜题）。
    /// 镜头转到指定方位角时门才接通；也支持直接拍门：轻点门体会平滑把镜头转到对齐方位，
    /// 避免玩家不知道怎么操作而卡关。
    /// </summary>
    public sealed class PerspectiveGate : PuzzleMechanism
    {
        [SerializeField] private float _requiredYaw = 45f;
        [SerializeField, Range(5f, 45f)] private float _tolerance = 30f;
        [Tooltip("拍门判定范围（门体局部空间，宽/高）")]
        [SerializeField] private Vector2 _tapExtent = new Vector2(3.6f, 5.8f);

        private CameraOrbit _orbit;
        private Camera _camera;
        private float _interactTimer;

        public override bool IsAligned
        {
            get
            {
                if (_orbit == null)
                {
                    Camera cam = Camera.main;
                    _orbit = cam != null ? cam.GetComponent<CameraOrbit>() : null;
                }
                return _orbit != null && Mathf.Abs(Mathf.DeltaAngle(_orbit.Yaw, _requiredYaw)) <= _tolerance;
            }
        }

        public override bool IsInteracting => _interactTimer > 0f;

        public void Configure(float requiredYaw, float tolerance)
        {
            _requiredYaw = requiredYaw;
            _tolerance = tolerance;
        }

        private void Update()
        {
            if (_interactTimer > 0f) _interactTimer -= Time.deltaTime;
            TickVisualFeedback();

            if (InputBlocked || Level1Director.IsCharacterMoving) return;

            Pointer pointer = Pointer.current;
            if (pointer == null) return;
            if (!pointer.press.wasReleasedThisFrame) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;

            Ray ray = _camera.ScreenPointToRay(pointer.position.ReadValue());
            Plane plane = new Plane(-transform.forward, transform.position);
            if (!plane.Raycast(ray, out float enter)) return;
            if (enter > 10000f) return;

            Vector3 local = transform.InverseTransformPoint(ray.GetPoint(enter));
            if (Mathf.Abs(local.x) > _tapExtent.x * 0.5f || local.y < -0.4f || local.y > _tapExtent.y) return;

            if (!IsAligned && _orbit != null)
            {
                _orbit.SnapYawTo(_requiredYaw);
                _interactTimer = 0.6f;
                SfxSynth.PlayAlignedChime();
                PulseHint();
            }
        }
    }
}
