using UnityEngine;

namespace ReLynestra.Effects
{
    /// <summary>
    /// 金属をリアルに見せるための環境反射（桜井方式の小ネタ応用）。
    /// 暗い部分は暗く、明るい光源が映り込むグラデーションキューブマップを
    /// ランタイム生成してシーン全体の反射に使う。
    /// </summary>
    public static class EnvLighting
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply()
        {
            var cube = new Cubemap(64, TextureFormat.RGBA32, false);
            var faces = new[]
            {
                CubemapFace.PositiveX, CubemapFace.NegativeX,
                CubemapFace.PositiveY, CubemapFace.NegativeY,
                CubemapFace.PositiveZ, CubemapFace.NegativeZ,
            };
            foreach (var face in faces)
            {
                var pixels = new Color[64 * 64];
                for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float v = y / 63f; // 0=下 1=上
                    // 基本は暗い藍〜茶のグラデーション（暗部はしっかり暗く）
                    Color c = Color.Lerp(new Color(0.015f, 0.012f, 0.02f),
                                         new Color(0.10f, 0.08f, 0.06f), v);
                    if (face == CubemapFace.PositiveY)
                        c = new Color(0.05f, 0.045f, 0.06f);
                    // 松明・窓の映り込み（明るい斑点）
                    float d1 = Vector2.Distance(new Vector2(x, y), new Vector2(14, 40));
                    float d2 = Vector2.Distance(new Vector2(x, y), new Vector2(48, 44));
                    float d3 = Vector2.Distance(new Vector2(x, y), new Vector2(32, 20));
                    c += new Color(1.0f, 0.55f, 0.18f) * Mathf.Max(0f, 1f - d1 / 9f) * 2.6f;
                    c += new Color(1.0f, 0.62f, 0.25f) * Mathf.Max(0f, 1f - d2 / 7f) * 2.2f;
                    c += new Color(0.55f, 0.70f, 1.0f) * Mathf.Max(0f, 1f - d3 / 11f) * 1.4f;
                    pixels[y * 64 + x] = c;
                }
                cube.SetPixels(pixels, face);
            }
            cube.Apply();
            RenderSettings.customReflection = cube;
            RenderSettings.reflectionIntensity = 1.0f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.10f, 0.10f, 0.12f);
        }

        /// <summary>鋼材用：傷と曇りのある粗さマップを生成</summary>
        public static Texture2D MakeSteelRoughness()
        {
            int w = 256, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            var rng = new System.Random(1234);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float rough = 0.34f + (float)rng.NextDouble() * 0.10f;
                // 縦方向（刃の長さ方向）の細い傷
                if (rng.NextDouble() < 0.012) rough += 0.28f;
                // 曇りムラ
                rough += Mathf.Sin(x * 0.11f + y * 0.6f) * 0.05f;
                rough = Mathf.Clamp(rough, 0.15f, 0.8f);
                // _MetallicGlossMap: B=金属度、A=滑らかさ(1-粗さ)
                px[y * w + x] = new Color(0f, 0f, 0.95f, 1f - rough);
            }
            tex.SetPixels(px);
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Repeat;
            return tex;
        }
    }
}
