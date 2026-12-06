using UnityEngine;
using UnityEngine.XR;
using ReLynestra.Combat;

namespace ReLynestra.Player
{
    /// <summary>
    /// ガード入力：刀を持った手と反対の手を刃の近くに添えるとガード開始。
    /// スタミナ消費とパリィ判定は PlayerStatus 側。
    /// </summary>
    public class GuardInput : MonoBehaviour
    {
        private KatanaObject katana;
        private PlayerStatus status;
        private GameObject shield;
        private Renderer shieldRend;
        private float flashUntil;

        private void Start()
        {
            katana = FindObjectOfType<KatanaObject>();
            status = GetComponent<PlayerStatus>();
            if (status != null) status.OnGuardBlocked += OnBlocked;
            BuildShield();
        }

        // ガード中の盾（半透明の円盤）
        private void BuildShield()
        {
            shield = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shield.name = "GuardShield";
            Object.DestroyImmediate(shield.GetComponent<Collider>());
            shield.transform.localScale = new Vector3(0.95f, 1.15f, 0.10f);
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = new Color(0.55f, 0.85f, 1f, 0.35f);
            shieldRend = shield.GetComponent<Renderer>();
            shieldRend.material = mat;
            shield.SetActive(false);
        }

        private Vector3 BladeMid()
        {
            var tip = katana.transform.Find("Tip");
            return tip == null ? katana.transform.position
                : (katana.transform.position + tip.position) * 0.5f;
        }

        private void OnBlocked(bool parried)
        {
            var pos = BladeMid();
            if (parried)
            {
                Audio.AudioManager.PlayParry();
                flashUntil = Time.time + 0.25f;
                Effects.SlashEffects.SpawnSparks(pos,
                    new Color(1f, 0.85f, 0.35f), 16);
                Effects.SlashEffects.SpawnExpandingRing(
                    pos - Vector3.up * 1f, new Color(1f, 0.8f, 0.3f), 0.8f, 0.3f);
            }
            else
            {
                Audio.AudioManager.PlayGuard();
                flashUntil = Time.time + 0.12f;
                Effects.SlashEffects.SpawnSparks(pos, Color.white, 8);
            }
        }

        private void LateUpdate()
        {
            if (shield == null || katana == null || status == null) return;
            bool show = status.IsGuarding && katana.IsHeld;
            shield.SetActive(show);
            if (!show) return;
            var cam = Camera.main;
            Vector3 fwd = cam != null
                ? Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up)
                : Vector3.forward;
            shield.transform.position = BladeMid() + fwd * 0.12f;
            shield.transform.rotation = Quaternion.LookRotation(fwd);
            bool flash = Time.time < flashUntil;
            float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.03f;
            shield.transform.localScale =
                new Vector3(0.95f, 1.15f, 0.10f) * pulse * (flash ? 1.15f : 1f);
            var c = shieldRend.material.color;
            c.a = flash ? 0.75f : 0.35f;
            shieldRend.material.color = c;
        }

        private bool HandNearBlade(XRNode node)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            if (!device.isValid) return false;
            if (!device.TryGetFeatureValue(CommonUsages.devicePosition, out var local))
                return false;
            var world = transform.TransformPoint(local);
            var tip = katana.transform.Find("Tip");
            if (tip == null) return false;
            // 刃の線分への距離
            Vector3 a = katana.transform.position, b = tip.position;
            Vector3 ab = b - a;
            float t = ab.sqrMagnitude > 0.0001f
                ? Mathf.Clamp01(Vector3.Dot(world - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector3.Distance(world, a + ab * t) < 0.28f;
        }

        private void Update()
        {
            if (katana == null || status == null) return;
            bool wantGuard = katana.IsHeld &&
                (HandNearBlade(XRNode.LeftHand) || HandNearBlade(XRNode.RightHand));
            // 刀を持つ手自体は常に刃の近くにあるので、反対の手だけを見る
            if (katana.IsHeld)
            {
                var heldNode = katana.HeldNode;
                var other = heldNode == XRNode.RightHand ? XRNode.LeftHand : XRNode.RightHand;
                wantGuard = HandNearBlade(other);
            }

            if (wantGuard && !status.IsGuarding) status.TryStartGuard();
            else if (!wantGuard && status.IsGuarding) status.EndGuard();
        }
    }
}
