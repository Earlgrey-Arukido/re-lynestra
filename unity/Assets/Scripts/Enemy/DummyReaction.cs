using UnityEngine;
using ReLynestra.Combat;
using ReLynestra.Effects;

namespace ReLynestra.Enemy
{
    /// <summary>
    /// 訓練ダミーの反応：見た目（プロトタイプの藁ダミー）はそのままに、
    /// 斬られたら衝撃で揺れて（バネ減衰）、一瞬光って、藁しぶきが出る。
    /// </summary>
    public class DummyReaction : MonoBehaviour
    {
        private Transform visual;
        private Quaternion baseRot;
        private Vector3 basePos;
        private Renderer[] renderers;
        private float flash;
        private Vector3 tiltAxis = Vector3.right;
        private float tiltAngle;
        private float tiltVel;

        private void Start()
        {
            var self = GetComponent<EnemyBase>();
            if (self != null) self.OnDamaged += OnHit;

            // 一番近いプロトタイプの藁ダミー（TargetDummy*）を自分の見た目にする
            float best = 1.2f;
            foreach (var go in FindObjectsOfType<GameObject>())
            {
                if (!go.name.StartsWith("TargetDummy")) continue;
                float d = Vector3.Distance(go.transform.position, transform.position);
                if (d < best) { best = d; visual = go.transform; }
            }
            if (visual != null)
            {
                baseRot = visual.localRotation;
                basePos = visual.localPosition;
                renderers = visual.GetComponentsInChildren<Renderer>(true);
                foreach (var r in renderers)
                {
                    // 光らせるためマテリアルを個別化しておく
                    r.material.EnableKeyword("_EMISSION");
                }
            }
        }

        private void OnHit(float amount)
        {
            // プレイヤーから離れる向きに倒れ込む
            var cam = Camera.main;
            Vector3 from = cam != null ? cam.transform.position : transform.position - Vector3.forward;
            Vector3 dir = transform.position - from;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
            dir.Normalize();
            tiltAxis = Vector3.Cross(Vector3.up, dir).normalized;
            tiltVel += Mathf.Clamp(amount * 3.5f, 35f, 130f);
            flash = 1f;
            SlashEffects.SpawnSparks(
                transform.position + Vector3.up * 1.1f,
                new Color(0.85f, 0.72f, 0.42f), 8); // 藁色のしぶき
        }

        private void Update()
        {
            if (visual == null) return;
            // バネ減衰で揺れを戻す
            float spring = 55f, damp = 6f;
            tiltVel += (-tiltAngle * spring - tiltVel * damp) * Time.deltaTime;
            tiltAngle += tiltVel * Time.deltaTime;
            tiltAngle = Mathf.Clamp(tiltAngle, -22f, 22f);
            // 傾け軸はワールドで決めたので、親のローカル空間に直してから適用
            Vector3 localAxis = tiltAxis;
            if (visual.parent != null)
                localAxis = visual.parent.InverseTransformDirection(tiltAxis);
            visual.localRotation = baseRot * Quaternion.AngleAxis(tiltAngle, localAxis);
            // ついでに少しだけ沈む（衝撃の重み）
            visual.localPosition = basePos + Vector3.down * Mathf.Abs(tiltAngle) * 0.0012f;

            if (flash > 0f)
            {
                flash = Mathf.Max(0f, flash - Time.deltaTime * 5f);
                foreach (var r in renderers)
                    r.material.SetColor("_EmissionColor",
                        new Color(1f, 0.85f, 0.55f) * flash * 0.55f);
            }
        }
    }
}
