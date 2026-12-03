using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Xunyi.Audio;

namespace Xunyi.Level
{
    /// <summary>
    /// 「秦腔残页」收集品：悬浮旋转的戏文残页，轻点后收入囊中并计入 HUD。
    /// 收集不影响通关，集齐 3 页可在胜利面板看到隐藏唱词（由 VictoryPanel 文案组装）。
    /// </summary>
    public sealed class CollectibleVerse : MonoBehaviour
    {
        private static int _count;
        private static int _total = 3;
        private static Text _hud;

        [SerializeField, Range(2f, 12f)] private float _spinSpeed = 3.2f;
        [SerializeField, Range(0.5f, 3f)] private float _bobAmplitude = 1.2f;

        private Vector3 _basePos;
        private bool _collected;
        private float _fade;

        public static void BindHud(Text hud, int total)
        {
            _hud = hud;
            _total = Mathf.Max(1, total);
            if (_hud != null) _hud.text = "残页 " + _count + "/" + _total;
        }

        public static void ResetCount()
        {
            _count = 0;
            if (_hud != null) _hud.text = "残页 0/" + _total;
        }

        public static int Count => _count;
        public static int Total => _total;

        private void Awake()
        {
            _basePos = transform.position;
        }

        private void Update()
        {
            if (_collected)
            {
                _fade += Time.deltaTime * 2.6f;
                transform.position += Vector3.up * Time.deltaTime * 2.2f;
                transform.localScale = Vector3.one * Mathf.Max(0.01f, 1f - _fade);
                if (_fade >= 1f) Destroy(gameObject);
                return;
            }

            transform.Rotate(0f, _spinSpeed * 60f * Time.deltaTime, 0f, Space.Self);
            transform.position = _basePos + Vector3.up * (Mathf.Sin(Time.time * 1.6f) * 0.08f * _bobAmplitude);

            if (PuzzleMechanism.InputBlocked || Level1Director.IsCharacterMoving) return;

            Pointer pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasReleasedThisFrame) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            Camera cam = Camera.main;
            if (cam == null) return;

            Ray ray = cam.ScreenPointToRay(pointer.position.ReadValue());
            if (!Physics.Raycast(ray, out RaycastHit hit, 10000f)) return;
            if (hit.collider.transform != transform && !hit.collider.transform.IsChildOf(transform)) return;

            Collect();
        }

        private void Collect()
        {
            if (_collected) return;
            _collected = true;
            _count = Mathf.Min(_count + 1, _total);
            if (_hud != null) _hud.text = "残页 " + _count + "/" + _total;
            SfxSynth.PlayAlignedChime();
            GetComponentInParent<Level1Director>()?.PulseCollectFeedback();
        }
    }
}
