using System.Collections.Generic;
using UnityEngine;
using ReLynestra.Enemy;

namespace ReLynestra.Combat
{
    /// <summary>
    /// 斬撃判定（作り直し版）：
    /// ・刃の線分（柄→刃先）の前フレーム→現フレームの掃引と、敵の体の線分
    ///   （足元+0.25〜+1.65）との最短距離で当てる。速い振りでもすり抜けない。
    /// ・接触点の速度（柄〜刃先で補間）が2.5m/s以上、かつ柄の速度が1.0m/s以上
    ///   （＝腕ごと振っている）の時だけヒット。手首だけの動きは柄がほぼ止まるので当たらない。
    /// ・1回の振りにつき敵ごとに1ヒット（振りの判定は刃先速度のヒステリシス）。
    /// ダメージ = 刃先速度×3.2（上限45）×チャージ（0.6秒）×居合倍率。
    /// 市販VR剣ゲーの方式に寄せた追加ルール：
    /// ・刃筋：刃の向き（刃が向く方向）と接触点の速度方向が合っている時だけ斬撃になる。
    ///   ズレが大きい（alignment<0.4）と平打ちで無効、合うほどダメージが伸びる。
    /// ・突き：斬撃と分離。刃先が刃の軸方向に3.0m/s以上で敵に入ったら突きヒット
    ///   （方向の一致 dot>0.7、Saints & Sinners系の公開実装値ベース）。
    /// </summary>
    public class CombatHitSystem : MonoBehaviour
    {
        /// <summary>通常攻撃のチャージ（0.6秒でフル、マイクラJavaの攻撃インジケーター風）</summary>
        public static float ChargeRatio { get; private set; } = 1f;
        public const float ChargeTime = 0.6f;
        private float lastSwingAt = -99f;

        private KatanaObject katana;
        private Vector3 prevGrip, prevTip;
        private Vector3 prevOriginPos;
        private bool prevInit;
        private bool swinging;
        private int swingId;
        private float swingCharge = 1f;
        private readonly Dictionary<EnemyBase, int> lastHitSwing =
            new Dictionary<EnemyBase, int>();
        private readonly Dictionary<EnemyBase, float> hitCooldowns =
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
            Vector3 grip = katana.transform.position;
            Vector3 tip = tipT.position;
            var originT = FindObjectOfType<Unity.XR.CoreUtils.XROrigin>();
            Vector3 originPos = originT != null ? originT.transform.position : Vector3.zero;
            if (!prevInit) { prevGrip = grip; prevTip = tip; prevOriginPos = originPos; prevInit = true; }
            float dt = Mathf.Max(Time.deltaTime, 0.001f);
            Vector3 gripVel = (grip - prevGrip) / dt;
            Vector3 tipVel = (tip - prevTip) / dt;
            Vector3 originVel = (originPos - prevOriginPos) / dt;
            prevOriginPos = originPos;

            // 振りの開始/終了（刃先速度：3.0で開始、1.8で終了）
            if (!swinging && katana.TipSpeed > 3.0f)
            {
                swinging = true;
                swingId++;
                // チャージは「振った瞬間」に消費する（当たらなくても減る）
                swingCharge = ChargeRatio;
                lastSwingAt = Time.time;
            }
            else if (swinging && katana.TipSpeed < 1.8f) swinging = false;

            // ===== 突き（斬撃と分離） =====
            if (katana.TipSpeed >= 3.0f)
            {
                Vector3 stabVel = tipVel - originVel;
                if (stabVel.sqrMagnitude > 0.01f)
                {
                    float axis = Vector3.Dot(stabVel.normalized, katana.transform.forward);
                    if (axis > 0.7f)
                    {
                        foreach (var enemy in FindObjectsOfType<EnemyBase>())
                        {
                            if (enemy.State == EnemyState.Dead) continue;
                            if (hitCooldowns.TryGetValue(enemy, out float cd) && Time.time < cd)
                                continue;
                            Vector3 e0 = enemy.transform.position + Vector3.up * 0.25f;
                            Vector3 e1 = enemy.transform.position + Vector3.up * 1.65f;
                            if (SegmentSegmentDistance(prevTip, tip, e0, e1, out _) > 0.30f)
                                continue;
                            float dmg = Mathf.Clamp(katana.TipSpeed * 3.2f, 0f, 45f) * 1.15f;
                            dmg *= 0.40f + 0.60f * (swinging ? swingCharge : ChargeRatio);
                            lastSwingAt = Time.time;
                            if (Sheath.Instance != null)
                            {
                                if (Sheath.Instance.DamageMultiplier > 1f)
                                    Sheath.Instance.NotifyIaidoHit();
                                dmg *= Sheath.Instance.DamageMultiplier;
                            }
                            hitCooldowns[enemy] = Time.time + 0.35f;
                            if (swinging) lastHitSwing[enemy] = swingId;
                            enemy.TakeDamage(dmg);
                            KatanaSkills.Instance?.AddUltGauge(dmg);
                            Vector3 c = enemy.transform.position + Vector3.up * 1.1f;
                            ShowDamageNumber(c + Vector3.up * 0.9f, dmg);
                            Debug.Log($"[Combat] STAB {enemy.DisplayName} dmg={dmg:F0} speed={katana.TipSpeed:F1} axis={axis:F2}");
                        }
                    }
                }
            }

            if (swinging)
            {
                foreach (var enemy in FindObjectsOfType<EnemyBase>())
                {
                    if (enemy.State == EnemyState.Dead) continue;
                    if (lastHitSwing.TryGetValue(enemy, out int s) && s == swingId) continue;
                    if (hitCooldowns.TryGetValue(enemy, out float until) && Time.time < until)
                        continue;

                    Vector3 e0 = enemy.transform.position + Vector3.up * 0.25f;
                    Vector3 e1 = enemy.transform.position + Vector3.up * 1.65f;
                    float tBlade = 0f;
                    float d = SegmentSegmentDistance(prevGrip, prevTip, e0, e1, out tBlade);
                    float dNow = SegmentSegmentDistance(grip, tip, e0, e1, out float tNow);
                    if (dNow < d) { d = dNow; tBlade = tNow; }
                    d = Mathf.Min(d, SegmentSegmentDistance(prevGrip, grip, e0, e1, out _));
                    d = Mathf.Min(d, SegmentSegmentDistance(prevTip, tip, e0, e1, out _));
                    if (d > 0.34f) continue;

                    // 接触点の速度と柄の速度で「腕で振った斬撃」か判定
                    float contactSpeed = Mathf.Lerp(katana.GripSpeed, katana.TipSpeed,
                        Mathf.Clamp01(tBlade));
                    if (contactSpeed < 2.5f || katana.GripSpeed < 1.0f) continue;

                    // 刃筋：刃が向く方向（刀のローカル-Y）と接触点の速度方向の一致
                    Vector3 contactVel = Vector3.Lerp(gripVel, tipVel,
                        Mathf.Clamp01(tBlade)) - originVel;
                    if (contactVel.sqrMagnitude < 0.01f) continue;
                    Vector3 edgeDir = -katana.transform.up;
                    float alignment = Mathf.Abs(Vector3.Dot(
                        contactVel.normalized, edgeDir));
                    if (alignment < 0.4f) continue; // 平打ちは斬れない

                    float damage = Mathf.Clamp(katana.TipSpeed * 3.2f, 0f, 45f);
                    damage *= 0.45f + 0.55f * alignment;
                    damage *= 0.40f + 0.60f * swingCharge;
                    if (Sheath.Instance != null)
                    {
                        if (Sheath.Instance.DamageMultiplier > 1f)
                            Sheath.Instance.NotifyIaidoHit();
                        damage *= Sheath.Instance.DamageMultiplier;
                    }
                    lastHitSwing[enemy] = swingId;
                    hitCooldowns[enemy] = Time.time + 0.25f;
                    enemy.TakeDamage(damage);
                    KatanaSkills.Instance?.AddUltGauge(damage);
                    Vector3 center = enemy.transform.position + Vector3.up * 1.1f;
                    ShowDamageNumber(center + Vector3.up * 0.9f, damage);
                    Debug.Log($"[Combat] hit {enemy.DisplayName} dmg={damage:F0} speed={katana.TipSpeed:F1} grip={katana.GripSpeed:F1}");
                }
            }
            prevGrip = grip;
            prevTip = tip;
        }

        /// <summary>線分同士の最短距離。s には線分ab上の最近点パラメータを返す</summary>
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
