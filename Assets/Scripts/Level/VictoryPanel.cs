using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Xunyi.Audio;

namespace Xunyi.Level
{
    /// <summary>
    /// 国风通关卷轴面板：展示插画、诗词题记、通关印章，以及“下一关 / 重玩本关 / 返回主菜单”按钮。
    /// 打开时自动播放五声音阶雅乐并持久化记录关卡通关成就。
    /// </summary>
    public sealed class VictoryPanel : MonoBehaviour
    {
        public const string ClearedKeyPrefix = "xunyi.level.cleared.";

        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform _cardRoot;
        [SerializeField, Range(0.1f, 1.5f)] private float _showSeconds = 0.5f;

        [Header("关卡流转")]
        [SerializeField] private int _levelNumber = 1;
        [SerializeField] private string _currentSceneName = "Level1";
        [SerializeField] private string _nextSceneName = "Level2";
        [SerializeField] private string _menuSceneName = "SampleScene";

        private bool _loading;

        public bool IsOpen => gameObject.activeSelf;

        public void Show()
        {
            if (IsOpen) return;

            RecordCleared(_levelNumber);
            PuzzleMechanism.InputBlocked = true;
            gameObject.SetActive(true);
            SfxSynth.PlayVictory();

            StopAllCoroutines();
            StartCoroutine(ShowRoutine());
        }

        public void Hide()
        {
            PuzzleMechanism.InputBlocked = false;
            gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            if (!_loading) PuzzleMechanism.InputBlocked = false;
        }

        private IEnumerator ShowRoutine()
        {
            if (_group == null) yield break;

            _group.alpha = 0f;
            _group.blocksRaycasts = true;
            _group.interactable = true;

            Vector3 startScale = Vector3.one * 0.94f;
            if (_cardRoot != null) _cardRoot.localScale = startScale;

            float elapsed = 0f;
            while (elapsed < _showSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / _showSeconds));
                _group.alpha = t;
                if (_cardRoot != null)
                    _cardRoot.localScale = Vector3.Lerp(startScale, Vector3.one, t);
                yield return null;
            }

            _group.alpha = 1f;
            if (_cardRoot != null) _cardRoot.localScale = Vector3.one;
        }

        /// <summary>“下一关”按钮（最后一关自动返回主菜单）。</summary>
        public void OnNextLevel()
        {
            if (_loading) return;
            SfxSynth.PlayUiClick();

            string target = string.IsNullOrEmpty(_nextSceneName) ? _menuSceneName : _nextSceneName;
            LoadTargetScene(target);
        }

        /// <summary>“重玩本关”按钮。</summary>
        public void OnReplayLevel()
        {
            if (_loading) return;
            SfxSynth.PlayUiClick();

            string target = string.IsNullOrEmpty(_currentSceneName)
                ? SceneManager.GetActiveScene().name
                : _currentSceneName;
            LoadTargetScene(target);
        }

        /// <summary>“返回主菜单”按钮。</summary>
        public void OnReturnMenu()
        {
            if (_loading) return;
            SfxSynth.PlayUiClick();
            LoadTargetScene(string.IsNullOrEmpty(_menuSceneName) ? "SampleScene" : _menuSceneName);
        }

        private void LoadTargetScene(string sceneName)
        {
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogWarning("[VictoryPanel] 场景未加入 Build Settings：" + sceneName
                    + "，请先运行菜单 Tools/寻遗/一键构建全部关卡（1-4关+主菜单）。");
                return;
            }

            _loading = true;
            Level1Director.ResetStaticState();
            SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
        }

        public static void RecordCleared(int levelNumber)
        {
            if (levelNumber <= 0) return;
            PlayerPrefs.SetInt(ClearedKeyPrefix + levelNumber, 1);
            PlayerPrefs.Save();
        }

        public static bool IsLevelCleared(int levelNumber)
        {
            return PlayerPrefs.GetInt(ClearedKeyPrefix + levelNumber, 0) == 1;
        }
    }
}
