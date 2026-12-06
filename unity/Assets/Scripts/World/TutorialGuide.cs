using UnityEngine;
using UnityEngine.UI;
using ReLynestra.Combat;
using ReLynestra.Enemy;

namespace ReLynestra.World
{
    /// <summary>
    /// チュートリアル案内役の妖精オルタナ（プロトタイプ準拠）：
    /// 移動→掴む→斬る→納刀→居合チャージ→抜刀斬り→ポータル、の順に案内する。
    /// </summary>
    public class TutorialGuide : MonoBehaviour
    {
        private int step;
        private float stepAt;
        private int dummyHits;
        private bool drewAfterCharge;
        private Transform fairy;
        private Text boardText;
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
            stepAt = Time.time;
            // ダミーの被弾を数える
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
            orb.transform.localScale = Vector3.one * 0.10f;
            var m = new Material(Shader.Find("Standard"));
            m.color = new Color(0.45f, 0.75f, 1f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(0.35f, 0.65f, 1f) * 1.8f);
            orb.GetComponent<Renderer>().material = m;
            Object.DestroyImmediate(orb.GetComponent<Collider>());
            foreach (var side in new[] { -1f, 1f })
            {
                var wing = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wing.name = "Wing";
                wing.transform.SetParent(fairy);
                wing.transform.localPosition = new Vector3(side * 0.14f, 0.03f, 0);
                wing.transform.localScale = new Vector3(0.16f, 0.02f, 0.09f);
                wing.transform.localRotation = Quaternion.Euler(0, 0, side * 25f);
                var wm = new Material(Shader.Find("Standard"));
                wm.color = new Color(0.8f, 0.92f, 1f);
                wing.GetComponent<Renderer>().material = wm;
                Object.DestroyImmediate(wing.GetComponent<Collider>());
            }
            var light = fairy.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.45f, 0.75f, 1f);
            light.intensity = 1.2f;
            light.range = 4f;

            // セリフ板（ワールド空間Canvas、日本語はLegacyRuntime）
            var canvasGo = new GameObject("GuideBoard");
            canvasGo.transform.SetParent(fairy);
            canvasGo.transform.localPosition = new Vector3(0, 0.30f, 0);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvasGo.transform.localScale = Vector3.one * 0.0009f;
            var panel = new GameObject("Panel");
            panel.transform.SetParent(canvasGo.transform);
            var img = panel.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0f); // 板は出さない（文字だけ）
            panel.GetComponent<RectTransform>().sizeDelta = new Vector2(460, 130);
            var textGo = new GameObject("Text");
            textGo.transform.SetParent(panel.transform);
            boardText = textGo.AddComponent<Text>();
            boardText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            boardText.fontSize = 30;
            boardText.alignment = TextAnchor.MiddleCenter;
            boardText.color = Color.white;
            var shadow = textGo.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
            shadow.effectDistance = new Vector2(2f, -2f);
            textGo.GetComponent<RectTransform>().sizeDelta = new Vector2(440, 120);
            boardText.text = Lines[0];
        }

        private void SetStep(int next)
        {
            step = next;
            stepAt = Time.time;
            if (boardText != null && next < Lines.Length)
                boardText.text = Lines[next];
        }

        private void Update()
        {
            if (finished) return;
            var cam = Camera.main;
            if (cam == null) return;

            // 妖精はプレイヤーの左前方にふわふわ追従
            Vector3 fwd = cam.transform.forward; fwd.y = 0; fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 target = cam.transform.position + fwd * 1.3f - right * 1.05f
                + Vector3.up * (0.35f + Mathf.Sin(Time.time * 2f) * 0.05f);
            fairy.position = Vector3.Lerp(fairy.position, target, Time.deltaTime * 3f);
            fairy.LookAt(cam.transform.position);

            var rig = cam.transform.root;
            float z = rig.position.z;
            switch (step)
            {
                case 0: if (z > -51f) SetStep(1); break;
                case 1: if (katana != null && katana.IsHeld) SetStep(2); break;
                case 2: if (dummyHits >= 3) { dummyHits = 0; SetStep(3); } break;
                case 3:
                    if (Sheath.Instance != null && Sheath.Instance.IsSheathed) SetStep(4);
                    break;
                case 4:
                    if (Sheath.Instance != null && Sheath.Instance.IaidoChargeRatio >= 1f)
                        SetStep(5);
                    break;
                case 5:
                    if (Sheath.Instance != null && !Sheath.Instance.IsSheathed
                        && katana != null && katana.IsHeld)
                        drewAfterCharge = true;
                    if (drewAfterCharge && dummyHits >= 1) SetStep(6);
                    break;
                case 6:
                    if (Vector3.Distance(rig.position, TutorialBuilder.PortalPosition) < 1.6f)
                    {
                        rig.position = TutorialBuilder.LobbySpawn;
                        finished = true;
                        if (boardText != null) boardText.text = "";
                        fairy.gameObject.SetActive(false);
                    }
                    break;
            }
        }
    }
}
