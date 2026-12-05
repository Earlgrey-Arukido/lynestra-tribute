using UnityEngine;

/// <summary>
/// BGM と効果音。音声ファイルを使わず、波形をその場で合成して鳴らす。
/// BGM：暗いドローン＋まばらな鐘（32秒ループ）
/// 効果音：振り（風切り）／命中（鈍い音）／掴む（小さなクリック）
/// </summary>
public class AudioManager : MonoBehaviour
{
    private static AudioManager instance;
    private AudioSource bgmSource;
    private AudioSource sfxSource;
    private AudioClip swingClip;
    private AudioClip hitClip;
    private AudioClip grabClip;
    private AudioClip chargeClip;
    private AudioClip iaidoClip;
    private AudioClip hallBgm;
    private AudioClip lobbyBgm;

    private const int SampleRate = 22050;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("AudioManager");
        instance = go.AddComponent<AudioManager>();
    }

    private void Awake()
    {
        instance = this;
        bgmSource = gameObject.AddComponent<AudioSource>();
        sfxSource = gameObject.AddComponent<AudioSource>();

        hallBgm = MakeBgm();
        lobbyBgm = MakeLobbyBgm();
        bgmSource.clip = hallBgm;
        bgmSource.loop = true;
        bgmSource.volume = 0.5f;
        bgmSource.Play();

        swingClip = MakeSwing();
        hitClip = MakeHit();
        grabClip = MakeGrab();
        chargeClip = MakeCharge();
        iaidoClip = MakeIaido();
    }

    /// <summary>ロビー用BGM（明るめ）に切り替える</summary>
    public static void SetLobbyBgm(bool lobby)
    {
        if (instance == null) return;
        var clip = lobby ? instance.lobbyBgm : instance.hallBgm;
        if (instance.bgmSource.clip == clip) return;
        instance.bgmSource.clip = clip;
        instance.bgmSource.Play();
    }

    public static void PlaySwing()
    {
        if (instance != null && instance.swingClip != null)
            instance.sfxSource.PlayOneShot(instance.swingClip, 0.7f);
    }

    public static void PlayHit()
    {
        if (instance != null && instance.hitClip != null)
            instance.sfxSource.PlayOneShot(instance.hitClip, 0.9f);
    }

    public static void PlayGrab()
    {
        if (instance != null && instance.grabClip != null)
            instance.sfxSource.PlayOneShot(instance.grabClip, 0.6f);
    }

    public static void PlayCharge()
    {
        if (instance != null && instance.chargeClip != null)
            instance.sfxSource.PlayOneShot(instance.chargeClip, 0.55f);
    }

    public static void PlayIaido()
    {
        if (instance != null && instance.iaidoClip != null)
            instance.sfxSource.PlayOneShot(instance.iaidoClip, 0.95f);
    }

    private static AudioClip MakeClip(string name, float[] samples)
    {
        var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip MakeBgm()
    {
        const float duration = 32f;
        int n = (int)(SampleRate * duration);
        var samples = new float[n];
        var rng = new System.Random(7);

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float lfo = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * t / 16f);
            float v = 0.20f * Mathf.Sin(2f * Mathf.PI * 73.42f * t)
                    + 0.12f * Mathf.Sin(2f * Mathf.PI * 110f * t)
                    + 0.06f * Mathf.Sin(2f * Mathf.PI * 146.83f * t
                        + 0.5f * Mathf.Sin(2f * Mathf.PI * t / 8f));
            samples[i] += v * lfo;
        }

        // 風の音（ローパスしたノイズ）
        float noise = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            noise += 0.02f * ((float)(rng.NextDouble() * 2.0 - 1.0) - noise);
            samples[i] += noise * 0.25f * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * t / 11f + 1f));
        }

        // 鐘（Dマイナーの音をまばらに）
        float[,] notes = { { 2f, 587.33f }, { 6f, 440f }, { 10f, 349.23f }, { 14f, 440f },
                           { 18f, 523.25f }, { 22f, 440f }, { 26f, 587.33f }, { 29.5f, 349.23f } };
        for (int k = 0; k < notes.GetLength(0); k++)
        {
            int start = (int)(notes[k, 0] * SampleRate);
            float freq = notes[k, 1];
            int length = (int)(3.5f * SampleRate);
            for (int j = 0; j < length && start + j < n; j++)
            {
                float t = j / (float)SampleRate;
                float env = Mathf.Exp(-t * 1.4f);
                samples[start + j] += 0.10f * env * (
                    Mathf.Sin(2f * Mathf.PI * freq * t)
                    + 0.4f * Mathf.Sin(2f * Mathf.PI * freq * 2.76f * t)
                    + 0.15f * Mathf.Sin(2f * Mathf.PI * freq * 5.4f * t));
            }
        }

        // ループの継ぎ目をなめらかに
        int fade = (int)(1.5f * SampleRate);
        for (int i = 0; i < fade; i++)
        {
            float a = i / (float)fade;
            samples[i] *= a;
            samples[n - 1 - i] *= a;
        }

        return MakeClip("bgm", samples);
    }

    /// <summary>ロビーBGM：暖かいパッド＋Dメジャーのアルペジオ（24秒ループ）</summary>
    private static AudioClip MakeLobbyBgm()
    {
        const float duration = 24f;
        int n = (int)(SampleRate * duration);
        var samples = new float[n];

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float lfo = 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * t / 12f);
            float v = 0.14f * Mathf.Sin(2f * Mathf.PI * 146.83f * t)
                    + 0.09f * Mathf.Sin(2f * Mathf.PI * 220f * t)
                    + 0.07f * Mathf.Sin(2f * Mathf.PI * 293.66f * t)
                    + 0.05f * Mathf.Sin(2f * Mathf.PI * 369.99f * t);
            samples[i] += v * lfo;
        }

        // アルペジオ（D F# A D ...）
        float[] scale = { 587.33f, 739.99f, 880f, 1174.66f, 880f, 739.99f };
        for (int step = 0; step < 32; step++)
        {
            int start = (int)(step * 0.75f * SampleRate);
            float freq = scale[step % scale.Length];
            int length = (int)(1.6f * SampleRate);
            for (int j = 0; j < length && start + j < n; j++)
            {
                float t = j / (float)SampleRate;
                float env = Mathf.Exp(-t * 2.2f);
                samples[start + j] += 0.07f * env * (
                    Mathf.Sin(2f * Mathf.PI * freq * t)
                    + 0.3f * Mathf.Sin(2f * Mathf.PI * freq * 2f * t));
            }
        }

        int fade = (int)(1.5f * SampleRate);
        for (int i = 0; i < fade; i++)
        {
            float a = i / (float)fade;
            samples[i] *= a;
            samples[n - 1 - i] *= a;
        }
        return MakeClip("lobbyBgm", samples);
    }

    private static AudioClip MakeSwing()
    {
        int n = (int)(SampleRate * 0.28f);
        var samples = new float[n];
        var rng = new System.Random(11);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float env = Mathf.Pow(Mathf.Sin(Mathf.PI * t), 1.5f);
            lp += (0.05f + 0.5f * t) * ((float)(rng.NextDouble() * 2.0 - 1.0) - lp);
            samples[i] = lp * env * 0.9f;
        }
        return MakeClip("swing", samples);
    }

    private static AudioClip MakeHit()
    {
        int n = (int)(SampleRate * 0.22f);
        var samples = new float[n];
        var rng = new System.Random(13);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float freq = 160f * Mathf.Exp(-t * 18f) + 55f;
            float env = Mathf.Exp(-t * 16f);
            samples[i] = (0.8f * Mathf.Sin(2f * Mathf.PI * freq * t)
                + 0.3f * (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 60f)) * env;
        }
        return MakeClip("hit", samples);
    }

    private static AudioClip MakeCharge()
    {
        // チャージ完了の小さな鐘
        int n = (int)(SampleRate * 0.7f);
        var samples = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float env = Mathf.Exp(-t * 5f);
            samples[i] = 0.35f * env * (Mathf.Sin(2f * Mathf.PI * 1174.66f * t)
                + 0.4f * Mathf.Sin(2f * Mathf.PI * 1174.66f * 2.76f * t));
        }
        return MakeClip("charge", samples);
    }

    private static AudioClip MakeIaido()
    {
        // 抜刀斬り：鋭い金属音＋風切り
        int n = (int)(SampleRate * 0.35f);
        var samples = new float[n];
        var rng = new System.Random(17);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float tn = i / (float)n;
            float freq = 3200f * Mathf.Exp(-t * 6f) + 1400f;
            float metal = 0.30f * Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * 9f);
            float env = Mathf.Pow(Mathf.Sin(Mathf.PI * tn), 1.2f);
            lp += (0.1f + 0.6f * tn) * ((float)(rng.NextDouble() * 2.0 - 1.0) - lp);
            samples[i] = metal + lp * env * 0.8f;
        }
        return MakeClip("iaido", samples);
    }

    private static AudioClip MakeGrab()
    {
        int n = (int)(SampleRate * 0.08f);
        var samples = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            samples[i] = 0.4f * Mathf.Sin(2f * Mathf.PI * 900f * t) * Mathf.Exp(-t * 90f);
        }
        return MakeClip("grab", samples);
    }
}
