using UnityEngine;

namespace Xunyi.Audio
{
    /// <summary>
    /// 国风五声音阶程序化音效合成器（宫商角徵羽）。
    /// 无需外置音频素材，运行时按需合成并缓存 AudioClip，兼容 Editor / 桌面端 / WebGL。
    /// 可直接挂载在 AudioManager 上；若场景中未手动挂载，首次播放时会自动随常驻对象创建。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SfxSynth : MonoBehaviour
    {
        private const int SampleRate = 44100;
        private const string VolumeKey = "settings.volume";

        private static SfxSynth _instance;

        [SerializeField, Range(0f, 1.5f)] private float _sfxScale = 0.85f;

        private AudioSource _source;
        private AudioClip _rotateTickClip;
        private AudioClip _slideMoveClip;
        private AudioClip _alignedChimeClip;
        private AudioClip _stepClip;
        private AudioClip _blockedClip;
        private AudioClip _victoryClip;
        private AudioClip _uiClickClip;

        private float _lastRotateTime = -10f;
        private float _lastStepTime = -10f;

        public static SfxSynth Instance
        {
            get
            {
                if (_instance != null) return _instance;

                _instance = FindObjectOfType<SfxSynth>();
                if (_instance != null) return _instance;

                if (AudioManager.Instance != null)
                {
                    _instance = AudioManager.Instance.gameObject.AddComponent<SfxSynth>();
                    return _instance;
                }

                GameObject go = new GameObject("SfxSynth");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<SfxSynth>();
                return _instance;
            }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(this);
                return;
            }

            _instance = this;
            if (transform.parent == null) DontDestroyOnLoad(gameObject);

            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = false;
            _source.spatialBlend = 0f;

            BuildClips();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private float MasterVolume()
        {
            float baseVol = AudioManager.Instance != null
                ? AudioManager.Instance.Volume
                : PlayerPrefs.GetFloat(VolumeKey, 0.8f);
            return Mathf.Clamp01(baseVol * _sfxScale);
        }

        /// <summary>机关旋转木构咔嗒声（带轻微防抖）。</summary>
        public static void PlayRotateTick()
        {
            SfxSynth s = Instance;
            if (s == null || s._rotateTickClip == null) return;
            if (Time.unscaledTime - s._lastRotateTime < 0.065f) return;
            s._lastRotateTime = Time.unscaledTime;
            s.PlayOneShot(s._rotateTickClip, 0.55f, Random.Range(0.95f, 1.07f));
        }

        /// <summary>石台/栈道滑移或升降声。</summary>
        public static void PlaySlideMove()
        {
            SfxSynth s = Instance;
            if (s == null || s._slideMoveClip == null) return;
            s.PlayOneShot(s._slideMoveClip, 0.52f, Random.Range(0.96f, 1.05f));
        }

        /// <summary>机关对齐接通时的青铜编钟/玉磬双音和鸣。</summary>
        public static void PlayAlignedChime()
        {
            SfxSynth s = Instance;
            if (s == null || s._alignedChimeClip == null) return;
            s.PlayOneShot(s._alignedChimeClip, 0.78f, 1f);
        }

        /// <summary>角色石阶轻履脚步声。</summary>
        public static void PlayStep()
        {
            SfxSynth s = Instance;
            if (s == null || s._stepClip == null) return;
            if (Time.unscaledTime - s._lastStepTime < 0.14f) return;
            s._lastStepTime = Time.unscaledTime;
            s.PlayOneShot(s._stepClip, 0.34f, Random.Range(0.92f, 1.10f));
        }

        /// <summary>前路未连通时的低沉木鱼/阻滞提示音。</summary>
        public static void PlayBlocked()
        {
            SfxSynth s = Instance;
            if (s == null || s._blockedClip == null) return;
            s.PlayOneShot(s._blockedClip, 0.65f, 1f);
        }

        /// <summary>通关五声音阶古筝/编钟上行雅乐。</summary>
        public static void PlayVictory()
        {
            SfxSynth s = Instance;
            if (s == null || s._victoryClip == null) return;
            s.PlayOneShot(s._victoryClip, 0.85f, 1f);
        }

        /// <summary>UI 按钮竹片轻击声。</summary>
        public static void PlayUiClick()
        {
            SfxSynth s = Instance;
            if (s == null || s._uiClickClip == null) return;
            s.PlayOneShot(s._uiClickClip, 0.45f, 1.02f);
        }

        private void PlayOneShot(AudioClip clip, float gain, float pitch)
        {
            if (_source == null || clip == null) return;
            float vol = MasterVolume() * gain;
            if (vol <= 0.001f) return;
            _source.pitch = pitch;
            _source.PlayOneShot(clip, vol);
        }

        private void BuildClips()
        {
            _rotateTickClip = CreateWoodTick("Sfx_RotateTick", 0.09f, 260f, 125f);
            _slideMoveClip = CreateStoneSlide("Sfx_SlideMove", 0.24f);
            _alignedChimeClip = CreatePentatonicChime("Sfx_AlignedChime");
            _stepClip = CreateWoodTick("Sfx_Step", 0.055f, 410f, 220f);
            _blockedClip = CreateWoodBlock("Sfx_Blocked", 0.18f, 165f);
            _victoryClip = CreateVictoryArpeggio("Sfx_Victory");
            _uiClickClip = CreateWoodTick("Sfx_UiClick", 0.05f, 520f, 310f);
        }

        private static AudioClip CreateWoodTick(string name, float duration, float startFreq, float endFreq)
        {
            int samples = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)samples;
                float freq = Mathf.Lerp(startFreq, endFreq, u);
                phase += 2f * Mathf.PI * freq / SampleRate;

                float env = Mathf.Exp(-t * 42f) * Mathf.Clamp01(t / 0.0025f);
                float body = Mathf.Sin(phase) * 0.75f + Mathf.Sin(phase * 2.4f) * 0.25f;
                data[i] = Mathf.Clamp(body * env, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateWoodBlock(string name, float duration, float freq)
        {
            int samples = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 18f) * Mathf.Clamp01(t / 0.004f);
                float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.72f
                           + Mathf.Sin(2f * Mathf.PI * (freq * 1.48f) * t) * 0.28f;
                data[i] = Mathf.Clamp(wave * env, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateStoneSlide(string name, float duration)
        {
            int samples = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[samples];
            uint seed = 0x51A7E123u;
            float lp = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)samples;
                seed = seed * 1664525u + 1013904223u;
                float noise = ((seed & 0xFFFFu) / 32768f) - 1f;
                lp += (noise - lp) * 0.06f;

                float env = Mathf.Sin(Mathf.PI * u) * 0.85f;
                float rumble = Mathf.Sin(2f * Mathf.PI * (95f + 35f * u) * t) * 0.4f;
                data[i] = Mathf.Clamp((lp * 1.4f + rumble) * env, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreatePentatonicChime(string name)
        {
            const float duration = 0.95f;
            int samples = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[samples];

            // 宫(C5=523.25) + 徵(G5=783.99) 错拍玉磬和鸣
            float[] freqs = { 523.25f, 783.99f };
            float[] delays = { 0f, 0.08f };

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float sum = 0f;
                for (int n = 0; n < freqs.Length; n++)
                {
                    float dt = t - delays[n];
                    if (dt < 0f) continue;
                    float env = Mathf.Exp(-dt * 4.4f) * Mathf.Clamp01(dt / 0.005f);
                    float f = freqs[n];
                    float bell = Mathf.Sin(2f * Mathf.PI * f * dt) * 0.65f
                               + Mathf.Sin(2f * Mathf.PI * f * 2.0f * dt) * 0.22f * Mathf.Exp(-dt * 3f)
                               + Mathf.Sin(2f * Mathf.PI * f * 2.98f * dt) * 0.13f * Mathf.Exp(-dt * 7f);
                    sum += bell * env * 0.55f;
                }
                data[i] = Mathf.Clamp(sum, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateVictoryArpeggio(string name)
        {
            const float duration = 2.0f;
            int samples = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[samples];

            // 五声音阶：宫(C5) 商(D5) 角(E5) 徵(G5) 羽(A5) 高宫(C6)
            float[] notes = { 523.25f, 587.33f, 659.25f, 783.99f, 880.00f, 1046.50f };
            float[] times = { 0.00f, 0.13f, 0.26f, 0.40f, 0.55f, 0.72f };

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float sum = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float dt = t - times[n];
                    if (dt < 0f) continue;
                    float decay = (n == notes.Length - 1) ? 2.2f : 4.2f;
                    float env = Mathf.Exp(-dt * decay) * Mathf.Clamp01(dt / 0.006f);
                    float f = notes[n];
                    float guzheng = Mathf.Sin(2f * Mathf.PI * f * dt) * 0.64f
                                  + Mathf.Sin(2f * Mathf.PI * f * 2f * dt) * 0.24f * Mathf.Exp(-dt * 2.5f)
                                  + Mathf.Sin(2f * Mathf.PI * f * 3f * dt) * 0.12f * Mathf.Exp(-dt * 5.5f);
                    sum += guzheng * env * 0.34f;
                }
                data[i] = Mathf.Clamp(sum, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
