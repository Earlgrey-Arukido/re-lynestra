using UnityEngine;
using ReLynestra.Effects;

namespace ReLynestra.World
{
    /// <summary>
    /// 配下のメッシュのマテリアルを色で分類して、手続きディテールを一括適用する。
    /// 既にテクスチャがあるものと、強く光るもの（炎など）は触らない。
    /// </summary>
    public class HallTexturePass : MonoBehaviour
    {
        private void Start()
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                var m = r.material;
                if (m == null || m.mainTexture != null) continue;
                if (m.IsKeywordEnabled("_EMISSION"))
                {
                    var e = m.GetColor("_EmissionColor");
                    if (e.r + e.g + e.b > 1.2f) continue; // 炎・発光体は除外
                }
                Color c = m.color;
                Color.RGBToHSV(c, out float h, out float s, out float v);
                ProcTextures.TexSet set;
                float scale = 2.5f;
                if (s < 0.16f)
                    set = ProcTextures.Stone();
                else if (h > 0.015f && h < 0.13f && s >= 0.16f)
                    set = ProcTextures.Wood();
                else if ((h < 0.03f || h > 0.96f) && s > 0.30f)
                    set = ProcTextures.Cloth();
                else
                {
                    set = ProcTextures.Generic();
                    scale = 2f;
                }
                ProcTextures.ApplyDetail(m, set, scale);
            }
        }
    }
}
