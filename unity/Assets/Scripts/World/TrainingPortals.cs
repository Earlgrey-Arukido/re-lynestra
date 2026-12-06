using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using Unity.XR.CoreUtils;
using ReLynestra.Audio;

namespace ReLynestra.World
{
    /// <summary>
    /// ロビー⇔チュートリアル（練習場）の往復ポータル。
    /// チュートリアル終了後も練習場に戻れるように常設する。
    /// </summary>
    public class TrainingPortals : MonoBehaviour
    {
        public Vector3 target;
        public float radius = 1.3f;
        public bool toLobby;
        private float cooldownUntil;

        public static void Build()
        {
            Make(new Vector3(-9f, 1.6f, 55f), new Vector3(0f, 0f, -16f), false,
                "TRAINING", new Color(0.3f, 0.9f, 1f));
            Make(new Vector3(0f, 1.6f, 14.6f), new Vector3(0f, 0f, 60f), true,
                "LOBBY", new Color(1f, 0.75f, 0.3f));
        }

        private static void Make(Vector3 pos, Vector3 target, bool toLobby, string label, Color color)
        {
            var root = new GameObject(toLobby ? "PortalToLobby" : "PortalToTraining");
            root.transform.position = pos;

            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "PortalDisc";
            Object.Destroy(disc.GetComponent<Collider>());
            disc.transform.SetParent(root.transform, false);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            disc.transform.localScale = new Vector3(1.9f, 0.05f, 1.9f);
            var mat = new Material(Shader.Find("Standard"));
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 1.2f);
            mat.color = color * 0.4f;
            disc.GetComponent<Renderer>().material = mat;

            var light = root.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = 0.9f;
            light.range = 5f;

            for (int i = 0; i < 2; i++)
            {
                var textObj = new GameObject("PortalLabel");
                textObj.transform.SetParent(root.transform, false);
                textObj.transform.localPosition = new Vector3(0f, 1.35f, 0f);
                textObj.transform.localRotation = Quaternion.Euler(0f, i * 180f, 0f);
                var tm = textObj.AddComponent<TextMesh>();
                tm.text = label;
                tm.fontSize = 48;
                tm.characterSize = 0.09f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = color;
            }

            var tp = root.AddComponent<TrainingPortals>();
            tp.target = target;
            tp.toLobby = toLobby;
        }

        private void Update()
        {
            var cam = Camera.main;
            if (cam == null || Time.time < cooldownUntil) return;
            Vector3 head = cam.transform.position;
            Vector3 d = head - transform.position;
            if (Mathf.Abs(d.y) < 2.2f && new Vector2(d.x, d.z).magnitude < radius)
                Teleport(head);
        }

        private void Teleport(Vector3 head)
        {
            var origin = FindObjectOfType<XROrigin>();
            if (origin == null) return;
            var cc = origin.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            origin.MoveCameraToWorldLocation(new Vector3(target.x, head.y, target.z));
            if (cc != null) cc.enabled = true;
            AudioManager.SetLobbyBgm(toLobby);
            cooldownUntil = Time.time + 2f;
            Debug.Log($"[Portal] -> {(toLobby ? "Lobby" : "Training")}");
        }
    }
}
