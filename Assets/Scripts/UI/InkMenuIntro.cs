using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Xunyi.UI
{
    /// <summary>
    /// 主菜单水墨开场：
    ///   ① 宣纸底色由实到透（像被水化开）
    ///   ② 一道墨线自中心向两侧晕开
    ///   ③ 标题淡入、略微上浮放大
    ///   ④ 四枚按钮错峰淡入
    ///   ⑤ 背景墨点长期缓慢漂移，画面始终“活”着
    /// 全部使用 unscaledDeltaTime，不受 Time.timeScale 影响。
    /// </summary>
    public sealed class InkMenuIntro : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _paperWash;
        [SerializeField] private RectTransform _inkLine;
        [SerializeField] private CanvasGroup _titleGroup;
        [SerializeField] private RectTransform _titleRect;
        [SerializeField] private CanvasGroup[] _staggerGroups;
        [SerializeField] private float[] _staggerDelays;
        [SerializeField] private RectTransform[] _drifters;
        [SerializeField] private float[] _driftSpeeds;

        private Vector2 _titleHome;
        private Vector2[] _driftHomes;
        private float _time;
        private bool _played;

        public void Configure(CanvasGroup paperWash, RectTransform inkLine, CanvasGroup titleGroup, RectTransform titleRect,
            CanvasGroup[] staggerGroups, float[] staggerDelays, RectTransform[] drifters, float[] driftSpeeds)
        {
            _paperWash = paperWash;
            _inkLine = inkLine;
            _titleGroup = titleGroup;
            _titleRect = titleRect;
            _staggerGroups = staggerGroups;
            _staggerDelays = staggerDelays;
            _drifters = drifters;
            _driftSpeeds = driftSpeeds;
            if (_titleRect != null) _titleHome = _titleRect.anchoredPosition;
        }

        private void OnEnable()
        {
            _time = 0f;
            _played = false;
            if (_titleRect != null) _titleHome = _titleRect.anchoredPosition;
            CacheDriftHomes();
        }

        private void CacheDriftHomes()
        {
            if (_drifters == null) { _driftHomes = null; return; }
            if (_driftHomes != null && _driftHomes.Length == _drifters.Length) return;
            _driftHomes = new Vector2[_drifters.Length];
            for (int i = 0; i < _drifters.Length; i++)
                if (_drifters[i] != null) _driftHomes[i] = _drifters[i].anchoredPosition;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _time += dt;

            // ①②③④ 开场序列
            if (_paperWash != null)
            {
                float t = Mathf.Clamp01(_time / 1.25f);
                _paperWash.alpha = 1f - Mathf.SmoothStep(0f, 1f, t);
            }

            if (_inkLine != null)
            {
                float t = Mathf.Clamp01((_time - 0.15f) / 0.85f);
                float e = Mathf.SmoothStep(0f, 1f, t);
                _inkLine.localScale = new Vector3(Mathf.Max(0.001f, e), 1f, 1f);
                CanvasGroup lineGroup = _inkLine.GetComponent<CanvasGroup>();
                if (lineGroup != null) lineGroup.alpha = Mathf.Clamp01(e * 1.4f);
            }

            if (_titleGroup != null)
            {
                float t = Mathf.Clamp01((_time - 0.45f) / 1.0f);
                float e = Mathf.SmoothStep(0f, 1f, t);
                _titleGroup.alpha = e;
                if (_titleRect != null)
                {
                    _titleRect.anchoredPosition = _titleHome + new Vector2(0f, Mathf.Lerp(-26f, 0f, e));
                    float s = Mathf.Lerp(0.94f, 1f, e);
                    _titleRect.localScale = new Vector3(s, s, 1f);
                }
            }

            if (_staggerGroups != null)
            {
                for (int i = 0; i < _staggerGroups.Length; i++)
                {
                    if (_staggerGroups[i] == null) continue;
                    float delay = (_staggerDelays != null && i < _staggerDelays.Length) ? _staggerDelays[i] : 1.0f + i * 0.12f;
                    float t = Mathf.Clamp01((_time - delay) / 0.45f);
                    _staggerGroups[i].alpha = Mathf.SmoothStep(0f, 1f, t);
                }
            }

            // ⑤ 墨点漂移（缓慢、循环、无累积误差）
            if (_drifters != null)
            {
                CacheDriftHomes();
                for (int i = 0; i < _drifters.Length; i++)
                {
                    RectTransform r = _drifters[i];
                    if (r == null) continue;
                    float speed = (_driftSpeeds != null && i < _driftSpeeds.Length) ? _driftSpeeds[i] : 1f;
                    float phase = i * 1.7f;
                    float x = Mathf.Sin(_time * 0.11f * speed + phase) * 34f;
                    float y = Mathf.Cos(_time * 0.07f * speed + phase * 1.3f) * 22f;
                    float s = 1f + Mathf.Sin(_time * 0.09f * speed + phase) * 0.05f;
                    Vector2 home = (_driftHomes != null && i < _driftHomes.Length) ? _driftHomes[i] : Vector2.zero;
                    r.anchoredPosition = home + new Vector2(x, y);
                    r.localScale = new Vector3(s, s, 1f);
                }
            }
        }
    }
}
