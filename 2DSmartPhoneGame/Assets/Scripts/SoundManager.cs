using UnityEngine;

/// <summary>
/// 外部オーディオファイルに依存せず、C#コードによる動的サンプリング合成（シンセサイザー）で、
/// タイトル・ゲーム・リザルトの各シーン専用BGM、および各種タップSEを完全再生・常駐制御するサウンドマネージャーです。
/// </summary>
public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    private AudioSource bgmSource;
    private AudioSource seSource;

    private AudioClip titleBgmClip;
    private AudioClip gameBgmClip;
    private AudioClip resultBgmClip;

    private AudioClip normalTapSe;
    private AudioClip perfectTapSe;
    private AudioClip feverSe;

    // ゲーム開始時（どのシーンからでも起動時）に、このSoundManagerのGameObjectを動的生成して常駐させます
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoInitialize()
    {
        if (Instance == null)
        {
            GameObject soundManagerObj = new GameObject("SoundManager", typeof(SoundManager));
            DontDestroyOnLoad(soundManagerObj);
        }
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            InitializeAudioSources();
            CreateProceduralClips();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnEnable()
    {
        // シーン読み込みイベントを登録し、シーンが切り替わった時に自動でBGMが切り替わるようにします
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        SwitchBgmForScene(scene.name);
    }

    private void InitializeAudioSources()
    {
        // BGM用オーディオソースの初期化
        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.loop = true;
        bgmSource.volume = 0.22f;
        bgmSource.playOnAwake = false;

        // 効果音(SE)用オーディオソースの初期化
        seSource = gameObject.AddComponent<AudioSource>();
        seSource.volume = 0.45f;
        seSource.playOnAwake = false;
    }

    /// <summary>
    /// メモリ上で各シーン用のBGM波形および効果音を動的合成します
    /// </summary>
    private void CreateProceduralClips()
    {
        titleBgmClip = CreateTitleBgmClip();
        gameBgmClip = CreateGameBgmClip();
        resultBgmClip = CreateResultBgmClip();

        normalTapSe = CreateSeClip(750f, 0.07f, true); // ピコッ (高めの矩形波)
        perfectTapSe = CreatePerfectSeClip();           // シャキーン (アルペジオスイープ)
        feverSe = CreateFeverSeClip();                 // ドカーン (ノイズ混じり爆発音)
    }

    /// <summary>
    /// シーン名に基づいて自動的にBGMを適切に切り替えて再生します
    /// </summary>
    private void SwitchBgmForScene(string sceneName)
    {
        if (bgmSource == null) return;

        AudioClip targetClip = null;
        float targetVolume = 0.22f;

        switch (sceneName)
        {
            case "Title":
                targetClip = titleBgmClip;
                targetVolume = 0.20f; // タイトルは控えめに
                break;
            case "Game":
                targetClip = gameBgmClip;
                targetVolume = 0.22f; // ゲームプレイは標準音量
                break;
            case "Result":
                targetClip = resultBgmClip;
                targetVolume = 0.24f; // リザルトはスコアを見せるため少しだけボリューム増
                break;
        }

        if (targetClip != null)
        {
            // 既に同じBGMが流れている場合は再生し直さない (シーンリロード等への配慮)
            if (bgmSource.clip != targetClip)
            {
                bgmSource.clip = targetClip;
                bgmSource.pitch = 1.0f; // ピッチリセット
                bgmSource.volume = targetVolume;
                bgmSource.Play();
            }
        }
        else
        {
            bgmSource.Stop();
        }
    }

    /// <summary>
    /// BGMのピッチ（再生速度・高さ）を切り替えます。3連Perfectフィーバー中は1.3fを指定します。
    /// </summary>
    public void SetBgmSpeed(float multiplier)
    {
        if (bgmSource != null)
        {
            bgmSource.pitch = multiplier;
        }
    }

    private void PlaySe(AudioClip clip)
    {
        if (seSource != null && clip != null)
        {
            seSource.PlayOneShot(clip);
        }
    }

    public void PlayNormalTap() => PlaySe(normalTapSe);
    public void PlayPerfectTap() => PlaySe(perfectTapSe);
    public void PlayFeverActivation() => PlaySe(feverSe);

    // ==========================================
    //       レトロシンセ波形合成アルゴリズム
    // ==========================================

    /// <summary>
    /// 【タイトル専用BGM】明るくゆったりしたウェルカムテーマ
    /// </summary>
    private AudioClip CreateTitleBgmClip()
    {
        int sampleRate = 44100;
        float beatDuration = 0.32f; // ゆったりテンポ
        int notesCount = 16;
        float totalDuration = beatDuration * notesCount;
        int numSamples = (int)(sampleRate * totalDuration);
        float[] samples = new float[numSamples];

        float C4 = 261.63f, E4 = 329.63f, F4 = 349.23f, G4 = 392.00f, A4 = 440.00f, B4 = 493.88f;
        float C5 = 523.25f, D5 = 587.33f, F5 = 698.46f, G5 = 783.99f;

        // メロディ進行 (明るく可愛らしいシーケンス)
        float[] melodyNotes = new float[] {
            C4, E4, G4, C5,  A4, F4, A4, C5,
            G4, E4, G4, B4,  C5, G4, E4, C4
        };

        // アルペジオ和音 (心地よいハーモニー)
        float[] chordNotes = new float[] {
            C4*2f, E4*2f, G4*2f, C5,  F4*2f, A4*2f, C5, F5,
            G4*2f, B4*2f, D5,   G5,  C5,    G4*2f, C5, C5*1.2f
        };

        for (int i = 0; i < numSamples; i++)
        {
            float t = (float)i / sampleRate;
            int noteIndex = (int)(t / beatDuration) % notesCount;

            // 三角波で柔らかいピコピコ感
            float freqM = melodyNotes[noteIndex];
            float waveM = 0f;
            if (freqM > 0f)
            {
                float phase = (t * freqM) % 1.0f;
                waveM = 4f * Mathf.Abs(phase - 0.5f) - 1f;
                waveM *= Mathf.Exp(-5f * (t % beatDuration));
            }

            // サイン波でサブハーモニー
            float freqC = chordNotes[noteIndex];
            float waveC = Mathf.Sin(2f * Mathf.PI * freqC * t);
            waveC *= Mathf.Exp(-3f * (t % beatDuration)) * 0.3f;

            samples[i] = (waveM * 0.45f + waveC * 0.35f) * 0.45f;
        }

        AudioClip clip = AudioClip.Create("TitleBgm", numSamples, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>
    /// 【ゲームプレイ専用BGM】スピーディでスリリングなアルペジオテーマ
    /// </summary>
    private AudioClip CreateGameBgmClip()
    {
        int sampleRate = 44100;
        float beatDuration = 0.22f; // 速いテンポ
        int notesCount = 16;
        float totalDuration = beatDuration * notesCount;
        int numSamples = (int)(sampleRate * totalDuration);
        float[] samples = new float[numSamples];

        float C4 = 261.63f, D4 = 293.66f, E4 = 329.63f, F4 = 349.23f, G4 = 392.00f, A4 = 440.00f, B4 = 493.88f;
        float C5 = 523.25f, D5 = 587.33f, E5 = 659.25f, F5 = 698.46f, G5 = 783.99f, B5 = 987.77f;

        float[] melodyNotes = new float[] {
            C5, G4, E5, G4,  D5, A4, F5, A4,
            E5, G4, B5, G4,  G5, E5, D5, B4
        };

        float[] bassNotes = new float[] {
            C4/2f, C4/2f, E4/2f, E4/2f,
            D4/2f, D4/2f, F4/2f, F4/2f,
            E4/2f, E4/2f, G4/2f, G4/2f,
            G4/2f, G4/2f, B4/2f, B4/2f
        };

        for (int i = 0; i < numSamples; i++)
        {
            float t = (float)i / sampleRate;
            int noteIndex = (int)(t / beatDuration) % notesCount;

            // メロディ三角波
            float freqMelody = melodyNotes[noteIndex];
            float melodyWave = 0f;
            if (freqMelody > 0f)
            {
                float phase = (t * freqMelody) % 1.0f;
                melodyWave = 4f * Mathf.Abs(phase - 0.5f) - 1f;
                melodyWave *= Mathf.Exp(-7f * (t % beatDuration));
            }

            // ベース矩形波
            float freqBass = bassNotes[noteIndex];
            float bassWave = 0f;
            if (freqBass > 0f)
            {
                bassWave = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * freqBass * t));
                bassWave *= Mathf.Exp(-4f * (t % beatDuration)) * 0.45f;
            }

            // スネアノイズ
            float noiseWave = 0f;
            if (noteIndex % 4 == 2)
            {
                float noteTime = t % beatDuration;
                if (noteTime < 0.08f)
                {
                    noiseWave = Random.Range(-1f, 1f) * Mathf.Exp(-22f * noteTime) * 0.16f;
                }
            }

            samples[i] = (melodyWave * 0.35f + bassWave * 0.32f + noiseWave) * 0.55f;
        }

        AudioClip clip = AudioClip.Create("GameBgm", numSamples, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>
    /// 【リザルト専用BGM】少し哀愁と安らぎのあるゲームオーバーテーマ
    /// </summary>
    private AudioClip CreateResultBgmClip()
    {
        int sampleRate = 44100;
        float beatDuration = 0.38f; // かなりゆっくり
        int notesCount = 8;
        float totalDuration = beatDuration * notesCount;
        int numSamples = (int)(sampleRate * totalDuration);
        float[] samples = new float[numSamples];

        float A3 = 220.00f;
        float C4 = 261.63f, D4 = 293.66f, E4 = 329.63f, F4 = 349.23f, G4 = 392.00f, A4 = 440.00f, B4 = 493.88f;
        // マイナー調の落ち着いたメロディ
        float[] melodyNotes = new float[] {
            A4, E4, C4, E4,  G4, D4, F4, G4
        };

        float[] chordNotes = new float[] {
            A3, C4, E4, A4,  G4/2f, B4/2f, D4, G4
        };

        for (int i = 0; i < numSamples; i++)
        {
            float t = (float)i / sampleRate;
            int noteIndex = (int)(t / beatDuration) % notesCount;

            // メロディサイン波
            float freqM = melodyNotes[noteIndex];
            float waveM = Mathf.Sin(2f * Mathf.PI * freqM * t);
            waveM *= Mathf.Exp(-4f * (t % beatDuration));

            // 三角波で和音
            float freqC = chordNotes[noteIndex];
            float waveC = 0f;
            if (freqC > 0f)
            {
                float phase = (t * freqC) % 1.0f;
                waveC = 4f * Mathf.Abs(phase - 0.5f) - 1f;
                waveC *= Mathf.Exp(-2.5f * (t % beatDuration)) * 0.4f;
            }

            samples[i] = (waveM * 0.5f + waveC * 0.4f) * 0.4f;
        }

        AudioClip clip = AudioClip.Create("ResultBgm", numSamples, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreateSeClip(float frequency, float duration, bool squareWave)
    {
        int sampleRate = 44100;
        int numSamples = (int)(sampleRate * duration);
        float[] samples = new float[numSamples];

        for (int i = 0; i < numSamples; i++)
        {
            float t = (float)i / sampleRate;
            float wave = squareWave ? Mathf.Sign(Mathf.Sin(2f * Mathf.PI * frequency * t)) : Mathf.Sin(2f * Mathf.PI * frequency * t);
            wave *= Mathf.Lerp(1.0f, 0f, t / duration);
            samples[i] = wave * 0.35f;
        }

        AudioClip clip = AudioClip.Create("SeClip", numSamples, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreatePerfectSeClip()
    {
        int sampleRate = 44100;
        float duration = 0.28f;
        int numSamples = (int)(sampleRate * duration);
        float[] samples = new float[numSamples];

        for (int i = 0; i < numSamples; i++)
        {
            float t = (float)i / sampleRate;
            
            float freq = Mathf.Lerp(900f, 2400f, t);
            float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.5f;

            float arpFreq = t < 0.08f ? 1500f : (t < 0.16f ? 2000f : 2500f);
            wave += Mathf.Sin(2f * Mathf.PI * arpFreq * t) * 0.25f;

            wave *= Mathf.Exp(-8f * t);
            samples[i] = wave * 0.4f;
        }

        AudioClip clip = AudioClip.Create("PerfectSe", numSamples, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreateFeverSeClip()
    {
        int sampleRate = 44100;
        float duration = 0.55f;
        int numSamples = (int)(sampleRate * duration);
        float[] samples = new float[numSamples];

        for (int i = 0; i < numSamples; i++)
        {
            float t = (float)i / sampleRate;
            
            float freq = Mathf.Lerp(140f, 950f, t * (2f - t));
            float wave = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * freq * t)) * 0.5f;
            
            float noise = Random.Range(-1f, 1f) * 0.25f;
            wave += noise;

            wave *= Mathf.Exp(-5f * t);
            samples[i] = wave * 0.5f;
        }

        AudioClip clip = AudioClip.Create("FeverSe", numSamples, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
