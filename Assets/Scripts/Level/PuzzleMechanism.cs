using System;
using UnityEngine;

namespace Xunyi.Level
{
    /// <summary>
    /// 关卡机关抽象基类（旋转飞檐、升降石台、折纸展开桥、摆渡 NPC、升降平面、借景门统一契约）。
    /// 通道（channel）：同一机关可在不同状态放行不同路段，例如摆渡船 0=靠近岸、1=靠远岸。
    /// </summary>
    public abstract class PuzzleMechanism : MonoBehaviour
    {
        private static int _activeInteractions;

        public static bool InputBlocked { get; set; }
        public static bool IsAnyInteracting => _activeInteractions > 0;

        public abstract bool IsAligned { get; }
        public abstract bool IsInteracting { get; }

        /// <summary>某通道当前是否放行。默认仅通道 0 = 对齐。</summary>
        public virtual bool IsOpen(int channel) => channel == 0 && IsAligned;

        /// <summary>任一通道放行（用于路径灯显示）。</summary>
        public virtual bool HasAnyOpenChannel => IsAligned;

        public event Action<PuzzleMechanism, bool> OnAlignmentChanged;

        [Header("状态提示")]
        [SerializeField] protected Color _alignedAccent = new Color(0.95f, 0.76f, 0.34f, 1f);
        [SerializeField, Range(0f, 0.75f)] protected float _alignedBlend = 0.30f;
        [SerializeField] protected Color _pulseColor = new Color(1.0f, 0.86f, 0.42f, 1f);

        private Renderer[] _cachedRenderers;
        private Color[] _originalColors;
        private bool[] _hasBaseColor;
        private MaterialPropertyBlock _mpb;
        private bool? _lastAlignedState;
        private float _pulseTimer;
        private bool _countedInteracting;

        public static void ResetGlobalInteractionState()
        {
            _activeInteractions = 0;
            InputBlocked = false;
        }

        protected virtual void Awake() => CacheRendererColors();
        protected virtual void OnDisable() => SetInteractingCounted(false);
        protected virtual void OnDestroy() => SetInteractingCounted(false);

        public virtual void SnapImmediately() { }

        public void PulseHint() => _pulseTimer = 0.8f;

        /// <summary>多通道机关状态变化时主动通知总控刷新 HUD 与路径灯。</summary>
        protected void NotifyStateChanged() => OnAlignmentChanged?.Invoke(this, IsAligned);

        protected void CacheRendererColors()
        {
            _cachedRenderers = GetComponentsInChildren<Renderer>(true);
            _originalColors = new Color[_cachedRenderers.Length];
            _hasBaseColor = new bool[_cachedRenderers.Length];
            _mpb = new MaterialPropertyBlock();

            for (int i = 0; i < _cachedRenderers.Length; i++)
            {
                Renderer r = _cachedRenderers[i];
                if (r == null || r.sharedMaterial == null) continue;
                if (r.sharedMaterial.HasProperty("_BaseColor"))
                {
                    _originalColors[i] = r.sharedMaterial.GetColor("_BaseColor");
                    _hasBaseColor[i] = true;
                }
                else if (r.sharedMaterial.HasProperty("_Color"))
                {
                    _originalColors[i] = r.sharedMaterial.GetColor("_Color");
                    _hasBaseColor[i] = true;
                }
            }
        }

        protected void SetInteractingCounted(bool active)
        {
            if (_countedInteracting == active) return;
            _countedInteracting = active;
            _activeInteractions = Mathf.Max(0, _activeInteractions + (active ? 1 : -1));
        }

        protected void TickVisualFeedback(bool suppressAudio = false)
        {
            bool aligned = IsAligned;
            bool stateChanged = !_lastAlignedState.HasValue || _lastAlignedState.Value != aligned;

            if (stateChanged)
            {
                bool hadPrev = _lastAlignedState.HasValue;
                _lastAlignedState = aligned;
                if (hadPrev && aligned && !suppressAudio)
                    Xunyi.Audio.SfxSynth.PlayAlignedChime();
                if (hadPrev)
                    OnAlignmentChanged?.Invoke(this, aligned);
            }

            bool pulsing = _pulseTimer > 0f;
            if (pulsing)
                _pulseTimer = Mathf.Max(0f, _pulseTimer - Time.deltaTime);

            if (!stateChanged && !pulsing) return;

            float p = pulsing ? Mathf.Sin((_pulseTimer / 0.8f) * Mathf.PI * 3f) * 0.5f + 0.5f : 0f;
            ApplyVisualTint(aligned, p);
        }

        protected void ForceRefreshTint()
        {
            if (_cachedRenderers == null) CacheRendererColors();
            ApplyVisualTint(IsAligned, 0f);
        }

        private void ApplyVisualTint(bool aligned, float pulseStrength)
        {
            if (_cachedRenderers == null || _mpb == null) return;

            for (int i = 0; i < _cachedRenderers.Length; i++)
            {
                Renderer r = _cachedRenderers[i];
                if (r == null || !_hasBaseColor[i]) continue;

                Color target = _originalColors[i];
                if (aligned) target = Color.Lerp(target, _alignedAccent, _alignedBlend);
                if (pulseStrength > 0.001f) target = Color.Lerp(target, _pulseColor, pulseStrength * 0.65f);

                r.GetPropertyBlock(_mpb);
                if (r.sharedMaterial.HasProperty("_BaseColor")) _mpb.SetColor("_BaseColor", target);
                if (r.sharedMaterial.HasProperty("_Color")) _mpb.SetColor("_Color", target);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}
