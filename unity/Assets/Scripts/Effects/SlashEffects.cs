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

            var mesh = new Mesh();
            const int segments = 24;
            var vertices = new Vector3[segments + 2];
            var triangles = new int[segments * 3];
            vertices[0] = Vector3.zero;
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.PI * i / segments;
                vertices[i + 1] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            }
            for (int i = 0; i < segments; i++)
            {
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = i + 2;
            }
            mesh.vertices = vertices;
            mesh.triangles = triangles;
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
                DestroyImmediate(go.GetComponent<Collider>());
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

        public static void SpawnPillar(Vector3 position, Color color, float radius, float height)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "SkillPillar";
            DestroyImmediate(go.GetComponent<Collider>());
            go.transform.position = position + Vector3.up * height * 0.5f;
            go.transform.localScale = new Vector3(radius * 2f, height, radius * 2f);
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = new Color(color.r, color.g, color.b, 0.4f);
            go.GetComponent<Renderer>().material = mat;
            go.AddComponent<SlashFade>().Init(1f, 0.6f);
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
