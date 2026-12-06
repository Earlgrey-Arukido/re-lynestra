using UnityEngine;
using UnityEngine.XR;
using ReLynestra.Player;

namespace ReLynestra.Combat
{
    /// <summary>
    /// 鞘と居合：鞘は腰（頭の下・左側）に追従。刀を鞘に近づけて離すと納刀。
    /// 納刀中は移動速度1.2倍、3秒で居合チャージ完了（金色に光る）。
    /// 抜刀後3秒間はダメージ1.5倍。
    /// </summary>
    public class Sheath : MonoBehaviour
    {
        public static Sheath Instance { get; private set; }
        public bool IsSheathed { get; private set; }
        public bool IaidoArmed => Time.time < iaidoUntil;
        public float IaidoChargeRatio => IsSheathed
            ? Mathf.Clamp01((Time.time - sheathedSince) / 3f) : 0f;
        public float DamageMultiplier => IaidoArmed ? 1.5f : 1f;

        private Transform sheathObj;
        private Renderer bandRenderer;
        private KatanaObject katana;
        private Locomotion locomotion;
        private float sheathedSince;
        private Vector3 grabOffset;       // 鞘の位置オフセット（腰基準）
        private float grabPitch;          // 鞘の縦角度オフセット（上下の傾き）
        private bool grabbingSheath;
        private XRNode grabbingNode;
        private int gripReleaseFrames;
        private Vector3 grabStartHandPos;
        private Vector3 grabStartOffset;
        private float grabStartHandPitch;
        private float grabStartPitch;
        private float iaidoUntil = -99f;
        private bool wasHeld;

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
            DestroyImmediate(band.GetComponent<Collider>());
        }

        // 金色の帯を掴むと、その瞬間の相対位置・角度を保ったまま手に追従する
        private void UpdateSheathGrab(Vector3 forward, Vector3 right)
        {
            var cam = Camera.main;
            if (cam == null) return;
            var rig = cam.transform.parent != null ? cam.transform.parent : transform;
            var hipBase = new Vector3(cam.transform.position.x, 0.95f,
                                      cam.transform.position.z)
                          - right * 0.28f - forward * 0.05f;

            foreach (var node in new[] { XRNode.LeftHand, XRNode.RightHand })
            {
                var device = InputDevices.GetDeviceAtXRNode(node);
                if (!device.isValid) continue;
                if (!device.TryGetFeatureValue(CommonUsages.devicePosition, out var local))
                    continue;
                // グリップはアナログ値で判定（ボタン値のちらつき対策）
                float gripValue = 0f;
                if (device.TryGetFeatureValue(CommonUsages.grip, out float gv))
                    gripValue = gv;
                if (device.TryGetFeatureValue(CommonUsages.gripButton, out bool gb) && gb)
                    gripValue = 1f;
                bool grip = gripValue > 0.6f;
                var world = rig.TransformPoint(local);
                float handPitch = 0f;
                if (device.TryGetFeatureValue(CommonUsages.deviceRotation, out var rot))
                {
                    var hf = (rig.rotation * rot * Vector3.forward).normalized;
                    handPitch = Mathf.Asin(Mathf.Clamp(hf.y, -1f, 1f)) * Mathf.Rad2Deg;
                }

                if (grabbingSheath && node == grabbingNode)
                {
                    if (!grip)
                    {
                        gripReleaseFrames++;
                        if (gripReleaseFrames >= 10) grabbingSheath = false;
                        continue;
                    }
                    gripReleaseFrames = 0;
                    // 位置は手の移動量、縦角度は手の上下の傾きだけを反映（横回転は固定）
                    grabOffset = grabStartOffset + (world - grabStartHandPos);
                    grabOffset.y = Mathf.Clamp(grabOffset.y, -0.40f, 0.50f);
                    grabPitch = Mathf.Clamp(grabStartPitch +
                        (handPitch - grabStartHandPitch), -60f, 60f);
                    continue;
                }

                // 掴み開始は金帯の近く＋刀を持っていない手だけ
                if (katana != null && katana.IsHeld && node == katana.HeldNode)
                    continue;
                var bandWorld = sheathObj.TransformPoint(new Vector3(0, 0, 0.30f));
                if (grip && Vector3.Distance(world, bandWorld) < 0.30f)
                {
                    grabbingSheath = true;
                    grabbingNode = node;
                    gripReleaseFrames = 0;
                    grabStartHandPos = world;
                    grabStartOffset = grabOffset;
                    grabStartHandPitch = handPitch;
                    grabStartPitch = grabPitch;
                }
            }
        }

        private void Update()
        {
            var cam = Camera.main;
            if (cam == null || katana == null) return;

            // 鞘は腰の左側、斜めに（金帯を掴んで位置・角度を調整可能）
            var forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            var right = Vector3.Cross(Vector3.up, forward);
            var hip = new Vector3(cam.transform.position.x, 0.95f, cam.transform.position.z);
            UpdateSheathGrab(forward, right);
            sheathObj.position = hip - right * 0.28f - forward * 0.05f + grabOffset;
            sheathObj.rotation = Quaternion.LookRotation(forward) *
                                 Quaternion.Euler(grabPitch, 18f, 0);

            // 納刀中：柄の近くでグリップしたら抜刀（判定は広めに取る）
            if (IsSheathed && !katana.IsHeld)
            {
                var rig = cam.transform.parent;
                foreach (var node in new[] { XRNode.LeftHand, XRNode.RightHand })
                {
                    var device = InputDevices.GetDeviceAtXRNode(node);
                    if (!device.isValid) continue;
                    if (!device.TryGetFeatureValue(CommonUsages.devicePosition, out var lp))
                        continue;
                    if (!device.TryGetFeatureValue(CommonUsages.gripButton, out bool gb) || !gb)
                        continue;
                    var world = rig != null ? rig.TransformPoint(lp) : lp;
                    if (Vector3.Distance(world, katana.transform.position) < 0.60f)
                        katana.ForceGrab(node);
                }
            }

            bool held = katana.IsHeld;

            // 納刀判定：持った刀を鞘口に近づけて離した
            if (wasHeld && !held && !IsSheathed)
            {
                if (Vector3.Distance(katana.transform.position, sheathObj.position) < 0.45f)
                {
                    IsSheathed = true;
                    sheathedSince = Time.time;
                    if (locomotion != null) locomotion.moveSpeed = 2.6f * 1.2f;
                    Debug.Log("[Sheath] sheathed");
                }
            }

            // 抜刀判定：納刀中に掴んだ
            if (IsSheathed && held && !wasHeld)
            {
                IsSheathed = false;
                if (locomotion != null) locomotion.moveSpeed = 2.6f;
                if (Time.time - sheathedSince >= 3f)
                {
                    iaidoUntil = Time.time + 1.4f;
                    Debug.Log("[Sheath] iaido armed");
                }
            }

            if (IsSheathed)
            {
                // 刀を鞘に固定：柄（持ち手）が鞘口に来るよう口元に配置し、
                // 刃は鞘の中方向（180度反転）
                katana.transform.position =
                    sheathObj.TransformPoint(new Vector3(0, 0, 0.40f));
                katana.transform.rotation = sheathObj.rotation *
                    Quaternion.Euler(0, 180f, 0);
                // 居合チャージは青色（通常攻撃チャージと色で区別）
                float charge = Mathf.Clamp01((Time.time - sheathedSince) / 3f);
                var mat = bandRenderer.material;
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor",
                    new Color(0.30f, 0.60f, 1f) * (0.3f + charge * 1.7f));
            }

            wasHeld = held;
        }
    }
}
