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
        private readonly Queue<float> speedHistory = new Queue<float>();

        private void Start()
        {
            katana = FindObjectOfType<KatanaObject>();
        }

        private void Update()
        {
            ChargeRatio = Mathf.Clamp01((Time.time - lastSwingAt) / ChargeTime);
            if (katana == null || !katana.IsHeld) return;
            // しっかり振った時だけ当てる：一瞬の手首の動き（スパイク）を除外し、
            // 直近5フレーム中3フレーム以上が7m/s超えの時だけ攻撃発生
            speedHistory.Enqueue(katana.TipSpeed);
            while (speedHistory.Count > 5) speedHistory.Dequeue();
            int fastFrames = 0;
            foreach (var v in speedHistory) if (v > 7f) fastFrames++;
            if (katana.TipSpeed <= 7f || fastFrames < 3) return;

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
                if (Sheath.Instance != null) damage *= Sheath.Instance.DamageMultiplier;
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
            tm.color = damage >= 50f ? new Color(1f, 0.35f, 0.25f) : Color.white;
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
