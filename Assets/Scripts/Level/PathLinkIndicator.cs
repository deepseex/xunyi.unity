using UnityEngine;

namespace Xunyi.Level
{
    /// <summary>
    /// 路径连通状态 3D 指示器（如莲花灯柱、榫卯玉印、石灯笼光芯）。
    /// 不可走时呈沉暗朱灰静止态，连通可走时绽放暖金琉璃光华并柔和律动。
    /// </summary>
    public sealed class PathLinkIndicator : MonoBehaviour
    {
        [SerializeField] private Renderer[] _targets;
        [SerializeField] private Transform _floatVisual;
        [SerializeField] private Color _lockedColor = new Color(0.45f, 0.24f, 0.22f, 1f);
        [SerializeField] private Color _openColor = new Color(0.98f, 0.80f, 0.32f, 1f);
        [SerializeField] private Color _pulseColor = new Color(1.0f, 0.48f, 0.24f, 1f);

        private MaterialPropertyBlock _mpb;
        private Vector3 _baseLocalPos;
        private bool _isOpen;
        private float _pulseTimer;

        public bool IsOpen => _isOpen;

        private void Awake()
        {
            if (_targets == null || _targets.Length == 0)
                _targets = GetComponentsInChildren<Renderer>(true);
            if (_floatVisual == null)
                _floatVisual = transform;

            _baseLocalPos = _floatVisual.localPosition;
            _mpb = new MaterialPropertyBlock();
            ApplyColor(_lockedColor);
        }

        public void SetOpen(bool open)
        {
            _isOpen = open;
            ApplyColor(open ? _openColor : _lockedColor);
        }

        /// <summary>当前节点前方受阻时闪烁提醒。</summary>
        public void PulseBlocked()
        {
            _pulseTimer = 0.8f;
        }

        private void Update()
        {
            if (_pulseTimer > 0f)
            {
                _pulseTimer = Mathf.Max(0f, _pulseTimer - Time.deltaTime);
                float p = Mathf.Sin((_pulseTimer / 0.8f) * Mathf.PI * 4f) * 0.5f + 0.5f;
                ApplyColor(Color.Lerp(_isOpen ? _openColor : _lockedColor, _pulseColor, p));
            }
            else if (_isOpen)
            {
                float breath = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.6f);
                ApplyColor(Color.Lerp(_openColor * 0.88f, _openColor * 1.12f, breath));
            }

            if (_floatVisual != null)
            {
                if (_isOpen)
                {
                    _floatVisual.Rotate(0f, 42f * Time.deltaTime, 0f, Space.Self);
                    Vector3 p = _baseLocalPos;
                    p.y += Mathf.Sin(Time.time * 2.4f) * 0.14f;
                    _floatVisual.localPosition = p;
                }
                else
                {
                    _floatVisual.localPosition = Vector3.Lerp(_floatVisual.localPosition, _baseLocalPos, Time.deltaTime * 6f);
                }
            }
        }

        private void ApplyColor(Color c)
        {
            if (_targets == null || _mpb == null) return;
            c.a = 1f;
            for (int i = 0; i < _targets.Length; i++)
            {
                Renderer r = _targets[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseColor"))
                    _mpb.SetColor("_BaseColor", c);
                if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_Color"))
                    _mpb.SetColor("_Color", c);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}
