using UnityEngine;

namespace ReLynestra.Effects
{
    /// <summary>
    /// 斬撃エフェクト（本家風）：白い三日月の弧、居合は大きめ、
    /// 命中時は火花、スキルは水色の弧や光の柱。
    /// </summary>
    public static class SlashEffects
    {
        public static void SpawnSlash(Vector3 position, Vector3 direction, Color color, float scale = 1f)
        {
            var go = new GameObject("SlashEffect");
            go.transform.position = position;
            Vector3 look = direction.sqrMagnitude > 0.001f ? direction : Vector3.forward;
            go.transform.rotation = Quaternion.LookRotation(look, Vector3.up)
                * Quaternion.Euler(0f, 0f, Random.Range(-40f, 40f));

            // 薄い三日月（内径ありの円弧帯）。半円の板にしない
            var mesh = new Mesh();
            const int segments = 24;
            const float inner = 0.70f;
            var vertices = new Vector3[(segments + 1) * 2];
            var triangles = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.PI * (i / (float)segments - 0.5f) * 1.1f;
                var dir = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f);
                vertices[i * 2] = dir * inner;
                vertices[i * 2 + 1] = dir;
            }
            for (int i = 0; i < segments; i++)
            {
                int b = i * 2;
                int t = i * 6;
                triangles[t] = b; triangles[t + 1] = b + 1; triangles[t + 2] = b + 2;
                triangles[t + 3] = b + 1; triangles[t + 4] = b + 3; triangles[t + 5] = b + 2;
                // 裏面（両面表示）
                triangles[t] = b; // placeholder replaced below
            }
            // 両面化：裏向き三角形を追加するため配列を作り直す
            var tris2 = new int[segments * 12];
            for (int i = 0; i < segments; i++)
            {
                int b = i * 2;
                int t = i * 12;
                tris2[t] = b; tris2[t + 1] = b + 1; tris2[t + 2] = b + 2;
                tris2[t + 3] = b + 1; tris2[t + 4] = b + 3; tris2[t + 5] = b + 2;
                tris2[t + 6] = b; tris2[t + 7] = b + 2; tris2[t + 8] = b + 1;
                tris2[t + 9] = b + 1; tris2[t + 10] = b + 2; tris2[t + 11] = b + 3;
            }
            mesh.vertices = vertices;
            mesh.triangles = tris2;
            mesh.RecalculateNormals();

            go.AddComponent<MeshFilter>().mesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = color;
            renderer.material = mat;
            go.AddComponent<SlashFade>().Init(scale);
        }

        public static void SpawnSparks(Vector3 position, Color color, int count = 10)
        {
            for (int i = 0; i < count; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Spark";
                Object.Destroy(go.GetComponent<Collider>());
                go.transform.position = position;
                go.transform.localScale = Vector3.one * 0.03f;
                var mat = new Material(Shader.Find("Standard"));
                mat.color = color;
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 2f);
                go.GetComponent<Renderer>().material = mat;
                var rb = go.AddComponent<Rigidbody>();
                rb.useGravity = true;
                rb.velocity = Random.insideUnitSphere * 2.5f + Vector3.up * 1.5f;
                go.AddComponent<SparkFade>();
            }
        }

        // 紫の大爆発：火花＋閃光＋数秒残る残滓
        public static void SpawnExplosion(Vector3 position, Color color)
        {
            SpawnSparks(position + Vector3.up * 0.5f, color, 22);
            SpawnSparks(position + Vector3.up * 0.5f,
                new Color(1f, 0.35f, 0.3f), 8);
            var flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flash.name = "ExplosionFlash";
            Object.Destroy(flash.GetComponent<Collider>());
            flash.transform.position = position + Vector3.up * 0.6f;
            flash.transform.localScale = Vector3.one * 2.6f;
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = new Color(color.r, color.g, color.b, 0.55f);
            flash.GetComponent<Renderer>().material = mat;
            flash.AddComponent<SlashFade>().Init(1.6f, 0.4f);
            for (int i = 0; i < 5; i++)
            {
                var blob = GameObject.CreatePrimitive(PrimitiveType.Cube);
                blob.name = "ExplosionResidue";
                Object.Destroy(blob.GetComponent<Collider>());
                blob.transform.position = position
                    + Random.insideUnitSphere * 1.2f + Vector3.up * 0.4f;
                blob.transform.localScale = Vector3.one * Random.Range(0.25f, 0.5f);
                var bm = new Material(Shader.Find("Standard"));
                bm.color = color;
                bm.EnableKeyword("_EMISSION");
                bm.SetColor("_EmissionColor", color * 1.6f);
                blob.GetComponent<Renderer>().material = bm;
                Object.Destroy(blob, Random.Range(2f, 3.5f));
            }
        }

        public static void SpawnPillar(Vector3 position, Color color, float radius, float height)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "SkillPillar";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.position = position + Vector3.up * height * 0.5f;
            go.transform.localScale = new Vector3(radius * 2f, height, radius * 2f);
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = new Color(color.r, color.g, color.b, 0.4f);
            go.GetComponent<Renderer>().material = mat;
            go.AddComponent<SlashFade>().Init(1f, 0.6f);
        }

    // 広がる円形の枠（ウルトのチャージ演出）
    public static void SpawnExpandingRing(Vector3 position, Color color,
        float radius, float duration)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "UltRing";
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.position = position + Vector3.up * 0.15f;
        go.transform.localScale = new Vector3(0.2f, 0.05f, 0.2f);
        var mat = new Material(Shader.Find("Sprites/Default"));
        mat.color = new Color(color.r, color.g, color.b, 0.8f);
        go.GetComponent<Renderer>().material = mat;
        go.AddComponent<RingExpand>().Init(radius, duration);
    }

    // ドーム状の範囲表示
    public static void SpawnDome(Vector3 position, Color color,
        float radius, float life)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "UltDome";
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.position = position;
        go.transform.localScale = new Vector3(radius * 2f, radius * 1.1f, radius * 2f);
        var mat = new Material(Shader.Find("Sprites/Default"));
        mat.color = new Color(color.r, color.g, color.b, 0.30f);
        go.GetComponent<Renderer>().material = mat;
        go.AddComponent<DomeFade>().Init(life);
    }
    }

    public class SlashFade : MonoBehaviour
    {
        private float age;
        private float life = 0.28f;
        private float scale = 1f;
        private Renderer rend;

        public void Init(float s, float lifeSeconds = 0.28f)
        {
            scale = s;
            life = lifeSeconds;
            transform.localScale = Vector3.one * 0.5f * scale;
        }

        private void Awake() => rend = GetComponent<Renderer>();

        private void Update()
        {
            if (rend == null) rend = GetComponent<Renderer>();
            age += Time.deltaTime;
            float t = age / life;
            if (t >= 1f) { Destroy(gameObject); return; }
            transform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.7f, t) * scale;
            if (rend != null)
            {
                Color c = rend.material.color;
                c.a = 0.85f * (1f - t);
                rend.material.color = c;
            }
        }
    }

    public class SparkFade : MonoBehaviour
    {
        private float age;
        private void Update()
        {
            age += Time.deltaTime;
            if (age > 0.5f) Destroy(gameObject);
        }
    }
}

    public class RingExpand : MonoBehaviour
    {
        private float age;
        private float radius;
        private float duration;
        private Renderer rend;

        public void Init(float r, float d)
        {
            radius = r;
            duration = d;
            rend = GetComponent<Renderer>();
        }

        private void Update()
        {
            age += Time.deltaTime;
            float t = age / duration;
            if (t >= 1f) { Destroy(gameObject); return; }
            float cur = Mathf.Lerp(0.2f, radius * 2f, t);
            transform.localScale = new Vector3(cur, 0.05f, cur);
            if (rend != null)
            {
                Color c = rend.material.color;
                c.a = 0.8f * (1f - t * 0.5f);
                rend.material.color = c;
            }
        }
    }

    public class DomeFade : MonoBehaviour
    {
        private float age;
        private float life = 0.7f;
        private Renderer rend;

        public void Init(float l)
        {
            life = l;
            rend = GetComponent<Renderer>();
        }

        private void Update()
        {
            if (rend == null) rend = GetComponent<Renderer>();
            age += Time.deltaTime;
            float t = age / life;
            if (t >= 1f) { Destroy(gameObject); return; }
            if (rend != null)
            {
                Color c = rend.material.color;
                c.a = 0.30f * (1f - t);
                rend.material.color = c;
            }
        }
    }
