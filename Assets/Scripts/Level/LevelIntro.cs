using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Xunyi.Level
{
    /// <summary>
    /// 国风卷轴进场幕布：展示关卡名与卷次副标题，停留后优雅淡出；
    /// 停留满 0.55 秒后轻触屏幕可提前淡出。期间通过 PuzzleMechanism.InputBlocked 冻结场景交互。
    /// </summary>
    public sealed class LevelIntro : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Text _title;
        [SerializeField] private Text _subtitle;
        [SerializeField] private string _titleText = "西安大雁塔";
        [SerializeField] private string _subtitleText = "第一卷 · 盛唐六重飞檐";
        [SerializeField, Range(0.5f, 6f)] private float _holdSeconds = 1.8f;
        [SerializeField, Range(0.1f, 3f)] private float _fadeSeconds = 0.75f;

        public bool IsPlaying { get; private set; }

        private void OnDisable()
        {
            if (IsPlaying)
            {
                IsPlaying = false;
                PuzzleMechanism.InputBlocked = false;
            }
        }

        private IEnumerator Start()
        {
            IsPlaying = true;
            PuzzleMechanism.InputBlocked = true;

            if (_title != null) _title.text = _titleText;
            if (_subtitle != null) _subtitle.text = _subtitleText;
            if (_group != null)
            {
                _group.alpha = 1f;
                _group.blocksRaycasts = true;
            }

            float held = 0f;
            while (held < _holdSeconds)
            {
                held += Time.unscaledDeltaTime;
                if (held >= 0.55f && Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
                    break;
                yield return null;
            }

            float elapsed = 0f;
            while (elapsed < _fadeSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / _fadeSeconds));
                if (_group != null) _group.alpha = 1f - t;
                yield return null;
            }

            if (_group != null)
            {
                _group.alpha = 0f;
                _group.blocksRaycasts = false;
            }

            IsPlaying = false;
            PuzzleMechanism.InputBlocked = false;
            gameObject.SetActive(false);
        }
    }
}
