using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Xunyi.Level
{
    /// <summary>
    /// 遗灵对话面板：底部宣纸卡 + 打字机效果 + 「…」续句提示。
    /// 由关卡构建器创建并挂在 Canvas 下，遗灵轻点即可唤起。
    /// </summary>
    public sealed class CompanionDialoguePanel : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Text _speaker;
        [SerializeField] private Text _body;
        [SerializeField] private Text _continueHint;

        private string[] _lines;
        private int _index;
        private float _typeTimer;
        private int _visibleChars;
        private bool _typing;
        private Coroutine _routine;

        public bool IsOpen => _group != null && _group.alpha > 0.01f;

        public void Configure(CanvasGroup group, Text speaker, Text body, Text continueHint)
        {
            _group = group;
            _speaker = speaker;
            _body = body;
            _continueHint = continueHint;
            if (_group != null) _group.alpha = 0f;
            if (_continueHint != null) _continueHint.text = "";
        }

        public void Open(string[] lines, string speakerName)
        {
            if (lines == null || lines.Length == 0) return;
            _lines = lines;
            _index = 0;
            if (_speaker != null) _speaker.text = speakerName;
            if (_group != null) _group.alpha = 1f;
            ShowLine();
        }

        public void Close()
        {
            if (_routine != null) { StopCoroutine(_routine); _routine = null; }
            if (_group != null) _group.alpha = 0f;
        }

        /// <summary>轻点面板：正在打字则立刻显示整句，否则进入下一句。</summary>
        public void Advance()
        {
            if (!IsOpen) return;
            if (_typing)
            {
                _visibleChars = _body != null ? _body.text.Length : 0;
                _typing = false;
                if (_continueHint != null) _continueHint.text = "▾";
                return;
            }
            _index++;
            if (_index >= _lines.Length) { Close(); return; }
            ShowLine();
        }

        private void ShowLine()
        {
            _visibleChars = 0;
            _typing = true;
            if (_body != null) _body.text = "";
            if (_continueHint != null) _continueHint.text = "";
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(TypeRoutine());
        }

        private IEnumerator TypeRoutine()
        {
            float perChar = 0.035f;
            while (_typing && _index < _lines.Length)
            {
                _typeTimer += Time.deltaTime;
                while (_typeTimer >= perChar && _visibleChars < _lines[_index].Length)
                {
                    _typeTimer -= perChar;
                    _visibleChars++;
                    if (_body != null) _body.text = _lines[_index].Substring(0, _visibleChars);
                }
                if (_visibleChars >= _lines[_index].Length)
                {
                    _typing = false;
                    if (_continueHint != null) _continueHint.text = "▾";
                    yield break;
                }
                yield return null;
            }
        }
    }
}
