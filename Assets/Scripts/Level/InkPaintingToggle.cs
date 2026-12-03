using System;
using UnityEngine;
using UnityEngine.UI;
using Xunyi.Rendering;

namespace Xunyi.Level
{
    /// <summary>
    /// 水墨渲染总开关（每关场景各挂一个）：HUD「水墨」按钮三态循环 浓墨 → 淡雅 → 关闭。
    /// 关闭仅停用后处理层，关卡逻辑零影响。
    /// </summary>
    public sealed class InkPaintingToggle : MonoBehaviour
    {
        public static bool IsActive { get; private set; } = true;

        /// <summary>当前模式名（浓墨 / 淡雅 / 关），按钮文字由此刷新。</summary>
        public event Action<string> ModeChanged;

        [SerializeField] private bool _inkOnStart = true;
        [SerializeField, Range(0f, 1f)] private float _strength = 0.85f;
        [SerializeField, Range(0f, 1f)] private float _lineStrength = 0.95f;
        [SerializeField, Range(0.5f, 4f)] private float _lineThickness = 1.6f;
        [SerializeField, Range(0f, 1f)] private float _inkWash = 0.75f;
        [SerializeField, Range(0f, 1f)] private float _paperTexture = 0.30f;
        [SerializeField, Range(0.8f, 2f)] private float _contrast = 1.28f;
        [SerializeField, Range(0f, 1f)] private float _whiteSpace = 0.55f;
        [SerializeField, Range(0f, 1.5f)] private float _vignette = 0.55f;
        [SerializeField] private Color _inkColor = new Color(0.09f, 0.08f, 0.08f, 1f);
        [SerializeField] private Color _paperColor = new Color(0.97f, 0.95f, 0.89f, 1f);
        [Tooltip("HUD 按钮文字（序列化引用，运行时由本组件直接刷新）")]
        [SerializeField] private Text _label;

        [NonSerialized] private int _mode;
        private static string[] ModeNames = { "浓", "淡", "关" };

        public bool IsOn => IsActive;
        public int Mode => _mode;

        private void Awake()
        {
            _mode = _inkOnStart ? 0 : 2;
            Apply();
        }

        private void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f3Key.wasPressedThisFrame) Cycle();
        }

        public void Toggle() => Cycle();

        public void Cycle()
        {
            _mode = (_mode + 1) % 3;
            Apply();
            Xunyi.Audio.SfxSynth.PlayUiClick();
        }

        public void SetModeLabel(Text label)
        {
            if (label == null) return;
            _label = label;
            ModeChanged -= OnModeChanged;
            ModeChanged += OnModeChanged;
            OnModeChanged(ModeNames[_mode]);
        }

        private void OnModeChanged(string name) { if (_label != null) _label.text = "水 墨 · " + name; }

        private void Apply()
        {
            bool off = _mode == 2;
            float soften = _mode == 1 ? 1f : 0f;

            IsActive = !off;
            Shader.SetGlobalFloat("_InkStrength", off ? 0f : _strength * (1f - soften * 0.28f));
            Shader.SetGlobalFloat("_InkLineStrength", off ? 0f : _lineStrength * (1f - soften * 0.35f));
            Shader.SetGlobalFloat("_InkLineThickness", _lineThickness);
            Shader.SetGlobalFloat("_InkWash", off ? 0f : _inkWash * (1f - soften * 0.45f));
            Shader.SetGlobalFloat("_InkPaper", off ? 0f : _paperTexture);
            Shader.SetGlobalFloat("_InkContrast", _contrast + soften * 0.08f);
            Shader.SetGlobalFloat("_InkWhite", Mathf.Clamp01(_whiteSpace + soften * 0.12f));
            Shader.SetGlobalFloat("_InkVignette", _vignette);
            Shader.SetGlobalFloat("_InkWashSteps", 5f);
            Shader.SetGlobalColor("_InkColor", _inkColor);
            Shader.SetGlobalColor("_PaperColor", _paperColor);

            if (ModeChanged != null) ModeChanged(ModeNames[_mode]);
            if (_label != null) _label.text = "水 墨 · " + ModeNames[_mode];
        }
    }
}
