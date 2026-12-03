using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Xunyi.Audio;
using Xunyi.Level;

namespace Xunyi.UI
{
    /// <summary>
    /// 主菜单总控：四个入口按钮、三个子面板显隐、白场转场、第 1~4 关直达加载及寻遗成就展示。
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        private static readonly string[] DefaultLevelScenes = { "Level1", "Level2", "Level3", "Level4" };
        private static readonly string[] AchievementTitles =
        {
            "登雁塔 · 西安大雁塔",
            "游沧浪 · 苏州沧浪亭",
            "探莫高 · 敦煌莫高窟",
            "瞻太和 · 紫禁太和殿",
        };

        [Header("根节点")]
        [SerializeField] private GameObject _mainMenuRoot;
        [SerializeField] private GameObject _settingsPanel;
        [SerializeField] private GameObject _achievementsPanel;
        [SerializeField] private GameObject _levelsPanel;

        [Header("成就文案（可选）")]
        [SerializeField] private Text _achievementsText;

        [Header("转场")]
        [SerializeField] private ScreenFader _fader;
        [SerializeField, Range(0.05f, 2f)] private float _fadeToWhiteDuration = 0.35f;
        [SerializeField, Range(0f, 3f)] private float _loadingHoldDuration = 0.35f;
        [SerializeField, Range(0.05f, 2f)] private float _fadeFromWhiteDuration = 0.40f;

        [Header("场景")]
        [Tooltip("必须与 Build Settings 里的关卡场景名一致")]
        [SerializeField] private string _firstLevelScene = "Level1";
        [SerializeField] private string[] _levelScenes = { "Level1", "Level2", "Level3", "Level4" };

        [Header("设置")]
        [SerializeField] private SettingsPanelController _settings;

        private bool _transitioning;

        private void Awake()
        {
            Level1Director.ResetStaticState();
            if (_settings != null) _settings.ApplyFromPrefs();
            if (_fader != null) _fader.SetAlphaImmediate(0f);
            ShowMainMenu();
        }

        // ---------- 主菜单入口 ----------

        public void OnStartGame()
        {
            if (_transitioning) return;
            SfxSynth.PlayUiClick();
            StartCoroutine(StartGameRoutine());
        }

        private IEnumerator StartGameRoutine()
        {
            _transitioning = true;
            SetMenuInteractable(false);

            if (_fader != null) yield return _fader.FadeTo(1f, _fadeToWhiteDuration);
            yield return new WaitForSecondsRealtime(_loadingHoldDuration);

            LoadScene(_firstLevelScene);
        }

        public void OpenSettings()
        {
            SfxSynth.PlayUiClick();
            ShowPanel(_settingsPanel);
        }

        public void OpenAchievements()
        {
            SfxSynth.PlayUiClick();
            RefreshAchievementsText();
            ShowPanel(_achievementsPanel);
        }

        public void OpenLevels()
        {
            SfxSynth.PlayUiClick();
            ShowPanel(_levelsPanel);
        }

        public void BackToMainMenu()
        {
            SfxSynth.PlayUiClick();
            ShowMainMenu();
        }

        /// <summary>关卡面板的 4 个按钮共用，参数 1~4 由 Inspector 传入。</summary>
        public void EnterLevel(int level)
        {
            if (_transitioning) return;
            SfxSynth.PlayUiClick();

            string sceneName = ResolveLevelScene(level);
            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogWarning("[MainMenuController] 无效关卡编号：" + level);
                return;
            }

            StartCoroutine(EnterLevelRoutine(sceneName));
        }

        private string ResolveLevelScene(int level)
        {
            int idx = level - 1;
            if (_levelScenes != null && idx >= 0 && idx < _levelScenes.Length && !string.IsNullOrEmpty(_levelScenes[idx]))
                return _levelScenes[idx];

            if (idx >= 0 && idx < DefaultLevelScenes.Length)
                return DefaultLevelScenes[idx];

            return level == 1 ? _firstLevelScene : null;
        }

        private IEnumerator EnterLevelRoutine(string sceneName)
        {
            _transitioning = true;
            SetMenuInteractable(false);

            if (_fader != null) yield return _fader.FadeTo(1f, _fadeToWhiteDuration);
            LoadScene(sceneName);
        }

        private void LoadScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogError("[MainMenuController] 场景名称为空。");
                StartCoroutine(RecoverFromFailedLoad());
                return;
            }

            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError("[MainMenuController] 场景未加入 Build Settings：" + sceneName
                    + "。请先执行菜单 Tools/寻遗/一键构建全部关卡（1-4关+主菜单）。");
                StartCoroutine(RecoverFromFailedLoad());
                return;
            }

            Level1Director.ResetStaticState();
            SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
        }

        private IEnumerator RecoverFromFailedLoad()
        {
            if (_fader != null) yield return _fader.FadeTo(0f, _fadeFromWhiteDuration);
            _transitioning = false;
            SetMenuInteractable(true);
        }

        private void RefreshAchievementsText()
        {
            if (_achievementsText == null && _achievementsPanel != null)
            {
                Transform t = _achievementsPanel.transform.Find("Placeholder");
                if (t != null) _achievementsText = t.GetComponent<Text>();
            }
            if (_achievementsText == null) return;

            int clearedCount = 0;
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < AchievementTitles.Length; i++)
            {
                bool cleared = VictoryPanel.IsLevelCleared(i + 1);
                if (cleared) clearedCount++;
                sb.Append(cleared ? "【已解锁】" : "【未解锁】");
                sb.Append(AchievementTitles[i]);
                if (i < AchievementTitles.Length - 1) sb.Append('\n');
            }

            if (clearedCount == 0)
            {
                sb.Append("\n\n踏入古建遗迹，点亮全部四卷寻遗印记");
            }
            else if (clearedCount == AchievementTitles.Length)
            {
                sb.Append("\n\n寻遗礼成 · 四卷古建已悉数通关");
            }

            _achievementsText.text = sb.ToString();
        }

        // ---------- 面板显隐 ----------

        public void ShowMainMenu()
        {
            SetActive(_mainMenuRoot, true);
            SetActive(_settingsPanel, false);
            SetActive(_achievementsPanel, false);
            SetActive(_levelsPanel, false);
        }

        public void ShowPanel(GameObject panel)
        {
            SetActive(_mainMenuRoot, false);
            SetActive(_settingsPanel, false);
            SetActive(_achievementsPanel, false);
            SetActive(_levelsPanel, false);
            SetActive(panel, true);
        }

        private void SetMenuInteractable(bool value)
        {
            if (_mainMenuRoot == null) return;
            foreach (Button button in _mainMenuRoot.GetComponentsInChildren<Button>(true))
                button.interactable = value;
        }

        private static void SetActive(GameObject target, bool value)
        {
            if (target != null && target.activeSelf != value) target.SetActive(value);
        }
    }
}
