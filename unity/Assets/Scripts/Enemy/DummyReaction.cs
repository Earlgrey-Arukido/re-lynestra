using UnityEngine;
using ReLynestra.Combat;
using ReLynestra.Effects;

namespace ReLynestra.Enemy
{
    /// <summary>
    /// 訓練ダミー（HP1000）：見た目（プロトタイプの藁ダミー）はそのままに、
    /// 斬られたら大きく揺れて、一瞬光って、藁しぶきが出る。
    /// 頭上にHPバー。倒したら倒れて4秒で復活する。
    /// </summary>
    public class DummyReaction : MonoBehaviour
    {
        public Transform visual;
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

        private void Start()
        {
            self = GetComponent<EnemyBase>();
            if (self != null)
            {
                // 実行時に確実にHP1000のダミーにする
                self.SetPassive(1000f);
                self.OnDamaged += OnHit;
                self.OnDeath += OnDeath;
            }
            if (visual != null)
            {
                baseRot = visual.localRotation;
                basePos = visual.localPosition;
                renderers = visual.GetComponentsInChildren<Renderer>(true);
                foreach (var r in renderers)
                    r.material.EnableKeyword("_EMISSION");
            }
            BuildHpBar();
        }

        private void BuildHpBar()
        {
            barRoot = new GameObject("DummyHpBar").transform;
            barRoot.SetParent(transform, false);
            barRoot.localPosition = new Vector3(0f, 2.05f, 0f);
            var bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bg.name = "BarBg";
            Destroy(bg.GetComponent<Collider>());
            bg.transform.SetParent(barRoot, false);
            bg.transform.localScale = new Vector3(0.74f, 0.10f, 0.02f);
            var bgMat = new Material(Shader.Find("Standard"));
            bgMat.color = new Color(0.05f, 0.05f, 0.06f);
            bg.GetComponent<Renderer>().material = bgMat;
            var fg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fg.name = "BarFg";
            Destroy(fg.GetComponent<Collider>());
            fg.transform.SetParent(barRoot, false);
            fg.transform.localScale = new Vector3(0.70f, 0.06f, 0.03f);
            barFgMat = new Material(Shader.Find("Standard"));
            barFgMat.EnableKeyword("_EMISSION");
            fg.GetComponent<Renderer>().material = barFgMat;
            barFg = fg.transform;
        }

        private void OnHit(float amount)
        {
            Vector3 dir = PushDirection();
            tiltAxis = Vector3.Cross(Vector3.up, dir).normalized;
            // 今回は遠慮なく大きく：初速を強く＋即時のめり込みも足す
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
            // HPバーは常にカメラを向く
            if (barRoot != null && Camera.main != null)
            {
                barRoot.rotation = Quaternion.LookRotation(
                    barRoot.position - Camera.main.transform.position);
                if (self != null && barFg != null)
                {
                    float ratio = Mathf.Clamp01(self.Hp / Mathf.Max(1f, self.MaxHp));
                    barFg.localScale = new Vector3(0.70f * ratio, 0.06f, 0.03f);
                    barFg.localPosition = new Vector3(-0.35f * (1f - ratio), 0f, 0f);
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
                // 倒れたまま静止 → 4秒で復活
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

            // バネ減衰：弱めのバネ＋弱い減衰で、大きく長く揺れる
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
