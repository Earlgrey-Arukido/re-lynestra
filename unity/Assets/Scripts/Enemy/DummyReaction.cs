using UnityEngine;
using ReLynestra.Combat;
using ReLynestra.Effects;

namespace ReLynestra.Enemy
{
    /// <summary>
    /// 訓練ダミー（練習場用・レベル制）：
    ///   Lv1 手前 HP200 素の藁ダミー / Lv2 HP1000 鉄鎧一式 / Lv3 HP10000 黒鋼＋金の強そうな鎧。
    /// 倒すとレベルに応じたGOLD（30/100/500）。XPは入らない。
    /// 斬られたら大きく揺れて一瞬光り、藁しぶき。頭上にLv表示＋HPバー。
    /// 倒したら倒れて4秒で復活する。
    /// </summary>
    public class DummyReaction : MonoBehaviour
    {
        public Transform visual;
        public int Level = 1;

        private EnemyBase self;
        private Quaternion baseRot;
        private Vector3 basePos;
        private Renderer[] renderers;
        private float flash;
        private Vector3 tiltAxis = Vector3.right;
        private float tiltAngle;
        private float tiltVel;
        private bool fallen;
        private float respawnAt;
        private Transform barRoot;
        private Transform barFg;
        private Material barFgMat;

        public static float HpForLevel(int level) =>
            level >= 3 ? 10000f : level == 2 ? 1000f : 200f;

        public static int GoldForLevel(int level) =>
            level >= 3 ? 500 : level == 2 ? 100 : 30;

        private void Start()
        {
            self = GetComponent<EnemyBase>();
            if (self != null)
            {
                self.SetPassive(HpForLevel(Level));
                self.ExpReward = 0; // 練習場ではXPは稼げない
                self.GoldReward = GoldForLevel(Level);
                self.OnDamaged += OnHit;
                self.OnDeath += OnDeath;
            }
            if (visual != null)
            {
                baseRot = visual.localRotation;
                basePos = visual.localPosition;
                if (Level == 1) BuildRopeBelt();
                if (Level >= 2) BuildArmor(Level);
                renderers = visual.GetComponentsInChildren<Renderer>(true);
                foreach (var r in renderers)
                {
                    r.material.EnableKeyword("_EMISSION");
                    // パーツ名で質感を付ける（鎧パーツはBuildArmor側で適用済み）
                    string n = r.gameObject.name;
                    if (n.StartsWith("Armor") || n.StartsWith("Pauldron") ||
                        n.StartsWith("Horn") || n.StartsWith("Spike")) continue;
                    if (r.material.mainTexture != null) continue;
                    if (n == "Body" || n == "Head")
                        ProcTextures.ApplyDetail(r.material, ProcTextures.Straw(), 1.5f);
                    else if (n == "Post" || n == "Crossbar" || n == "Base")
                        ProcTextures.ApplyDetail(r.material, ProcTextures.Wood(), 1.5f);
                    else
                        ProcTextures.ApplyDetail(r.material, ProcTextures.Generic(), 1.5f);
                }
            }
            BuildHpBar();
            Debug.Log($"[Dummy] Lv{Level} ready hp={HpForLevel(Level):F0} " +
                      $"gold={GoldForLevel(Level)} pos={transform.position} " +
                      $"visual={(visual != null ? "OK" : "NULL")} bar={(barRoot != null ? "OK" : "NULL")}");
        }

        // Lv1：藁ダミーらしい縄の帯だけ
        private void BuildRopeBelt()
        {
            var rope = new Material(Shader.Find("Standard"));
            rope.color = new Color(0.30f, 0.20f, 0.10f);
            rope.SetFloat("_Glossiness", 0.15f);
            Piece(PrimitiveType.Cylinder, rope, new Vector3(0f, 1.02f, 0f),
                new Vector3(0.62f, 0.07f, 0.62f), "RopeBelt");
            Piece(PrimitiveType.Sphere, rope, new Vector3(0f, 1.02f, 0.30f),
                new Vector3(0.10f, 0.10f, 0.10f), "RopeKnot");
        }

        // ---- レベル別アーマー（ダミーのパーツと同じピボット配下＝一緒に揺れる） ----
        private void BuildArmor(int level)
        {
            bool strong = level >= 3;
            var steel = new Material(Shader.Find("Standard"));
            steel.color = strong ? new Color(0.16f, 0.17f, 0.20f) : new Color(0.55f, 0.58f, 0.62f);
            steel.SetFloat("_Metallic", 0.85f);
            steel.SetFloat("_Glossiness", strong ? 0.65f : 0.55f);
            var gold = new Material(Shader.Find("Standard"));
            gold.color = new Color(0.85f, 0.62f, 0.20f);
            gold.SetFloat("_Metallic", 0.9f);
            gold.SetFloat("_Glossiness", 0.7f);
            ProcTextures.ApplyDetail(steel, ProcTextures.Brushed(), 1.5f);
            ProcTextures.ApplyDetail(gold, ProcTextures.Brushed(), 1.5f);

            float w = strong ? 0.72f : 0.66f;
            Piece(PrimitiveType.Cube, steel, new Vector3(0f, 1.42f, 0f), new Vector3(w, w, w), "ArmorChest");
            if (strong)
                Piece(PrimitiveType.Cube, gold, new Vector3(0f, 1.76f, 0f), new Vector3(0.74f, 0.09f, 0.74f), "ArmorTrim");
            // 兜
            float hs = strong ? 0.46f : 0.42f;
            Piece(PrimitiveType.Sphere, steel, new Vector3(0f, 2.03f, 0f), new Vector3(hs, hs, hs), "ArmorHelm");
            Piece(PrimitiveType.Cylinder, steel, new Vector3(0f, 1.93f, 0f),
                new Vector3(strong ? 0.66f : 0.60f, 0.05f, strong ? 0.66f : 0.60f), "ArmorBrim");
            if (!strong)
                Piece(PrimitiveType.Cylinder, gold, new Vector3(0f, 1.93f, 0f),
                    new Vector3(0.68f, 0.02f, 0.68f), "ArmorBrimTrim");
            if (strong)
            {
                // 兜の赤い羽飾り
                var plumeMat = new Material(Shader.Find("Standard"));
                plumeMat.color = new Color(0.55f, 0.08f, 0.08f);
                plumeMat.SetFloat("_Glossiness", 0.3f);
                ConePiece(plumeMat, new Vector3(0f, 2.24f, -0.05f), 0.055f, 0.26f, "Plume")
                    .localRotation = Quaternion.Euler(-18f, 0f, 0f);
            }
            if (strong)
            {
                // 角（金色コーン）
                var hornL = ConePiece(gold, new Vector3(-0.24f, 2.26f, 0f), 0.09f, 0.30f, "HornL");
                hornL.localRotation = Quaternion.Euler(0f, 0f, 38f);
                var hornR = ConePiece(gold, new Vector3(0.24f, 2.26f, 0f), 0.09f, 0.30f, "HornR");
                hornR.localRotation = Quaternion.Euler(0f, 0f, -38f);
            }
            // 肩当て
            float ps = strong ? 0.40f : 0.32f;
            float px = strong ? 0.50f : 0.44f;
            Piece(PrimitiveType.Sphere, steel, new Vector3(-px, 1.70f, 0f), new Vector3(ps, ps, ps), "PauldronL");
            Piece(PrimitiveType.Sphere, steel, new Vector3(px, 1.70f, 0f), new Vector3(ps, ps, ps), "PauldronR");
            if (strong)
            {
                ConePiece(gold, new Vector3(-px, 1.96f, 0f), 0.07f, 0.22f, "SpikeL");
                ConePiece(gold, new Vector3(px, 1.96f, 0f), 0.07f, 0.22f, "SpikeR");
            }
            // 草摺（腰の鎧）
            float fr = strong ? 0.92f : 0.80f;
            Piece(PrimitiveType.Cylinder, steel, new Vector3(0f, 0.92f, 0f), new Vector3(fr, 0.32f, fr), "ArmorFauld");
            if (strong)
            {
                // 胸の赤い宝石
                var gem = Piece(PrimitiveType.Sphere, steel, new Vector3(0f, 1.50f, 0.37f),
                    new Vector3(0.09f, 0.09f, 0.09f), "ArmorGem");
                var gm = new Material(Shader.Find("Standard"));
                gm.EnableKeyword("_EMISSION");
                gm.SetColor("_EmissionColor", new Color(1f, 0.1f, 0.1f) * 1.6f);
                gm.color = new Color(0.4f, 0.02f, 0.02f);
                gem.GetComponent<Renderer>().material = gm;
            }
        }

        private Transform Piece(PrimitiveType type, Material mat, Vector3 pos, Vector3 scale, string name)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(visual, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = mat;
            return go.transform;
        }

        private Transform ConePiece(Material mat, Vector3 pos, float radius, float height, string name)
        {
            var go = new GameObject(name);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = MakeConeMesh(radius, height);
            var mr = go.AddComponent<MeshRenderer>();
            mr.material = mat;
            go.transform.SetParent(visual, false);
            go.transform.localPosition = pos;
            return go.transform;
        }

        private static Mesh MakeConeMesh(float radius, float height)
        {
            const int seg = 12;
            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();
            verts.Add(new Vector3(0f, height, 0f)); // 頂点
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                verts.Add(new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }
            verts.Add(Vector3.zero); // 底の中心
            for (int i = 0; i < seg; i++)
            {
                int cur = 1 + i, next = 1 + (i + 1) % seg;
                tris.Add(0); tris.Add(next); tris.Add(cur);
                tris.Add(seg + 1); tris.Add(cur); tris.Add(next);
            }
            var mesh = new Mesh { vertices = verts.ToArray(), triangles = tris.ToArray() };
            mesh.RecalculateNormals();
            return mesh;
        }

        private void BuildHpBar()
        {
            barRoot = new GameObject("DummyHpBar").transform;
            barRoot.SetParent(transform, false);
            barRoot.localPosition = new Vector3(0f, 2.48f, 0f);
            var bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bg.name = "BarBg";
            Destroy(bg.GetComponent<Collider>());
            bg.transform.SetParent(barRoot, false);
            bg.transform.localScale = new Vector3(0.94f, 0.12f, 0.02f);
            var bgMat = new Material(Shader.Find("Standard"));
            bgMat.color = new Color(0.05f, 0.05f, 0.06f);
            bg.GetComponent<Renderer>().material = bgMat;
            var fg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fg.name = "BarFg";
            Destroy(fg.GetComponent<Collider>());
            fg.transform.SetParent(barRoot, false);
            fg.transform.localScale = new Vector3(0.90f, 0.075f, 0.03f);
            barFgMat = new Material(Shader.Find("Standard"));
            barFgMat.EnableKeyword("_EMISSION");
            fg.GetComponent<Renderer>().material = barFgMat;
            barFg = fg.transform;
            // レベル表示（両面）
            for (int i = 0; i < 2; i++)
            {
                var labelObj = new GameObject("LevelLabel");
                labelObj.transform.SetParent(barRoot, false);
                labelObj.transform.localPosition = new Vector3(0f, 0.24f, 0f);
                labelObj.transform.localRotation = Quaternion.Euler(0f, i * 180f, 0f);
                var tm = labelObj.AddComponent<TextMesh>();
                tm.text = $"Lv.{Level}";
                tm.fontSize = 44;
                tm.characterSize = 0.085f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = Level >= 3 ? new Color(1f, 0.8f, 0.3f) : Color.white;
            }
        }

        private void OnHit(float amount)
        {
            Vector3 dir = PushDirection();
            tiltAxis = Vector3.Cross(Vector3.up, dir).normalized;
            tiltVel = Mathf.Max(tiltVel, Mathf.Clamp(amount * 4f, 90f, 160f));
            tiltAngle += 5f;
            flash = 1f;
            SlashEffects.SpawnSparks(
                transform.position + Vector3.up * 1.1f,
                new Color(0.85f, 0.72f, 0.42f), 8); // 藁色のしぶき
        }

        private void OnDeath(EnemyBase _)
        {
            fallen = true;
            respawnAt = Time.time + 4f;
            tiltAxis = Vector3.Cross(Vector3.up, PushDirection()).normalized;
        }

        private Vector3 PushDirection()
        {
            var cam = Camera.main;
            Vector3 from = cam != null ? cam.transform.position : transform.position - Vector3.forward;
            Vector3 dir = transform.position - from;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
            return dir.normalized;
        }

        private void Update()
        {
            if (barRoot != null && Camera.main != null)
            {
                barRoot.rotation = Quaternion.LookRotation(
                    barRoot.position - Camera.main.transform.position);
                if (self != null && barFg != null)
                {
                    float ratio = Mathf.Clamp01(self.Hp / Mathf.Max(1f, self.MaxHp));
                    barFg.localScale = new Vector3(0.90f * ratio, 0.075f, 0.03f);
                    barFg.localPosition = new Vector3(-0.45f * (1f - ratio), 0f, 0f);
                    Color c = ratio > 0.5f ? new Color(0.35f, 0.95f, 0.35f)
                        : ratio > 0.25f ? new Color(0.95f, 0.85f, 0.25f)
                        : new Color(0.95f, 0.30f, 0.25f);
                    barFgMat.color = c;
                    barFgMat.SetColor("_EmissionColor", c * 0.7f);
                }
            }

            if (visual == null) return;

            if (fallen)
            {
                Vector3 localAxisF = tiltAxis;
                if (visual.parent != null)
                    localAxisF = visual.parent.InverseTransformDirection(tiltAxis);
                visual.localRotation = Quaternion.Slerp(visual.localRotation,
                    baseRot * Quaternion.AngleAxis(82f, localAxisF), Time.deltaTime * 6f);
                if (Time.time >= respawnAt)
                {
                    fallen = false;
                    tiltAngle = 0f;
                    tiltVel = 0f;
                    visual.localRotation = baseRot;
                    visual.localPosition = basePos;
                    self?.Revive();
                }
                return;
            }

            float spring = 26f, damp = 2.2f;
            tiltVel += (-tiltAngle * spring - tiltVel * damp) * Time.deltaTime;
            tiltAngle += tiltVel * Time.deltaTime;
            tiltAngle = Mathf.Clamp(tiltAngle, -24f, 24f);
            Vector3 localAxis = tiltAxis;
            if (visual.parent != null)
                localAxis = visual.parent.InverseTransformDirection(tiltAxis);
            visual.localRotation = baseRot * Quaternion.AngleAxis(tiltAngle, localAxis);
            visual.localPosition = basePos + Vector3.down * Mathf.Abs(tiltAngle) * 0.0012f;

            if (flash > 0f && renderers != null)
            {
                flash = Mathf.Max(0f, flash - Time.deltaTime * 5f);
                foreach (var r in renderers)
                    r.material.SetColor("_EmissionColor",
                        new Color(1f, 0.85f, 0.55f) * flash * 0.55f);
            }
        }
    }
}
