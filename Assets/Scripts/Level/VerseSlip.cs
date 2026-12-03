using UnityEngine;
using UnityEngine.UI;

namespace Xunyi.Level
{
    /// <summary>
    /// 题签：一枚宣纸竖签，逐字写出本关唱词，写完盖一方朱红印章后收起。
    /// 借鉴 code-poem-film 的「红点提笔写诗句、末句落印」的做法，用来把剧情真正摆到玩家眼前。
    /// </summary>
    public sealed class VerseSlip : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Text _title;
        [SerializeField] private Text _line;
        [SerializeField] private RectTransform _brush;
        [SerializeField] private RectTransform _seal;

        private string _target = "";
        private int _chars;
        private float _typeTimer;
        private float _stateTimer;
        private int _state;          // 0 淡入 1 书写 2 落印 3 停留 4 收起
        private float _sealScale = 1.6f;

        public bool IsPlaying => _state < 4;

        public void Configure(CanvasGroup group, Text title, Text line, RectTransform brush, RectTransform seal)
        {
            _group = group;
            _title = title;
            _line = line;
            _brush = brush;
            _seal = seal;
            if (_group != null) _group.alpha = 0f;
        }

        public void Play(string title, string line)
        {
            if (_group == null) return;
            _target = line ?? "";
            _chars = 0;
            _typeTimer = 0f;
            _state = 0;
            _stateTimer = 0f;
            _sealScale = 1.6f;
            if (_title != null) _title.text = title;
            if (_line != null) _line.text = "";
            if (_seal != null) _seal.localScale = Vector3.one * _sealScale;
            if (_seal != null) _seal.gameObject.SetActive(false);
            _group.alpha = 0f;
        }

        private void Update()
        {
            if (_group == null) return;

            switch (_state)
            {
                case 0: // 淡入
                    _stateTimer += Time.deltaTime;
                    _group.alpha = Mathf.Clamp01(_stateTimer / 0.35f);
                    if (_stateTimer >= 0.35f) { _state = 1; _stateTimer = 0f; }
                    break;

                case 1: // 逐字书写
                    _stateTimer += Time.deltaTime;
                    while (_stateTimer >= 0.055f && _chars < _target.Length)
                    {
                        _stateTimer -= 0.055f;
                        _chars++;
                        if (_line != null) _line.text = _target.Substring(0, _chars);
                        if (_brush != null)
                        {
                            // 笔尖随字迹在签上移动
                            int perLine = Mathf.Max(1, _line != null ? _line.text.Length : 1);
                            float t = _chars / (float)Mathf.Max(1, _target.Length);
                            _brush.localPosition = new Vector3(0f, 120f - 220f * t, 0f);
                        }
                    }
                    if (_chars >= _target.Length)
                    {
                        _state = 2; _stateTimer = 0f;
                        if (_brush != null) _brush.gameObject.SetActive(false);
                        if (_seal != null) _seal.gameObject.SetActive(true);
                        Xunyi.Audio.SfxSynth.PlayAlignedChime();
                    }
                    break;

                case 2: // 落印
                    _stateTimer += Time.deltaTime;
                    _sealScale = Mathf.Lerp(1.6f, 1f, Mathf.Clamp01(_stateTimer / 0.22f));
                    if (_seal != null) _seal.localScale = Vector3.one * _sealScale;
                    if (_stateTimer >= 0.22f) { _state = 3; _stateTimer = 0f; }
                    break;

                case 3: // 停留
                    _stateTimer += Time.deltaTime;
                    if (_stateTimer >= 3.2f) { _state = 4; _stateTimer = 0f; }
                    break;

                case 4: // 收起
                    _stateTimer += Time.deltaTime;
                    _group.alpha = Mathf.Clamp01(1f - _stateTimer / 0.45f);
                    if (_stateTimer >= 0.45f) { _state = 5; _group.alpha = 0f; }
                    break;
            }
        }
    }
}
