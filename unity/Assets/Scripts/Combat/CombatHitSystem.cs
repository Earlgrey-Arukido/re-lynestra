using System.Collections.Generic;
using UnityEngine;
using ReLynestra.Enemy;

namespace ReLynestra.Combat
{
    /// <summary>
    /// 斬撃判定：刀の刃（柄〜刃先の線分）と敵の距離で当てる。
    /// ダメージ = 振り速度 × 8（上限90、本家刀約40/ヒット・敵HP約350に合わせた）、最低速度2.5m/s。敵ごとに0.35秒クールダウン。
    /// ダメージ数字を表示する。
    /// </summary>
    public class CombatHitSystem : MonoBehaviour
    {
        /// <summary>通常攻撃のチャージ（0.6秒でフル、マイクラJavaの攻撃インジケーター風）</summary>
        public static float ChargeRatio { get; private set; } = 1f;
        public const float ChargeTime = 0.6f;
        private float lastSwingAt = -99f;

        private KatanaObject katana;
        private readonly Dictionary<EnemyBase, float> hitCooldowns =
            new Dictionary<EnemyBase, float>();
        private readonly HashSet<EnemyBase> insideBlade = new HashSet<EnemyBase>();
        private float swingTravel;
        private Vector3 lastGripLocal;
        private bool gripInit;

        private void Start()
        {
            katana = FindObjectOfType<KatanaObject>();
        }

        private void Update()
        {
            ChargeRatio = Mathf.Clamp01((Time.time - lastSwingAt) / ChargeTime);
            if (katana == null || !katana.IsHeld) { gripInit = false; return; }
            // しっかり振った時だけ当てる：刃先ではなく「握りの移動量」で判定する。
            // 手首だけ回す動きは刃先が大きく動いても握りはほぼ動かないので当たらない。
            // 腕ごと振れば握りが0.22m動くので即発生（遅延なし）。
            var origin = FindObjectOfType<Unity.XR.CoreUtils.XROrigin>();
            Vector3 gripLocal = origin != null
                ? origin.transform.InverseTransformPoint(katana.transform.position)
                : katana.transform.position;
            if (!gripInit) { lastGripLocal = gripLocal; gripInit = true; }
            float gripMove = Vector3.Distance(gripLocal, lastGripLocal);
            lastGripLocal = gripLocal;
            if (katana.TipSpeed > 4f)
                swingTravel += gripMove;
            else if (katana.TipSpeed < 2f)
                swingTravel = 0f;
            if (katana.TipSpeed <= 7f || swingTravel < 0.22f) return;

            Vector3 a = katana.transform.position;
            var tip = katana.transform.Find("Tip");
            if (tip == null) return;
            Vector3 b = tip.position;

            foreach (var enemy in FindObjectsOfType<EnemyBase>())
            {
                if (enemy.State == EnemyState.Dead) continue;
                if (hitCooldowns.TryGetValue(enemy, out float until) && Time.time < until)
                    continue;

                Vector3 center = enemy.transform.position + Vector3.up * 1.1f;
                if (DistancePointSegment(center, a, b) > 0.55f)
                {
                    insideBlade.Remove(enemy);
                    continue;
                }
                // 刃が入ったままでは連続ヒットしない（離れて初めて次の1振り）
                if (insideBlade.Contains(enemy)) continue;
                insideBlade.Add(enemy);

                // ダメージ式：切っ先速度×3.2（上限45）、チャージで最大-60%
                // 速さ8m/s→26、10m/s→32、12m/s→38、14m/s以上→45
                float damage = Mathf.Clamp(katana.TipSpeed * 3.2f, 0f, 45f);
                damage *= 0.40f + 0.60f * ChargeRatio;
                lastSwingAt = Time.time;
                if (Sheath.Instance != null)
                {
                    if (Sheath.Instance.DamageMultiplier > 1f)
                        Sheath.Instance.NotifyIaidoHit();
                    damage *= Sheath.Instance.DamageMultiplier;
                }
                hitCooldowns[enemy] = Time.time + 0.35f;
                enemy.TakeDamage(damage);
                KatanaSkills.Instance?.AddUltGauge(damage);
                ShowDamageNumber(center + Vector3.up * 0.9f, damage);
                Debug.Log($"[Combat] hit {enemy.DisplayName} dmg={damage:F0} speed={katana.TipSpeed:F1}");
            }
        }

        private static float DistancePointSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float t = ab.sqrMagnitude > 0.0001f
                ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector3.Distance(p, a + ab * t);
        }

        public static void ShowDamageNumber(Vector3 pos, float damage)
        {
            var go = new GameObject("DamageNumber");
            go.transform.position = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = "-" + Mathf.RoundToInt(damage);
            tm.fontSize = 96;
            tm.characterSize = 0.09f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = new Color(1f, 0.15f, 0.10f); // 本家は赤字で統一
            var font = Resources.Load<Font>("GameFont");
            if (font != null)
            {
                tm.font = font;
                go.GetComponent<Renderer>().material = font.material;
            }
            go.AddComponent<DamageNumberFloat>();
        }
    }

    public class DamageNumberFloat : MonoBehaviour
    {
        private float life;
        private void Update()
        {
            life += Time.deltaTime;
            transform.position += Vector3.up * Time.deltaTime * 0.7f;
            var cam = Camera.main;
            if (cam != null)
                transform.rotation = Quaternion.LookRotation(
                    transform.position - cam.transform.position);
            if (life > 0.9f) Destroy(gameObject);
        }
    }
}
