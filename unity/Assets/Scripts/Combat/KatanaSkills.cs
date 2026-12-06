using UnityEngine;
using UnityEngine.XR;
using ReLynestra.Enemy;

namespace ReLynestra.Combat
{
    /// <summary>
    /// 刀スキル（本家構成）：
    ///  右トリガー Judgement Cuts（周囲多段斬り）
    ///  右メニュー Void Slash（斬撃波）
    ///  左トリガー Storm Piercer（前方突進斬り）
    ///  左メニュー Judgement Cut End（ULTIMATE、ゲージ100%消費）
    /// Ultゲージは与ダメージで溜まる（100%超え可、本家仕様）。
    /// </summary>
    public class KatanaSkills : MonoBehaviour
    {
        public static KatanaSkills Instance { get; private set; }
        public float UltGauge { get; private set; }

        private readonly float[] cooldowns = new float[4];
        private KatanaObject katana;

        private void Awake() => Instance = this;

        private void Start() => katana = FindObjectOfType<KatanaObject>();

        public float CooldownRemaining(int index) =>
            Mathf.Max(0f, cooldowns[index] - Time.time);

        public void AddUltGauge(float damage)
        {
            UltGauge = Mathf.Min(UltGauge + damage * 0.35f, 300f);
        }

        private static bool Button(XRNode node, InputFeatureUsage<bool> usage)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            return device.isValid && device.TryGetFeatureValue(usage, out bool v) && v;
        }

        private readonly bool[] prevButton = new bool[4];

        private void Update()
        {
            if (katana == null || !katana.IsHeld) return;
            bool[] now =
            {
                Button(XRNode.RightHand, CommonUsages.triggerButton),
                Button(XRNode.RightHand, CommonUsages.menuButton),
                Button(XRNode.LeftHand, CommonUsages.triggerButton),
                Button(XRNode.LeftHand, CommonUsages.menuButton),
            };
            for (int i = 0; i < 4; i++)
            {
                if (now[i] && !prevButton[i] && CooldownRemaining(i) <= 0f)
                    Cast(i);
                prevButton[i] = now[i];
            }
        }

        private void Cast(int index)
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            // 発生位置は頭ではなく体の中心（足元＋腰高）を使う
            var xrOrigin = FindObjectOfType<Unity.XR.CoreUtils.XROrigin>();
            Vector3 feet = xrOrigin != null ? xrOrigin.transform.position
                : cam.transform.position - Vector3.up * 1.4f;
            feet.y = 0f;
            Vector3 origin = feet + Vector3.up * 1.1f;

            switch (index)
            {
                case 0: // Judgement Cuts: 周囲3mに3回斬撃
                    cooldowns[0] = Time.time + 8f;
                    Audio.AudioManager.PlaySkill();
                    SlashEffect(origin, new Color(0.55f, 0.85f, 1f), 3f);
                    DamageAround(origin, 3.2f, 45f, true);
                    break;
                case 1: // Void Slash: 前方へ斬撃波
                    cooldowns[1] = Time.time + 6f;
                    Audio.AudioManager.PlaySkill();
                    SpawnWave(katana.transform.position, forward);
                    break;
                case 2: // Storm Piercer: 前方突進＋貫通斬り（本家は紫の大爆発＋残滓）
                    cooldowns[2] = Time.time + 10f;
                    Audio.AudioManager.PlaySkill();
                    DamageInLine(origin, forward, 6f, 1.2f, 70f);
                    Effects.SlashEffects.SpawnExplosion(origin + forward * 3f,
                        new Color(0.62f, 0.2f, 0.95f));
                    break;
                case 3: // Judgement Cut End: ULTIMATE
                    if (UltGauge < 100f) return;
                    UltGauge -= 100f;
                    cooldowns[3] = Time.time + 3f;
                    StartCoroutine(UltSequence(feet));
                    break;
            }
            Debug.Log($"[Skills] cast {index}");
        }

        // ウルト演出：円形の枠が広がり0.8秒チャージ→ドーム内に斬撃が乱れ飛ぶ
        private System.Collections.IEnumerator UltSequence(Vector3 feet)
        {
            var color = new Color(0.45f, 0.7f, 1f);
            Audio.AudioManager.PlayUltCharge();
            Effects.SlashEffects.SpawnExpandingRing(feet, color, 6f, 0.8f);
            yield return new WaitForSeconds(0.8f);

            Audio.AudioManager.PlayUlt();
            Vector3 center = feet + Vector3.up * 1.1f;
            Effects.SlashEffects.SpawnDome(feet, color, 6f, 0.7f);
            DamageAround(center, 6f, 180f);
            // ドームの中に斬撃が「しゅばばば」と連続で発生
            for (int i = 0; i < 22; i++)
            {
                Vector2 r = Random.insideUnitCircle * 5.2f;
                var pos = feet + new Vector3(r.x, Random.Range(0.4f, 3.2f), r.y);
                Effects.SlashEffects.SpawnSlash(pos, Random.insideUnitSphere,
                    new Color(0.55f, 0.85f, 1f, 0.95f), Random.Range(1.0f, 1.8f));
                if (i % 3 == 0) Audio.AudioManager.PlaySwing();
                yield return new WaitForSeconds(0.03f);
            }
        }

        private void DamageAround(Vector3 center, float radius, float damage,
            bool slashOnEnemies = false)
        {
            foreach (var enemy in FindObjectsOfType<EnemyBase>())
            {
                if (enemy.State == EnemyState.Dead) continue;
                if (Vector3.Distance(enemy.transform.position, center) <= radius)
                {
                    enemy.TakeDamage(damage);
                    CombatHitSystem.ShowDamageNumber(
                        enemy.transform.position + Vector3.up * 2f, damage);
                    if (slashOnEnemies)
                        Effects.SlashEffects.SpawnSlash(
                            enemy.transform.position + Vector3.up * 1.2f,
                            Random.insideUnitSphere,
                            new Color(0.4f, 0.85f, 1f, 0.9f), 1.2f);
                }
            }
        }

        private void DamageInLine(Vector3 origin, Vector3 dir, float length,
            float width, float damage)
        {
            foreach (var enemy in FindObjectsOfType<EnemyBase>())
            {
                if (enemy.State == EnemyState.Dead) continue;
                Vector3 to = enemy.transform.position - origin;
                float along = Vector3.Dot(to, dir);
                if (along < 0f || along > length) continue;
                if ((to - dir * along).magnitude > width) continue;
                enemy.TakeDamage(damage);
                CombatHitSystem.ShowDamageNumber(
                    enemy.transform.position + Vector3.up * 2f, damage);
            }
        }

        private static void SlashEffect(Vector3 pos, Color color, float size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "SlashRing";
            go.transform.position = pos + Vector3.up * 1.1f;
            go.transform.localScale = new Vector3(size, 0.06f, size);
            var mat = new Material(Shader.Find("Standard")) { color = color };
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 2f);
            go.GetComponent<Renderer>().material = mat;
            DestroyImmediate(go.GetComponent<Collider>());
            Destroy(go, 0.35f);
        }

        private static void SpawnWave(Vector3 pos, Vector3 dir)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "VoidSlashWave";
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(dir);
            go.transform.localScale = new Vector3(1.4f, 0.08f, 0.25f);
            var mat = new Material(Shader.Find("Standard"))
                { color = new Color(0.55f, 0.85f, 1f) };
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.4f, 0.75f, 1f) * 2.2f);
            go.GetComponent<Renderer>().material = mat;
            DestroyImmediate(go.GetComponent<Collider>());
            var wave = go.AddComponent<VoidSlashWave>();
            wave.direction = dir;
        }
    }

    public class VoidSlashWave : MonoBehaviour
    {
        public Vector3 direction;
        private float life;
        private readonly System.Collections.Generic.HashSet<EnemyBase> hit =
            new System.Collections.Generic.HashSet<EnemyBase>();

        private void Update()
        {
            life += Time.deltaTime;
            transform.position += direction * 14f * Time.deltaTime;
            foreach (var enemy in FindObjectsOfType<EnemyBase>())
            {
                if (enemy.State == EnemyState.Dead || hit.Contains(enemy)) continue;
                if (Vector3.Distance(enemy.transform.position + Vector3.up * 1.1f,
                        transform.position) < 0.9f)
                {
                    hit.Add(enemy);
                    enemy.TakeDamage(60f);
                    CombatHitSystem.ShowDamageNumber(
                        enemy.transform.position + Vector3.up * 2f, 60f);
                }
            }
            if (life > 1.2f) Destroy(gameObject);
        }
    }
}
