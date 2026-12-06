using UnityEngine;
using UnityEngine.XR;

namespace ReLynestra.Player
{
    /// <summary>
    /// VR移動：左トラックパッドで頭向き基準の移動、右トラックパッドでスムースターン。
    /// XR Origin に付ける。CharacterController で壁にぶつかる。
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class Locomotion : MonoBehaviour
    {
        public float moveSpeed = 2.6f;
        public float turnSpeed = 90f;   // 度/秒
        public bool snapTurn;           // チュートリアルの選択で切替
        private float snapCooldown;
        public float deadzone = 0.15f;

        private CharacterController controller;
        private Transform head;
        private float verticalVelocity;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            var cam = GetComponentInChildren<Camera>();
            if (cam != null) head = cam.transform;
        }

        private static bool TryAxis(XRNode node, out Vector2 axis)
        {
            axis = Vector2.zero;
            var device = InputDevices.GetDeviceAtXRNode(node);
            return device.isValid &&
                   device.TryGetFeatureValue(CommonUsages.primary2DAxis, out axis);
        }

        private void Update()
        {
            if (head == null) return;

            // 左手：移動（頭の向き基準、水平面）
            if (TryAxis(XRNode.LeftHand, out var move) && move.magnitude > deadzone)
            {
                var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
                var right = Vector3.ProjectOnPlane(head.right, Vector3.up).normalized;
                var dir = (forward * move.y + right * move.x);
                if (dir.sqrMagnitude > 1f) dir.Normalize();
                controller.Move(dir * moveSpeed * Time.deltaTime);
            }

            // 右手：ターン（頭の真下を軸に回す）。snapTurn時は30度ステップ
            snapCooldown -= Time.deltaTime;
            if (TryAxis(XRNode.RightHand, out var turn) && Mathf.Abs(turn.x) > deadzone)
            {
                var pivot = new Vector3(head.position.x, transform.position.y, head.position.z);
                if (snapTurn)
                {
                    if (snapCooldown <= 0f)
                    {
                        transform.RotateAround(pivot, Vector3.up,
                            Mathf.Sign(turn.x) * 30f);
                        snapCooldown = 0.28f;
                    }
                }
                else
                {
                    transform.RotateAround(pivot, Vector3.up, turn.x * turnSpeed * Time.deltaTime);
                }
            }

            // 重力と床追従
            if (controller.isGrounded) verticalVelocity = -0.5f;
            else verticalVelocity -= 9.8f * Time.deltaTime;
            controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
            if (transform.position.y < 0f)
            {
                var p = transform.position;
                p.y = 0f;
                transform.position = p;
                verticalVelocity = 0f;
            }

            // カプセルを頭のXZに合わせる（壁抜け防止）
            var center = transform.InverseTransformPoint(head.position);
            controller.center = new Vector3(center.x, 0.85f, center.z);
        }
    }
}
