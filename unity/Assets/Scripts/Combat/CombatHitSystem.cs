using System.Collections.Generic;
using UnityEngine;
using ReLynestra.Enemy;

namespace ReLynestra.Combat
{
    /// <summary>
    /// 攻撃判定：Vivecraft（Minecraft Java＋VR）の仕組みを移植。
    /// ・判定は刃全体ではなく「刃先の点」。前フレーム→現フレームの刃先の
    ///   移動線分と敵カプセル（足元+0.25〜+1.65）の距離で当てる（高速スイング対応）。
    /// ・刃先速度が閾値以上の物理スイング中だけ当たる。速度はダメージに使わない。
    /// ・1回のスイングで同じ敵は1回まで。スイングが止まるか刃先が敵から
    ///   出たらリセット（本家changelog明記のルール）。
    /// ・ダメージ = 武器固定値36 × バニラ式チャージ係数 (0.2 + 0.8×charge²)。
    ///   クールダウンは剣と同じ0.625秒。振った時点でチャージ消費（空振りも）。
    /// ・フルチャージのヒットは薙ぎ払い：主対象の周囲1.1mの敵にも小ダメージ。
    /// ・敵の被ダメージ無敵時間はバニラと同じ0.5秒。
    /// 居合倍率と必殺ゲージはこのゲーム側の層として上に乗せてある。
    /// </summary>
    public class CombatHitSystem : MonoBehaviour
    {
        public static float ChargeRatio { get; private set; } = 1f;
        public const float ChargeTime = 0.625f; // 剣の攻撃速度1.6回/秒
        public const float MinDamage = 18f;
        public const float MaxDamage = 45f;
        // スイング成立は「手の速さ」で見る（Vivecraftはコントローラーの動き基準）。
        // 刃先は柄から遠い分だけ増幅されるので、刃先10m/sは日常の振りでも届いてしまう。
        public const float SwingGripSpeed = 5.0f;
        public const float SwingTipSpeed = 8.0f;
        private float lastSwingAt = -99f;

        private KatanaObject katana;
        private Vector3 prevTip;
        private bool prevInit;
        private bool swinging;
        private float attackCharge = 1f;
        private readonly HashSet<EnemyBase> hitThisSwing = new HashSet<EnemyBase>();
        private readonly Dictionary<EnemyBase, float> invulnUntil =
            new Dictionary<EnemyBase, float>();

        private void Start()
        {
            katana = FindObjectOfType<KatanaObject>();
        }

        private void Update()
        {
            ChargeRatio = Mathf.Clamp01((Time.time - lastSwingAt) / ChargeTime);
            if (katana == null || !katana.IsHeld) { prevInit = false; swinging = false; return; }
            var tipT = katana.transform.Find("Tip");
            if (tipT == null) return;
            Vector3 tip = tipT.position;
            if (!prevInit) { prevTip = tip; prevInit = true; }

            // 物理スイングの開始/終了（刃先速度のヒステリシス）
            if (!swinging && katana.GripSpeed > SwingGripSpeed && katana.TipSpeed > SwingTipSpeed)
            {
                swinging = true;
                hitThisSwing.Clear();
                Debug.Log($"[Combat] swing start grip={katana.GripSpeed:F1} tip={katana.TipSpeed:F1}");
                // 振った時点でチャージ消費（バニラの攻撃クールダウン）
                attackCharge = ChargeRatio;
                lastSwingAt = Time.time;
                // 振り音はスイング成立の瞬間だけ（軽い手の動きでは鳴らさない）
                Audio.AudioManager.PlaySwing();
                if (Sheath.Instance != null && Sheath.Instance.IaidoArmed)
                {
                    var mid = katana.transform.position + katana.transform.forward * 0.45f;
                    Effects.SlashEffects.SpawnSlash(mid, tip - prevTip,
                        new Color(0.55f, 0.8f, 1f, 0.9f), 1.5f);
                    Audio.AudioManager.PlayIaido();
                }
            }
            else if (swinging && katana.GripSpeed < 1.0f && katana.TipSpeed < 2.5f)
            {
                swinging = false;
                hitThisSwing.Clear();
            }

            foreach (var enemy in FindObjectsOfType<EnemyBase>())
            {
                if (enemy.State == EnemyState.Dead) continue;
                Vector3 e0 = enemy.transform.position + Vector3.up * 0.25f;
                Vector3 e1 = enemy.transform.position + Vector3.up * 1.65f;

                // 刃先が敵から出たら「このスイングで当てた」記録をリセット（本家ルール）
                bool tipInside = DistancePointSegment(tip, e0, e1) < 0.42f;
                if (!tipInside) hitThisSwing.Remove(enemy);
                if (!swinging) continue;
                if (hitThisSwing.Contains(enemy)) continue;
                if (invulnUntil.TryGetValue(enemy, out float until) && Time.time < until)
                    continue;
                // 刃先の移動線分（前→現フレーム）で高速スイングのすり抜けを防ぐ
                if (SegmentSegmentDistance(prevTip, tip, e0, e1, out _) > 0.42f) continue;

                // 通常攻撃ダメージは18〜45：当たった瞬間の刃先速度で決まる
                // （成立ギリギリ8m/s＝18、本気の振り18m/s＝45）
                float speedFactor = Mathf.Clamp01((katana.TipSpeed - SwingTipSpeed) / 10f);
                float damage = MinDamage + (MaxDamage - MinDamage) * speedFactor;
                if (Sheath.Instance != null)
                {
                    if (Sheath.Instance.DamageMultiplier > 1f)
                        Sheath.Instance.NotifyIaidoHit();
                    damage *= Sheath.Instance.DamageMultiplier;
                }
                hitThisSwing.Add(enemy);
                invulnUntil[enemy] = Time.time + 0.5f;
                enemy.TakeDamage(damage);
                KatanaSkills.Instance?.AddUltGauge(damage);
                Vector3 center = enemy.transform.position + Vector3.up * 1.1f;
                ShowDamageNumber(center + Vector3.up * 0.9f, damage);
                Debug.Log($"[Combat] hit {enemy.DisplayName} dmg={damage:F0} charge={attackCharge:F2} tipSpeed={katana.TipSpeed:F1}");

                // 薙ぎ払い：フルチャージなら周囲の敵にも小ダメージ
                if (attackCharge >= 0.99f)
                {
                    foreach (var other in FindObjectsOfType<EnemyBase>())
                    {
                        if (other == enemy || other.State == EnemyState.Dead) continue;
                        if (Vector3.Distance(other.transform.position,
                                enemy.transform.position) > 1.1f) continue;
                        if (invulnUntil.TryGetValue(other, out float u2) && Time.time < u2)
                            continue;
                        float sub = Mathf.Max(1f, damage * 0.25f);
                        invulnUntil[other] = Time.time + 0.5f;
                        hitThisSwing.Add(other);
                        other.TakeDamage(sub);
                        Vector3 c2 = other.transform.position + Vector3.up * 1.1f;
                        ShowDamageNumber(c2 + Vector3.up * 0.9f, sub);
                        Debug.Log($"[Combat] sweep {other.DisplayName} dmg={sub:F0}");
                    }
                }
            }
            prevTip = tip;
        }

        private static float DistancePointSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float t = ab.sqrMagnitude > 0.0001f
                ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector3.Distance(p, a + ab * t);
        }

        /// <summary>線分同士の最短距離</summary>
        private static float SegmentSegmentDistance(
            Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2, out float s)
        {
            Vector3 d1 = q1 - p1, d2 = q2 - p2, r = p1 - p2;
            float a = Vector3.Dot(d1, d1), e = Vector3.Dot(d2, d2), f = Vector3.Dot(d2, r);
            float t;
            if (a <= 1e-8f && e <= 1e-8f) { s = 0f; return r.magnitude; }
            if (a <= 1e-8f) { s = 0f; t = Mathf.Clamp01(f / e); }
            else
            {
                float c = Vector3.Dot(d1, r);
                if (e <= 1e-8f) { t = 0f; s = Mathf.Clamp01(-c / a); }
                else
                {
                    float b = Vector3.Dot(d1, d2), denom = a * e - b * b;
                    s = denom > 1e-8f ? Mathf.Clamp01((b * f - c * e) / denom) : 0f;
                    t = (b * s + f) / e;
                    if (t < 0f) { t = 0f; s = Mathf.Clamp01(-c / a); }
                    else if (t > 1f) { t = 1f; s = Mathf.Clamp01((b - c) / a); }
                }
            }
            return Vector3.Distance(p1 + d1 * s, p2 + d2 * t);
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
