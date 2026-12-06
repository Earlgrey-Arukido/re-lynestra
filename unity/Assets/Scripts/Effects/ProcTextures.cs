using System.Collections.Generic;
using UnityEngine;

namespace ReLynestra.Effects
{
    /// <summary>
    /// 手続きテクスチャ：白に近い「ディテールマップ」（元の色に乗算される）と
    /// 高さから作る法線マップのセットを生成する。外部アセット無しで質感を足す。
    /// </summary>
    public static class ProcTextures
    {
        public struct TexSet
        {
            public Texture2D albedo;
            public Texture2D bump;
        }

        private static readonly Dictionary<string, TexSet> cache = new Dictionary<string, TexSet>();
        private const int Size = 256;

        private static int Mod(int a, int n) => ((a % n) + n) % n;

        private static float Hash(int x, int y, int seed)
        {
            int h = x * 374761393 + y * 668265263 + seed * 974634211;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }

        private static float ValueNoise(float u, float v, float freq, int seed)
        {
            float x = u * freq, y = v * freq;
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float xf = x - xi, yf = y - yi;
            float sx = xf * xf * (3f - 2f * xf), sy = yf * yf * (3f - 2f * yf);
            int p = Mathf.Max(1, Mathf.RoundToInt(freq));
            float a = Hash(Mod(xi, p), Mod(yi, p), seed);
            float b = Hash(Mod(xi + 1, p), Mod(yi, p), seed);
            float c = Hash(Mod(xi, p), Mod(yi + 1, p), seed);
            float d = Hash(Mod(xi + 1, p), Mod(yi + 1, p), seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
        }

        private static float Fbm(float u, float v, int seed)
        {
            float sum = 0f, amp = 0.5f, freq = 4f;
            for (int i = 0; i < 4; i++)
            {
                sum += amp * ValueNoise(u, v, freq, seed + i * 7);
                freq *= 2f;
                amp *= 0.5f;
            }
            return sum / 0.9375f;
        }

        private static TexSet Make(string key, System.Func<float, float, float> heightFn,
            float albedoMin, float albedoSpan, float bumpStrength)
        {
            if (cache.TryGetValue(key, out var set)) return set;
            var height = new float[Size, Size];
            var albedo = new Texture2D(Size, Size, TextureFormat.RGB24, true);
            var px = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float h = heightFn(x / (float)Size, y / (float)Size);
                height[x, y] = h;
                float a = albedoMin + albedoSpan * h;
                px[y * Size + x] = new Color(a, a, a);
            }
            albedo.SetPixels(px);
            albedo.wrapMode = TextureWrapMode.Repeat;
            albedo.Apply();

            Texture2D bump = null;
            if (bumpStrength > 0f)
            {
                bump = new Texture2D(Size, Size, TextureFormat.RGB24, false);
                var bp = new Color[Size * Size];
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float dx = (height[Mod(x + 1, Size), y] - height[Mod(x - 1, Size), y]) * bumpStrength;
                    float dy = (height[x, Mod(y + 1, Size)] - height[x, Mod(y - 1, Size)]) * bumpStrength;
                    var n = new Vector3(-dx, -dy, 1f).normalized;
                    bp[y * Size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f);
                }
                bump.SetPixels(bp);
                bump.wrapMode = TextureWrapMode.Repeat;
                bump.Apply();
            }
            set = new TexSet { albedo = albedo, bump = bump };
            cache[key] = set;
            return set;
        }

        /// <summary>石：まだらな凹凸＋細かい斑点</summary>
        public static TexSet Stone() => Make("stone", (u, v) =>
        {
            float h = Fbm(u, v, 11) * 0.75f + Fbm(u * 3f, v * 3f, 23) * 0.25f;
            if (Hash((int)(u * Size), (int)(v * Size), 5) > 0.996f) h *= 0.45f; // 斑点
            return h;
        }, 0.78f, 0.24f, 2.2f);

        /// <summary>木目：縦方向の流れ＋年輪っぽい波</summary>
        public static TexSet Wood() => Make("wood", (u, v) =>
        {
            float warp = Fbm(u, v, 31) * 1.6f;
            float rings = 0.5f + 0.5f * Mathf.Sin((u * 9f + warp) * Mathf.PI * 2f);
            float streaks = Fbm(u * 6f, v * 0.7f, 41);
            return rings * 0.45f + streaks * 0.55f;
        }, 0.76f, 0.26f, 1.4f);

        /// <summary>布：織り目の格子</summary>
        public static TexSet Cloth() => Make("cloth", (u, v) =>
        {
            int xi = (int)(u * Size), yi = (int)(v * Size);
            float weave = ((xi % 4 < 2) ^ (yi % 4 < 2)) ? 0.35f : 0.65f;
            return weave * 0.6f + Fbm(u, v, 53) * 0.4f;
        }, 0.86f, 0.15f, 1.1f);

        /// <summary>藁：縦の繊維の筋</summary>
        public static TexSet Straw() => Make("straw", (u, v) =>
        {
            float fiber = Hash((int)(u * Size), 0, 67);
            float flow = Fbm(u * 14f, v * 1.5f, 71);
            return fiber * 0.35f + flow * 0.65f;
        }, 0.78f, 0.24f, 1.2f);

        /// <summary>金属の研磨目：横方向の細かい筋（ほぼ白）</summary>
        public static TexSet Brushed() => Make("brushed", (u, v) =>
        {
            float line = Hash(0, (int)(v * Size), 83);
            return 0.75f + line * 0.25f;
        }, 0.93f, 0.07f, 0f);

        /// <summary>汎用の細かい粒子</summary>
        public static TexSet Generic() => Make("generic", (u, v) => Fbm(u, v, 97),
            0.88f, 0.13f, 0.8f);

        /// <summary>マテリアルにディテール（色＋法線）を適用する</summary>
        public static void ApplyDetail(Material m, TexSet set, float scale = 2.5f, float bumpScale = 0.5f)
        {
            if (m == null || set.albedo == null) return;
            m.mainTexture = set.albedo;
            m.mainTextureScale = new Vector2(scale, scale);
            if (set.bump != null)
            {
                m.SetTexture("_BumpMap", set.bump);
                m.SetTextureScale("_BumpMap", new Vector2(scale, scale));
                m.SetFloat("_BumpScale", bumpScale);
                m.EnableKeyword("_NORMALMAP");
            }
        }
    }
}
