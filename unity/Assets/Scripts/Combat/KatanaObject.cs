using UnityEngine;
using UnityEngine.XR;

namespace ReLynestra.Combat
{
    /// <summary>
    /// 刀オブジェクト：グリップで掴む。掴んだら手の姿勢に追従し、
    /// 刃の向きは真っ直ぐ固定（自由なのは持つ角度だけ）。
    /// 振り速度を測って斬撃判定の土台にする。
    /// </summary>
    public class KatanaObject : MonoBehaviour
    {
        public float grabDistance = 0.35f;
        public float minSwingSpeed = 2.5f;

        private Transform heldBy;          // 掴んでいる手（null=置いてある）
        private Vector3 lastTipPos;
        private Vector3 lastTipWorld;
        private float swingCooldown;

        public bool IsHeld => heldBy != null;
        public XRNode HeldNode { get; private set; } = XRNode.RightHand;
        public float TipSpeed { get; private set; }

        private Transform Tip => transform.Find("Tip");

        public static GameObject Build(Vector3 position, Quaternion rotation = default)
        {
            var root = new GameObject("Katana");
            root.transform.position = position;
            root.transform.rotation = rotation == default
                ? Quaternion.identity : rotation;

            Material Flat(Color c)
            {
                var m = new Material(Shader.Find("Standard"));
                m.color = c;
                return m;
            }

            GameObject Part(string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
            {
                var go = GameObject.CreatePrimitive(type);
                go.name = name;
                go.transform.SetParent(root.transform);
                go.transform.localPosition = pos;
                go.transform.localScale = scale;
                go.GetComponent<Renderer>().material = mat;
                Object.DestroyImmediate(go.GetComponent<Collider>());
                return go;
            }

            var steel = Flat(new Color(0.78f, 0.82f, 0.88f));
            steel.SetFloat("_Metallic", 0.85f);
            steel.SetFloat("_Glossiness", 0.8f);
            var dark = Flat(new Color(0.10f, 0.10f, 0.13f));
            var gold = Flat(new Color(0.85f, 0.66f, 0.25f));
            gold.SetFloat("_Metallic", 0.7f);

            // 柄（原点が握り中心）、鍔、刃は+Z方向へ真っ直ぐ
            Part("Grip", PrimitiveType.Cylinder, new Vector3(0, 0, -0.10f),
                new Vector3(0.035f, 0.14f, 0.035f), dark)
                .transform.localRotation = Quaternion.Euler(90f, 0, 0);
            Part("Guard", PrimitiveType.Cylinder, new Vector3(0, 0, 0.05f),
                new Vector3(0.11f, 0.012f, 0.11f), gold)
                .transform.localRotation = Quaternion.Euler(90f, 0, 0);
            Part("Blade", PrimitiveType.Cube, new Vector3(0, 0, 0.42f),
                new Vector3(0.008f, 0.045f, 0.72f), steel);
            Part("Edge", PrimitiveType.Cube, new Vector3(0, -0.026f, 0.42f),
                new Vector3(0.004f, 0.008f, 0.72f), Flat(new Color(0.95f, 0.97f, 1f)));
            var tip = new GameObject("Tip");
            tip.transform.SetParent(root.transform);
            tip.transform.localPosition = new Vector3(0, 0, 0.80f);

            root.AddComponent<KatanaObject>();
            return root;
        }

        private static bool GripPressed(XRNode node)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            return device.isValid &&
                   device.TryGetFeatureValue(CommonUsages.gripButton, out bool pressed) && pressed;
        }

        private void Update()
        {
            swingCooldown -= Time.deltaTime;

            if (heldBy == null)
            {
                // 近くの手でグリップ → 掴む
                foreach (var node in new[] { XRNode.RightHand, XRNode.LeftHand })
                {
                    var device = InputDevices.GetDeviceAtXRNode(node);
                    if (!device.isValid) continue;
                    if (!device.TryGetFeatureValue(CommonUsages.devicePosition, out var pos)) continue;
                    // デバイス座標はXR Origin基準。親（シーン直下）前提で近似比較
                    var origin = FindObjectOfType<Unity.XR.CoreUtils.XROrigin>();
                    var worldPos = origin != null
                        ? origin.transform.TransformPoint(pos) : pos;
                    bool nearBand = Sheath.Instance != null
                        && Vector3.Distance(worldPos, Sheath.Instance.BandPosition) <= 0.28f;
                    if (!nearBand
                        && Vector3.Distance(worldPos, transform.position) < grabDistance &&
                        GripPressed(node))
                    {
                        heldBy = FindHandTransform(node);
                        if (heldBy != null)
                        {
                            HeldNode = node;
                            break;
                        }
                    }
                }
            }
            else
            {
                // 手に追従。刃は手の前方へ真っ直ぐ
                transform.position = heldBy.position;
                transform.rotation = heldBy.rotation;

                var node = heldBy.name.Contains("Left") ? XRNode.LeftHand : XRNode.RightHand;
                if (!GripPressed(node)) heldBy = null;
            }

            // 刃先速度：XR Origin基準の相対速度で測る
            // （歩行や旋回で体ごと動いた分は「振り」に数えない）
            if (Tip != null)
            {
                var origin = FindObjectOfType<Unity.XR.CoreUtils.XROrigin>();
                Vector3 tipNow = origin != null
                    ? origin.transform.InverseTransformPoint(Tip.position)
                    : Tip.position;
                TipSpeed = Vector3.Distance(tipNow, lastTipPos) / Mathf.Max(Time.deltaTime, 0.001f);
                lastTipPos = tipNow;
                lastTipWorld = Tip.position;
                if (IsHeld && TipSpeed > minSwingSpeed && swingCooldown <= 0f)
                {
                    swingCooldown = 0.35f;
                    Audio.AudioManager.PlaySwing();
                    bool iaido = Sheath.Instance != null && Sheath.Instance.IaidoArmed;
                    if (iaido)
                    {
                        // 抜刀斬りだけ大きめの水色の弧（本家で未確認のため独自演出）
                        var mid = transform.position + transform.forward * 0.45f;
                        Effects.SlashEffects.SpawnSlash(mid,
                            Tip.position - lastTipWorld,
                            new Color(0.55f, 0.8f, 1f, 0.9f), 1.5f);
                        Audio.AudioManager.PlayIaido();
                    }
                }
            }
        }

        /// <summary>納刀中は刃を隠す（鞘と軸がずれても貫通して見えない）</summary>
        public void SetBladeVisible(bool visible)
        {
            foreach (var partName in new[] { "Blade", "Edge" })
            {
                var part = transform.Find(partName);
                if (part != null && part.TryGetComponent<Renderer>(out var r))
                    r.enabled = visible;
            }
        }

        /// <summary>鞘側から抜刀させるための強制掴み</summary>
        public bool ForceGrab(XRNode node)
        {
            var hand = FindHandTransform(node);
            if (hand == null) return false;
            heldBy = hand;
            HeldNode = node;
            return true;
        }

        private static Transform FindHandTransform(XRNode node)
        {
            var origin = FindObjectOfType<Unity.XR.CoreUtils.XROrigin>();
            if (origin == null) return null;
            string keyword = node == XRNode.LeftHand ? "Left" : "Right";
            foreach (var t in origin.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.Contains(keyword) && t.name.Contains("Controller"))
                    return t;
            }
            return null;
        }
    }
}
