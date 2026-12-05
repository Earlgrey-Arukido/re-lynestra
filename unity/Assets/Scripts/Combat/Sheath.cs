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
        public float DamageMultiplier => IaidoArmed ? 1.5f : 1f;

        private Transform sheathObj;
        private Renderer bandRenderer;
        private KatanaObject katana;
        private Locomotion locomotion;
        private float sheathedSince;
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

        private void Update()
        {
            var cam = Camera.main;
            if (cam == null || katana == null) return;

            // 鞘は腰の左側、斜めに
            var forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            var right = Vector3.Cross(Vector3.up, forward);
            var hip = new Vector3(cam.transform.position.x, 0.95f, cam.transform.position.z);
            sheathObj.position = hip - right * 0.28f - forward * 0.05f;
            sheathObj.rotation = Quaternion.LookRotation(forward) *
                                 Quaternion.Euler(0, 18f, 0);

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
                    iaidoUntil = Time.time + 3f;
                    Debug.Log("[Sheath] iaido armed");
                }
            }

            if (IsSheathed)
            {
                // 刀を鞘に固定
                katana.transform.position = sheathObj.position;
                katana.transform.rotation = sheathObj.rotation;
                // チャージ完了で金帯が光る
                bool charged = Time.time - sheathedSince >= 3f;
                var mat = bandRenderer.material;
                if (charged)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", new Color(1f, 0.8f, 0.3f) * 1.8f);
                }
                else
                {
                    mat.DisableKeyword("_EMISSION");
                }
            }

            wasHeld = held;
        }
    }
}
