using UnityEngine;

namespace ReLynestra.Effects
{
    /// <summary>炎のゆらぎ：光の強さと炎の形をノイズで揺らす</summary>
    public class FlameFlicker : MonoBehaviour
    {
        private Light flameLight;
        private Vector3 baseScale;
        private float seed;

        private void Start()
        {
            flameLight = GetComponentInChildren<Light>();
            baseScale = transform.localScale;
            seed = Random.value * 100f;
        }

        private void Update()
        {
            float n = Mathf.PerlinNoise(Time.time * 3.2f, seed);
            if (flameLight != null) flameLight.intensity = 0.85f + n * 0.55f;
            float s = 0.92f + n * 0.16f;
            transform.localScale = new Vector3(
                baseScale.x * s, baseScale.y * (0.9f + n * 0.28f), baseScale.z * s);
        }
    }
}
