using UnityEngine;
using UnityEngine.XR;
using ReLynestra.Player;

namespace ReLynestra.Combat
{
    /// <summary>
    /// 鞘と居合（プロトタイプと同じ方式）：
    /// 鞘は体基準のローカル位置・回転で保持され、腰に追従する。
    /// 金色の帯をグリップ（押した瞬間）で掴むと、掴んだ瞬間の相対位置・角度のまま
    /// 手に完全追従し、離した場所が体基準で保存される。
    /// 納刀中は移動速度1.2倍、3秒で居合チャージ（帯が青く光る）。
    /// 抜刀後1.4秒以内の攻撃はダメージ1.5倍。
    /// </summary>
    public class Sheath : MonoBehaviour
    {
        public static Sheath Instance { get; private set; }
        public bool IsSheathed { get; private set; }
        public bool IaidoArmed => Time.time < iaidoUntil;
        public float IaidoChargeRatio => IsSheathed
            ? Mathf.Clamp01((Time.time - sheathedSince) / 3f) : 0f;
        public float DamageMultiplier => IaidoArmed ? 1.5f : 1f;
        public int IaidoHitCount { get; private set; }
        public void NotifyIaidoHit() => IaidoHitCount++;
        public Vector3 BandPosition => bandObj != null
            ? bandObj.position : transform.position;

        private Transform sheathObj;
        private Transform bandObj;
        private Renderer bandRenderer;
        private KatanaObject katana;
        private Locomotion locomotion;
        private float sheathedSince;
        private float iaidoUntil = -99f;
        private bool wasHeld;
        private bool chargeSoundPlayed;

        // 体基準の鞘の置き場所（右, 上, 前）と回転
        private Vector3 sheathLocalPos = new Vector3(-0.28f, -0.02f, 0.02f);
        private Quaternion sheathLocalRot = Quaternion.Euler(0, 18f, 0);
        private XRNode? sheathGrabHand;
        private Quaternion grabOffsetRot = Quaternion.identity;
        private Vector3 grabOffsetPos;
        private readonly bool[] gripWas = new bool[2];

        private void Awake() => Instance = this;

        private void Start()
        {
            katana = FindObjectOfType<KatanaObject>();
            locomotion = FindObjectOfType<Locomotion>();
            BuildSheath();
        }

        private void BuildSheath()
        {
            sheathObj = new GameObject("Sheath").transform;
            Material Flat(Color c)
            {
                var m = new Material(Shader.Find("Standard"));
                m.color = c;
                return m;
            }
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "SheathBody";
            body.transform.SetParent(sheathObj);
            body.transform.localScale = new Vector3(0.055f, 0.42f, 0.055f);
            body.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            body.GetComponent<Renderer>().material = Flat(new Color(0.10f, 0.10f, 0.14f));
            DestroyImmediate(body.GetComponent<Collider>());

            var band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            band.name = "GoldBand";
            band.transform.SetParent(sheathObj);
            band.transform.localPosition = new Vector3(0, 0, 0.30f);
            band.transform.localScale = new Vector3(0.065f, 0.05f, 0.065f);
            band.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            var gold = Flat(new Color(0.85f, 0.66f, 0.25f));
            gold.SetFloat("_Metallic", 0.8f);
            band.GetComponent<Renderer>().material = gold;
            bandRenderer = band.GetComponent<Renderer>();
            bandObj = band.transform;
            DestroyImmediate(band.GetComponent<Collider>());
        }

        private Vector3 SheathMouth => sheathObj != null
            ? sheathObj.position + sheathObj.forward * 0.42f
            : transform.position;

        private bool TryGetHandPose(XRNode node, out Vector3 position, out Quaternion rotation)
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;
            var device = InputDevices.GetDeviceAtXRNode(node);
            if (!device.isValid) return false;
            if (!device.TryGetFeatureValue(CommonUsages.devicePosition, out var localPos))
                return false;
            device.TryGetFeatureValue(CommonUsages.deviceRotation, out var localRot);
            var origin = FindObjectOfType<Unity.XR.CoreUtils.XROrigin>();
            if (origin == null) return false;
            position = origin.transform.TransformPoint(localPos);
            rotation = origin.transform.rotation * localRot;
            return true;
        }

        private void Update()
        {
            var cam = Camera.main;
            if (cam == null || katana == null || sheathObj == null) return;

            Vector3 forward = cam.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            Vector3 head = cam.transform.position;
            Vector3 waist = new Vector3(head.x, head.y - 0.55f, head.z);
            float camYaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            var yawQuat = Quaternion.Euler(0f, camYaw, 0f);

            // 金色の帯を掴んで鞘を動かす（プロトタイプ方式）
            var nodes = new[] { XRNode.LeftHand, XRNode.RightHand };
            for (int i = 0; i < 2; i++)
            {
                var device = InputDevices.GetDeviceAtXRNode(nodes[i]);
                bool grip = device.isValid
                    && device.TryGetFeatureValue(CommonUsages.gripButton, out bool g) && g;
                bool gripDown = grip && !gripWas[i];
                gripWas[i] = grip;

                if (sheathGrabHand == null && gripDown
                    && !(katana.IsHeld && katana.HeldNode == nodes[i])
                    && TryGetHandPose(nodes[i], out Vector3 handPos, out Quaternion handRot)
                    && Vector3.Distance(handPos, bandObj.position) <= 0.28f
                    && Vector3.Distance(handPos, katana.transform.position) > 0.25f)
                {
                    sheathGrabHand = nodes[i];
                    grabOffsetRot = Quaternion.Inverse(handRot) * sheathObj.rotation;
                    grabOffsetPos = Quaternion.Inverse(handRot) * (sheathObj.position - handPos);
                }
                if (sheathGrabHand == nodes[i] && !grip)
                {
                    Vector3 rel = sheathObj.position - waist;
                    sheathLocalPos = new Vector3(
                        Vector3.Dot(rel, right), rel.y, Vector3.Dot(rel, forward));
                    sheathLocalRot = Quaternion.Inverse(yawQuat) * sheathObj.rotation;
                    sheathGrabHand = null;
                }
            }

            if (sheathGrabHand != null && katana.IsHeld
                && katana.HeldNode == sheathGrabHand.Value)
            {
                Vector3 rel0 = sheathObj.position - waist;
                sheathLocalPos = new Vector3(
                    Vector3.Dot(rel0, right), rel0.y, Vector3.Dot(rel0, forward));
                sheathLocalRot = Quaternion.Inverse(yawQuat) * sheathObj.rotation;
                sheathGrabHand = null;
            }

            if (sheathGrabHand != null
                && TryGetHandPose(sheathGrabHand.Value, out Vector3 grabPos, out Quaternion grabRot))
            {
                sheathObj.position = grabPos + grabRot * grabOffsetPos;
                sheathObj.rotation = grabRot * grabOffsetRot;
            }
            else
            {
                sheathObj.position = waist
                    + right * sheathLocalPos.x
                    + Vector3.up * sheathLocalPos.y
                    + forward * sheathLocalPos.z;
                sheathObj.rotation = yawQuat * sheathLocalRot;
            }

            bool held = katana.IsHeld;

            // 納刀判定：鞘口の近くで刀を離した
            if (wasHeld && !held && !IsSheathed)
            {
                if (Vector3.Distance(katana.transform.position, SheathMouth) <= 0.6f)
                {
                    IsSheathed = true;
                    chargeSoundPlayed = false;
                    sheathedSince = Time.time;
                    if (locomotion != null) locomotion.moveSpeed = 2.6f * 1.2f;
                }
            }

            // 抜刀判定：納刀中に掴んだ
            if (IsSheathed && held && !wasHeld)
            {
                IsSheathed = false;
                katana.SetBladeVisible(true);
                if (locomotion != null) locomotion.moveSpeed = 2.6f;
                if (Time.time - sheathedSince >= 3f)
                    iaidoUntil = Time.time + 1.4f;
            }

            if (!IsSheathed && bandRenderer != null)
            {
                var mat0 = bandRenderer.material;
                mat0.EnableKeyword("_EMISSION");
                mat0.SetColor("_EmissionColor", new Color(0.30f, 0.22f, 0.05f) * 0.4f);
            }

            if (IsSheathed)
            {
                // 柄は鞘口のすぐ外、刃は鞘と完全に同軸（貫通・隙間防止に刃は非表示）
                katana.transform.position = SheathMouth + sheathObj.forward * 0.06f;
                katana.transform.rotation = sheathObj.rotation *
                    Quaternion.Euler(0, 180f, 0);
                katana.SetBladeVisible(false);
                if (IaidoChargeRatio >= 1f && !chargeSoundPlayed)
                {
                    chargeSoundPlayed = true;
                    Audio.AudioManager.PlayCharge();
                }
                // 居合チャージは青色で表示
                float charge = IaidoChargeRatio;
                var mat = bandRenderer.material;
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor",
                    new Color(0.30f, 0.60f, 1f) * (0.3f + charge * 1.7f));
            }

            wasHeld = held;
        }
    }
}
