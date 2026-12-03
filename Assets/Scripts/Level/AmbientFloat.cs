using UnityEngine;

namespace Xunyi.Level
{
    /// <summary>
    /// 轻量化国风氛围动效：用于祥云漂浮、宫灯摇曳、莲叶轻荡、宝顶流光缓转。
    /// </summary>
    public sealed class AmbientFloat : MonoBehaviour
    {
        [SerializeField] private Vector3 _bobAmplitude = new Vector3(0f, 0.35f, 0f);
        [SerializeField] private float _bobSpeed = 1.1f;
        [SerializeField] private Vector3 _rotateSpeed = Vector3.zero;
        [SerializeField] private float _phaseOffset;

        private Vector3 _originLocal;

        public void Configure(Vector3 bobAmplitude, float bobSpeed, Vector3 rotateSpeed, float phaseOffset = 0f)
        {
            _bobAmplitude = bobAmplitude;
            _bobSpeed = bobSpeed;
            _rotateSpeed = rotateSpeed;
            _phaseOffset = phaseOffset;
        }

        private void Start()
        {
            _originLocal = transform.localPosition;
        }

        private void Update()
        {
            float t = Time.time * _bobSpeed + _phaseOffset;
            if (_bobAmplitude.sqrMagnitude > 0.0001f)
            {
                transform.localPosition = _originLocal + _bobAmplitude * Mathf.Sin(t);
            }

            if (_rotateSpeed.sqrMagnitude > 0.0001f)
            {
                transform.Rotate(_rotateSpeed * Time.deltaTime, Space.Self);
            }
        }
    }
}
