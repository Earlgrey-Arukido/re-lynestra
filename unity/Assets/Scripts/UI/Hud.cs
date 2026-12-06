using UnityEngine;
using ReLynestra.Player;
using ReLynestra.Core;

namespace ReLynestra.UI
{
    /// <summary>
    /// HUD：本家風。スキル枠4つ＋ULTIMATE、下にHP赤バーとSTA緑バー、
    /// 上に細いEXP青バーとレベル。視界下部に追従する。
    /// </summary>
    public class Hud : MonoBehaviour
    {
        private Transform root;
        private Transform hpFill, staFill, expFill, ultFill, chargeFill, iaidoFill;
        private TextMesh hpText, staText, levelText;
        private readonly TextMesh[] skillLabels = new TextMesh[4];
        private PlayerStatus status;

        private static Material Flat(Color c, float emission = 0f)
        {
            var m = new Material(Shader.Find("Standard"));
            m.color = c;
            if (emission > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * emission);
            }
            return m;
        }

        private GameObject Quad(string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = mat;
            DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private TextMesh Label(string text, Vector3 pos, float size, Color color)
        {
            var go = new GameObject("Label_" + text);
            go.transform.SetParent(root);
            go.transform.localPosition = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = size * 0.16f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = color;
            var font = Resources.Load<Font>("GameFont");
            if (font != null)
            {
                tm.font = font;
                go.GetComponent<Renderer>().material = font.material;
            }
            return tm;
        }

        private void Start()
        {
            status = PlayerStatus.Instance;
            root = new GameObject("HudRoot").transform;
            root.localScale = Vector3.one * 1.36f;

            var slotBg = Flat(new Color(0.05f, 0.06f, 0.10f, 1f));
            var slotEdge = Flat(new Color(0.75f, 0.78f, 0.85f), 0.4f);
            string[] skills = { "Judgement\nCuts", "Void\nSlash", "Storm\nPiercer", "ULTIMATE" };
            for (int i = 0; i < 4; i++)
            {
                float x = -0.27f + i * 0.18f;
                Quad("SlotEdge" + i, new Vector3(x, 0, 0.001f),
                    new Vector3(0.155f, 0.155f, 0.004f), slotEdge);
                Quad("Slot" + i, new Vector3(x, 0, 0),
                    new Vector3(0.145f, 0.145f, 0.004f), slotBg);
                var iconColor = i == 3
                    ? new Color(0.45f, 0.75f, 1f) : new Color(0.55f, 0.85f, 1f);
                Quad("SkillIcon" + i, new Vector3(x, 0.028f, -0.004f),
                    new Vector3(0.07f, 0.07f, 0.004f), Flat(iconColor, 1.2f));
                skillLabels[i] = Label(skills[i], new Vector3(x, -0.045f, -0.006f),
                    0.016f, Color.white);
            }
            // ULTゲージ（枠の下）
            Quad("UltBarBg", new Vector3(0.27f, -0.095f, 0),
                new Vector3(0.145f, 0.018f, 0.004f), slotBg);
            ultFill = Quad("UltBarFill", new Vector3(0.27f, -0.095f, -0.004f),
                new Vector3(0.001f, 0.014f, 0.004f),
                Flat(new Color(0.45f, 0.75f, 1f), 1.4f)).transform;

            // EXPバー（スキル枠の上、細い青）
            Quad("ExpBg", new Vector3(0, 0.105f, 0),
                new Vector3(0.72f, 0.016f, 0.004f), slotBg);
            expFill = Quad("ExpFill", new Vector3(0, 0.105f, -0.004f),
                new Vector3(0.001f, 0.012f, 0.004f),
                Flat(new Color(0.30f, 0.55f, 1f), 1.2f)).transform;
            levelText = Label("Lv 1", new Vector3(-0.42f, 0.105f, -0.006f),
                0.028f, new Color(1f, 0.85f, 0.35f));

            // 攻撃チャージバー（画面左端・縦向き。通常攻撃は短め）
            Quad("ChargeBg", new Vector3(-0.56f, 0.10f, 0),
                new Vector3(0.022f, 0.17f, 0.004f), slotBg);
            chargeFill = Quad("ChargeFill", new Vector3(-0.56f, 0.10f, -0.004f),
                new Vector3(0.016f, 0.001f, 0.004f),
                Flat(new Color(1f, 0.95f, 0.75f), 1.1f)).transform;

            // 抜刀斬りチャージバー（青、左端・縦向き・通常攻撃より長め）
            Quad("IaidoBg", new Vector3(-0.56f, -0.12f, 0),
                new Vector3(0.022f, 0.25f, 0.004f), slotBg);
            iaidoFill = Quad("IaidoFill", new Vector3(-0.56f, -0.12f, -0.004f),
                new Vector3(0.016f, 0.001f, 0.004f),
                Flat(new Color(0.35f, 0.65f, 1f), 1.3f)).transform;

            // HP赤バー（左）とSTA緑バー（右）
            Quad("HpBg", new Vector3(-0.185f, -0.135f, 0),
                new Vector3(0.35f, 0.045f, 0.004f), slotBg);
            hpFill = Quad("HpFill", new Vector3(-0.185f, -0.135f, -0.004f),
                new Vector3(0.34f, 0.036f, 0.004f),
                Flat(new Color(0.85f, 0.16f, 0.16f), 0.9f)).transform;
            hpText = Label("250 HP", new Vector3(-0.185f, -0.135f, -0.008f),
                0.026f, Color.white);

            Quad("StaBg", new Vector3(0.185f, -0.135f, 0),
                new Vector3(0.35f, 0.045f, 0.004f), slotBg);
            staFill = Quad("StaFill", new Vector3(0.185f, -0.135f, -0.004f),
                new Vector3(0.34f, 0.036f, 0.004f),
                Flat(new Color(0.20f, 0.80f, 0.30f), 0.9f)).transform;
            staText = Label("STA 100", new Vector3(0.185f, -0.135f, -0.008f),
                0.026f, Color.white);
        }

        private static void SetBarV(Transform fill, float ratio, float maxLen)
        {
            ratio = Mathf.Clamp01(ratio);
            var scale = fill.localScale;
            scale.y = Mathf.Max(0.001f, maxLen * ratio);
            fill.localScale = scale;
            var pos = fill.localPosition;
            pos.y = (fill.name.Contains("Iaido") ? -0.12f : 0.10f)
                    - maxLen * (1f - ratio) * 0.5f;
            fill.localPosition = pos;
        }

        private static void SetBar(Transform fill, float ratio, float fullWidth)
        {
            ratio = Mathf.Clamp01(ratio);
            var s = fill.localScale;
            s.x = Mathf.Max(fullWidth * ratio, 0.001f);
            fill.localScale = s;
        }

        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || root == null) return;

            // 視界下部に追従（少し遅れてついてくる）
            var targetPos = cam.transform.position
                + cam.transform.forward * 1.15f
                + cam.transform.up * -0.50f;
            if (root.position == Vector3.zero)
            {
                root.position = targetPos;
                root.rotation = Quaternion.LookRotation(
                    targetPos - cam.transform.position);
            }
            root.position = Vector3.Lerp(root.position, targetPos, Time.deltaTime * 10f);
            var look = Quaternion.LookRotation(root.position - cam.transform.position);
            root.rotation = Quaternion.Slerp(root.rotation, look, Time.deltaTime * 10f);

            if (status != null)
            {
                SetBar(hpFill, status.Hp / status.MaxHp, 0.34f);
                SetBar(staFill, status.Stamina / status.MaxStamina, 0.34f);
                hpText.text = $"{Mathf.CeilToInt(status.Hp)} HP";
                staText.text = $"STA {Mathf.CeilToInt(status.Stamina)}";
            }

            var gm = GameManager.Instance;
            if (gm != null)
            {
                levelText.text = "Lv " + gm.Save.Level;
                SetBar(expFill, gm.Save.ExpRatio, 0.71f);
            }

            // チャージ表示：通常攻撃（白）と抜刀斬り（青）を別バーで
            if (chargeFill != null)
                SetBarV(chargeFill, Combat.CombatHitSystem.ChargeRatio, 0.16f);
            if (iaidoFill != null)
            {
                var sheath = Combat.Sheath.Instance;
                float ratio = 0f;
                if (sheath != null)
                {
                    if (sheath.IsSheathed) ratio = sheath.IaidoChargeRatio;
                    else if (sheath.IaidoArmed) ratio = 1f;
                }
                SetBarV(iaidoFill, ratio, 0.24f);
            }

            var skills = Combat.KatanaSkills.Instance;
            if (skills != null)
            {
                SetBar(ultFill, skills.UltGauge / 100f, 0.14f);
                for (int i = 0; i < 4; i++)
                {
                    float cd = skills.CooldownRemaining(i);
                    skillLabels[i].color = cd > 0f
                        ? new Color(0.45f, 0.45f, 0.5f) : Color.white;
                }
            }
        }
    }
}
