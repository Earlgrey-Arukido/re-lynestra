using UnityEngine;

namespace ReLynestra.Audio
{
    /// <summary>
    /// 音は全て実行時合成（音源ファイルなし）。本家の空気感に寄せる：
    /// ロビーBGMは温かいパッド＋柔らかい旋律のループ、
    /// 効果音は振り（風切り）・命中（金属）・掴み・チャージ・居合（鈴）など。
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private AudioSource bgmSource;
        private AudioSource sfxSource;
        private AudioClip swingClip, hitClip, grabClip, chargeClip, iaidoClip,
            deathClip, skillClip, ultClip, guardClip, parryClip;

        private void Awake()
        {
            Instance = this;
            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.loop = true;
            bgmSource.volume = 0.35f;
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.volume = 0.8f;

            swingClip = MakeSwing();
            hitClip = MakeHit();
            grabClip = MakeClick(1200f, 0.06f);
            chargeClip = MakeCharge();
            iaidoClip = MakeIaido();
            deathClip = MakeDeath();
            skillClip = MakeClick(700f, 0.18f);
            ultClip = MakeUlt();
            guardClip = MakeClang(1900f, 0.18f, false);
            parryClip = MakeClang(2600f, 0.32f, true);
            bgmSource.clip = MakeLobbyBgm();
            bgmSource.Play();
        }

        private void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null) return;
            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(clip, volume);
        }

        public static void PlaySwing() => Instance?.Play(Instance.swingClip, 0.7f,
            Random.Range(0.92f, 1.08f));
        public static void PlayHit(bool heavy) => Instance?.Play(Instance.hitClip,
            heavy ? 1f : 0.8f, heavy ? 0.9f : 1.05f);
        public static void PlayGrab() => Instance?.Play(Instance.grabClip, 0.6f);
        public static void PlayCharge() => Instance?.Play(Instance.chargeClip, 0.8f);
        public static void PlayIaido() => Instance?.Play(Instance.iaidoClip, 1f);
        public static void PlayDeath() => Instance?.Play(Instance.deathClip, 0.7f);
        public static void PlaySkill() => Instance?.Play(Instance.skillClip, 0.8f);
        public static void SetLobbyBgm(bool on)
        {
            if (Instance == null) return;
            if (on && Instance.bgmSource != null && !Instance.bgmSource.isPlaying)
                Instance.bgmSource.Play();
        }

        public static void PlayGuard() => Instance?.Play(Instance.guardClip, 0.9f);
        public static void PlayParry() => Instance?.Play(Instance.parryClip, 1f);
        public static void PlayUlt() => Instance?.Play(Instance.ultClip, 1f);

        private AudioClip ultChargeClip;
        public static void PlayUltCharge()
        {
            if (Instance == null) return;
            if (Instance.ultChargeClip == null)
                Instance.ultChargeClip = MakeUltCharge();
            Instance.Play(Instance.ultChargeClip, 0.9f);
        }

        // 金属の「カンッ」というガード音。パリィはキラキラ付き
        private static AudioClip MakeClang(float baseFreq, float len, bool sparkle)
        {
            return MakeClip(len, t =>
            {
                float env = Mathf.Exp(-t * (sparkle ? 14f : 22f));
                float v = Mathf.Sin(2 * Mathf.PI * baseFreq * t) * 0.45f
                        + Mathf.Sin(2 * Mathf.PI * baseFreq * 1.51f * t) * 0.28f
                        + Mathf.Sin(2 * Mathf.PI * baseFreq * 2.28f * t) * 0.18f;
                if (sparkle)
                    v += Mathf.Sin(2 * Mathf.PI * baseFreq * 3.9f * t)
                        * 0.16f * Mathf.Exp(-t * 8f);
                return v * env;
            });
        }

        // 0.8秒かけて「ウィーン」と上がるチャージ音
        private static AudioClip MakeUltCharge()
        {
            return MakeClip(0.8f, t =>
            {
                float f = Mathf.Lerp(220f, 1760f, t / 0.8f);
                float env = Mathf.Clamp01(t / 0.8f * 1.5f);
                return (Mathf.Sin(2 * Mathf.PI * f * t) * 0.5f
                      + Mathf.Sin(2 * Mathf.PI * f * 2f * t) * 0.2f) * env;
            });
        }

        // ---- 合成 ----
        private const int Rate = 44100;

        private static AudioClip MakeClip(float seconds, System.Func<float, float> fn)
        {
            int n = Mathf.CeilToInt(Rate * seconds);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(fn(i / (float)Rate), -1f, 1f);
            var clip = AudioClip.Create("synth", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // 風切り：ノイズをバンドパス的に整形＋減衰
        private static AudioClip MakeSwing()
        {
            float prev = 0f;
            return MakeClip(0.22f, t =>
            {
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.22f));
                float noise = Random.Range(-1f, 1f);
                prev = Mathf.Lerp(prev, noise, 0.35f);
                return (noise - prev) * env * 0.8f;
            });
        }

        // 金属の命中音：倍音＋短い減衰
        private static AudioClip MakeHit()
        {
            return MakeClip(0.18f, t =>
            {
                float env = Mathf.Exp(-t * 30f);
                float v = Mathf.Sin(2 * Mathf.PI * 2400f * t) * 0.5f
                        + Mathf.Sin(2 * Mathf.PI * 3400f * t) * 0.3f
                        + Mathf.Sin(2 * Mathf.PI * 900f * t) * 0.4f;
                return v * env;
            });
        }

        private static AudioClip MakeClick(float freq, float seconds)
        {
            return MakeClip(seconds, t =>
                Mathf.Sin(2 * Mathf.PI * freq * t) * Mathf.Exp(-t * 25f) * 0.7f);
        }

        // チャージ完了：上昇する2音
        private static AudioClip MakeCharge()
        {
            return MakeClip(0.35f, t =>
            {
                float f = t < 0.15f ? 880f : 1318f;
                return Mathf.Sin(2 * Mathf.PI * f * t) * 0.4f
                     * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.35f));
            });
        }

        // 居合：鈴のような高音＋一閃の風切り
        private static AudioClip MakeIaido()
        {
            float prev = 0f;
            return MakeClip(0.5f, t =>
            {
                float bell = Mathf.Sin(2 * Mathf.PI * 4200f * t) * Mathf.Exp(-t * 8f) * 0.5f
                           + Mathf.Sin(2 * Mathf.PI * 5600f * t) * Mathf.Exp(-t * 10f) * 0.3f;
                float noise = Random.Range(-1f, 1f);
                prev = Mathf.Lerp(prev, noise, 0.3f);
                float whoosh = (noise - prev) * Mathf.Exp(-t * 6f) * 0.6f;
                return bell + whoosh;
            });
        }

        private static AudioClip MakeDeath()
        {
            return MakeClip(0.4f, t =>
            {
                float f = Mathf.Lerp(300f, 60f, t / 0.4f);
                return Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-t * 6f) * 0.7f;
            });
        }

        private static AudioClip MakeUlt()
        {
            return MakeClip(0.8f, t =>
            {
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.8f));
                float v = Mathf.Sin(2 * Mathf.PI * 196f * t) * 0.6f
                        + Mathf.Sin(2 * Mathf.PI * 294f * t) * 0.4f
                        + Mathf.Sin(2 * Mathf.PI * 3920f * t) * Mathf.Exp(-t * 4f) * 0.3f;
                return v * env;
            });
        }

        // ロビーBGM：24秒ループ。Dマイナー系の温かいパッド＋時々柔らかい単音
        private static AudioClip MakeLobbyBgm()
        {
            const float len = 24f;
            // Dm - Bb - F - C を6秒ずつ
            float[][] chords =
            {
                new[] { 146.83f, 220.00f, 293.66f },  // D A D
                new[] { 116.54f, 174.61f, 233.08f },  // Bb F Bb
                new[] { 174.61f, 220.00f, 349.23f },  // F A F
                new[] { 130.81f, 196.00f, 261.63f },  // C G C
            };
            float[] melody = { 587.33f, 0, 698.46f, 0, 880.00f, 0, 698.46f, 587.33f,
                               0, 523.25f, 0, 587.33f, 0, 0, 440.00f, 0 };
            return MakeClip(len, t =>
            {
                int ci = Mathf.Min(3, (int)(t / 6f));
                float local = t - ci * 6f;
                float padEnv = Mathf.Sin(Mathf.PI * Mathf.Clamp01(local / 6f)) * 0.5f + 0.5f;
                float v = 0f;
                foreach (var f in chords[ci])
                    v += Mathf.Sin(2 * Mathf.PI * f * t) * 0.10f
                       + Mathf.Sin(2 * Mathf.PI * f * 2f * t) * 0.03f;
                v *= padEnv;
                int mi = (int)(t / 1.5f) % melody.Length;
                float mt = t - Mathf.Floor(t / 1.5f) * 1.5f;
                if (melody[mi] > 0)
                    v += Mathf.Sin(2 * Mathf.PI * melody[mi] * t)
                         * Mathf.Exp(-mt * 3f) * 0.08f;
                return v;
            });
        }
    }
}
