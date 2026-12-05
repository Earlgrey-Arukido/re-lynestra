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

        private void Start()
        {
            katana = FindObjectOfType<KatanaObject>();
            status = GetComponent<PlayerStatus>();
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
