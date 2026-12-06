using UnityEngine;
using UnityEngine.UI;
using ReLynestra.Combat;
using ReLynestra.Enemy;

namespace ReLynestra.World
{
    /// <summary>
    /// チュートリアル案内役の妖精オルタナ（プロトタイプ流用）：
    /// 妖精は小さな光球＋羽根。セリフは視界下部に出て3秒で消える。
    /// 手順：移動→掴む→斬る→納刀→居合チャージ→抜刀斬り→ポータル。
    /// </summary>
    public class TutorialGuide : MonoBehaviour
    {
        private int step;
        private int dummyHits;
        private bool drewAfterCharge;
        private Transform fairy;
        private Canvas dialogueCanvas;
        private Text dialogueText;
        private float hideTimer;
        private KatanaObject katana;
        private bool finished;

        private static readonly string[] Lines =
        {
            "おはよう！あたしオルタナ。\nまずは前の光の輪まで歩いてみて（左スティック）",
            "刀が浮いてるでしょ？\n近づけてグリップを握ると掴めるよ",
            "やった！じゃあダミーを3回斬ってみて。\nしっかり大きく振るのがコツ",
            "次は納刀。刀を腰の鞘に近づけて\nグリップを離してみて",
            "納刀できた！そのまま3秒待つと\n居合チャージが溜まるよ（鞘が青く光る）",
            "チャージ完了！刀を掴んで抜刀して、\n1.4秒以内にダミーを斬ると抜刀斬り！",
            "バッチリ！あとは北のポータルに入ればロビーだよ。\nロビーで待ってるね",
        };

        private void Start()
        {
            katana = FindObjectOfType<KatanaObject>();
            BuildFairy();
            BuildDialogue();
            SetLine(0);
            foreach (var e in FindObjectsOfType<EnemyBase>())
            {
                if (e.DisplayName == "訓練ダミー")
                    e.OnDamaged += _ => dummyHits++;
            }
        }

        private void BuildFairy()
        {
            fairy = new GameObject("GuideFairy").transform;
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "Orb";
            orb.transform.SetParent(fairy);
            orb.transform.localScale = Vector3.one * 0.09f;
            var mat = new Material(Shader.Find("Standard"));
            mat.color = new Color(0.75f, 0.9f, 1f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.5f, 0.75f, 1f) * 1.6f);
            orb.GetComponent<Renderer>().material = mat;
            Object.DestroyImmediate(orb.GetComponent<Collider>());
            foreach (var side in new[] { -1f, 1f })
            {
                var wing = GameObject.CreatePrimitive(PrimitiveType.Quad);
                wing.name = "Wing";
                wing.transform.SetParent(fairy);
                wing.transform.localPosition = new Vector3(side * 0.09f, 0.02f, 0);
                wing.transform.localScale = new Vector3(0.14f, 0.06f, 1f);
                wing.transform.localRotation = Quaternion.Euler(0, 0, side * 20f);
                var wm = new Material(Shader.Find("Sprites/Default"));
                wm.color = new Color(0.8f, 0.92f, 1f, 0.45f);
                wing.GetComponent<Renderer>().material = wm;
                Object.DestroyImmediate(wing.GetComponent<Collider>());
            }
            var light = fairy.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.6f, 0.8f, 1f);
            light.intensity = 0.9f;
            light.range = 3.5f;
        }

        private void BuildDialogue()
        {
            var go = new GameObject("NaviDialogue");
            dialogueCanvas = go.AddComponent<Canvas>();
            dialogueCanvas.renderMode = RenderMode.WorldSpace;
            go.transform.localScale = Vector3.one * 0.0016f;
            var bg = new GameObject("Bg");
            bg.transform.SetParent(go.transform);
            var bgImage = bg.AddComponent<Image>();
            bgImage.color = new Color(0.02f, 0.04f, 0.1f, 0.72f);
            bg.GetComponent<RectTransform>().sizeDelta = new Vector2(430, 96);
            var textGo = new GameObject("Text");
            textGo.transform.SetParent(bg.transform);
            dialogueText = textGo.AddComponent<Text>();
            dialogueText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            dialogueText.fontSize = 27;
            dialogueText.alignment = TextAnchor.MiddleLeft;
            dialogueText.color = new Color(0.92f, 0.97f, 1f);
            dialogueText.horizontalOverflow = HorizontalWrapMode.Wrap;
            dialogueText.verticalOverflow = VerticalWrapMode.Truncate;
            textGo.GetComponent<RectTransform>().sizeDelta = new Vector2(410, 88);
        }

        private void SetLine(int index)
        {
            step = index;
            if (dialogueText != null && index < Lines.Length)
                dialogueText.text = Lines[index];
            if (dialogueCanvas != null) dialogueCanvas.enabled = true;
            hideTimer = 3f;
        }

        private void Update()
        {
            if (finished) return;
            var cam = Camera.main;
            if (cam == null) return;
            var camT = cam.transform;

            // 妖精は左前方にふわふわ追従
            Vector3 fwd = camT.forward; fwd.y = 0; fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 target = camT.position + fwd * 1.0f - right * 0.62f
                + Vector3.up * (0.12f + Mathf.Sin(Time.time * 2f) * 0.04f);
            fairy.position = Vector3.Lerp(fairy.position, target, Time.deltaTime * 3f);
            fairy.LookAt(camT.position);

            // セリフは視界下部に追従し、3秒で消える（プロトタイプ方式）
            if (dialogueCanvas != null)
            {
                dialogueCanvas.transform.position =
                    camT.position + camT.forward * 1.15f + camT.up * -0.32f;
                dialogueCanvas.transform.rotation = camT.rotation;
                if (hideTimer > 0f)
                {
                    hideTimer -= Time.deltaTime;
                    if (hideTimer <= 0f) dialogueCanvas.enabled = false;
                }
            }

            var rig = camT.root;
            float z = rig.position.z;
            switch (step)
            {
                case 0: if (z > -51f) SetLine(1); break;
                case 1: if (katana != null && katana.IsHeld) SetLine(2); break;
                case 2: if (dummyHits >= 3) { dummyHits = 0; SetLine(3); } break;
                case 3:
                    if (Sheath.Instance != null && Sheath.Instance.IsSheathed) SetLine(4);
                    break;
                case 4:
                    if (Sheath.Instance != null && Sheath.Instance.IaidoChargeRatio >= 1f)
                        SetLine(5);
                    break;
                case 5:
                    if (Sheath.Instance != null && !Sheath.Instance.IsSheathed
                        && katana != null && katana.IsHeld)
                        drewAfterCharge = true;
                    if (drewAfterCharge && dummyHits >= 1) SetLine(6);
                    break;
                case 6:
                    if (Vector3.Distance(rig.position, TutorialBuilder.PortalPosition) < 1.6f)
                    {
                        rig.position = TutorialBuilder.LobbySpawn;
                        finished = true;
                        if (dialogueCanvas != null) dialogueCanvas.enabled = false;
                        fairy.gameObject.SetActive(false);
                    }
                    break;
            }
        }
    }
}
