using UnityEngine;

namespace ReLynestra.Enemy
{
    /// <summary>
    /// 敵の見た目：暗色ローブの人型＋名前＋HPバー。被弾フラッシュと死亡で倒れる。
    /// </summary>
    public class EnemyVisual : MonoBehaviour
    {
        private EnemyBase enemy;
        private Transform hpBarFill;
        private Renderer[] bodyRenderers;
        private float flashTimer;
        private float deathTimer = -1f;

        public static GameObject Build(Vector3 position, bool elite)
        {
            var root = new GameObject(elite ? "EliteWretchedRogue" : "WretchedRogue");
            root.transform.position = position;
            float scale = elite ? 1.25f : 1f;
            root.transform.localScale = Vector3.one * scale;

            Material Flat(Color c)
            {
                var m = new Material(Shader.Find("Standard"));
                m.color = c;
                return m;
            }
            var robe = Flat(elite ? new Color(0.30f, 0.10f, 0.14f) : new Color(0.16f, 0.15f, 0.20f));
            var skin = Flat(new Color(0.72f, 0.62f, 0.52f));
            var steel = Flat(new Color(0.65f, 0.68f, 0.72f));

            GameObject Part(string name, PrimitiveType type, Vector3 pos,
                Vector3 scl, Material mat, Vector3 euler = default)
            {
                var go = GameObject.CreatePrimitive(type);
                go.name = name;
                go.transform.SetParent(root.transform);
                go.transform.localPosition = pos;
                go.transform.localScale = scl;
                go.transform.localRotation = Quaternion.Euler(euler);
                go.GetComponent<Renderer>().material = mat;
                Object.DestroyImmediate(go.GetComponent<Collider>());
                return go;
            }

            Part("Robe", PrimitiveType.Cylinder, new Vector3(0, 0.75f, 0),
                new Vector3(0.58f, 0.75f, 0.58f), robe);
            Part("Chest", PrimitiveType.Cube, new Vector3(0, 1.35f, 0),
                new Vector3(0.52f, 0.55f, 0.34f), robe);
            Part("Head", PrimitiveType.Sphere, new Vector3(0, 1.82f, 0),
                new Vector3(0.40f, 0.44f, 0.40f), skin);
            Part("Hood", PrimitiveType.Sphere, new Vector3(0, 1.90f, 0.05f),
                new Vector3(0.48f, 0.50f, 0.48f), robe);
            foreach (int side in new[] { -1, 1 })
            {
                Part("Arm", PrimitiveType.Capsule, new Vector3(side * 0.36f, 1.15f, 0),
                    new Vector3(0.15f, 0.40f, 0.15f), robe, new Vector3(0, 0, side * 14f));
                // 短剣
                Part("Dagger", PrimitiveType.Cube, new Vector3(side * 0.48f, 0.78f, 0.10f),
                    new Vector3(0.02f, 0.30f, 0.05f), steel, new Vector3(35f, 0, 0));
            }

            var rogue = root.AddComponent<WretchedRogue>();
            rogue.Init(elite);
            root.AddComponent<EnemyVisual>();
            return root;
        }

        private void Start()
        {
            enemy = GetComponent<EnemyBase>();
            bodyRenderers = GetComponentsInChildren<Renderer>();
            enemy.OnDamaged += _ => flashTimer = 0.12f;
            enemy.OnDeath += _ => deathTimer = 0f;
            BuildNameAndBar();
        }

        private void BuildNameAndBar()
        {
            var label = new GameObject("NameLabel");
            label.transform.SetParent(transform);
            label.transform.localPosition = new Vector3(0, 2.45f, 0);
            var tm = label.AddComponent<TextMesh>();
            tm.text = enemy.DisplayName;
            tm.fontSize = 64;
            tm.characterSize = 0.055f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = Color.white;
            var font = Resources.Load<Font>("GameFont");
            if (font != null)
            {
                tm.font = font;
                label.GetComponent<Renderer>().material = font.material;
            }

            var barBg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barBg.name = "HpBarBg";
            barBg.transform.SetParent(transform);
            barBg.transform.localPosition = new Vector3(0, 2.22f, 0);
            barBg.transform.localScale = new Vector3(0.9f, 0.09f, 0.02f);
            barBg.GetComponent<Renderer>().material =
                new Material(Shader.Find("Standard")) { color = new Color(0.1f, 0.1f, 0.1f) };
            DestroyImmediate(barBg.GetComponent<Collider>());

            var fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fill.name = "HpBarFill";
            fill.transform.SetParent(transform);
            fill.transform.localPosition = new Vector3(0, 2.22f, -0.015f);
            fill.transform.localScale = new Vector3(0.86f, 0.06f, 0.02f);
            var fillMat = new Material(Shader.Find("Standard")) { color = new Color(0.85f, 0.15f, 0.15f) };
            fillMat.EnableKeyword("_EMISSION");
            fillMat.SetColor("_EmissionColor", new Color(0.6f, 0.05f, 0.05f));
            fill.GetComponent<Renderer>().material = fillMat;
            DestroyImmediate(fill.GetComponent<Collider>());
            hpBarFill = fill.transform;
        }

        private void Update()
        {
            // 名前とHPバーをカメラへ向ける
            var cam = Camera.main;
            if (cam != null)
            {
                foreach (var t in new[] { transform.Find("NameLabel"), transform.Find("HpBarBg"), hpBarFill })
                {
                    if (t == null) continue;
                    t.rotation = Quaternion.LookRotation(t.position - cam.transform.position);
                }
            }

            if (hpBarFill != null && enemy != null)
            {
                float ratio = Mathf.Clamp01(enemy.Hp / enemy.MaxHp);
                var s = hpBarFill.localScale;
                s.x = 0.86f * ratio;
                hpBarFill.localScale = s;
            }

            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                foreach (var r in bodyRenderers)
                    r.material.color = Color.Lerp(r.material.color, Color.white, 0.6f);
            }

            if (deathTimer >= 0f)
            {
                deathTimer += Time.deltaTime;
                transform.rotation = Quaternion.Euler(
                    Mathf.Min(deathTimer * 160f, 88f), transform.eulerAngles.y, 0);
                if (deathTimer > 2.5f) Destroy(gameObject);
            }
        }
    }
}
