using UnityEngine;

namespace ReLynestra.Player
{
    /// <summary>
    /// ◯（頭）＋▼（体）の簡易アバター。頭は自分のカメラから隠し、
    /// 見下ろすと三角の体が見える。
    /// </summary>
    public class SimpleAvatar : MonoBehaviour
    {
        private Transform headBall;
        private Transform bodyCone;
        private const int SelfLayer = 30;

        private void Start()
        {
            var headMat = Flat(new Color(0.93f, 0.96f, 1.0f));
            var bodyMat = Flat(new Color(0.45f, 0.68f, 0.95f));

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "AvatarHead";
            Destroy(head.GetComponent<Collider>());
            head.layer = SelfLayer;
            head.transform.localScale = Vector3.one * 0.21f;
            head.GetComponent<Renderer>().material = headMat;
            headBall = head.transform;

            var body = new GameObject("AvatarBody");
            var mf = body.AddComponent<MeshFilter>();
            mf.sharedMesh = ConeDownMesh();
            body.AddComponent<MeshRenderer>().material = bodyMat;
            body.transform.localScale = new Vector3(0.115f, 0.40f, 0.115f);
            bodyCone = body.transform;

            // 自分の頭が視界に入らないようにカメラから除外
            var cam = Camera.main;
            if (cam != null) cam.cullingMask &= ~(1 << SelfLayer);
        }

        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            if ((cam.cullingMask & (1 << SelfLayer)) != 0)
                cam.cullingMask &= ~(1 << SelfLayer);
            Vector3 hp = cam.transform.position;
            headBall.position = hp;
            // 体は頭の真下、向きは頭の水平方向に追従
            Vector3 fwd = cam.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude > 0.001f)
                bodyCone.rotation = Quaternion.LookRotation(fwd);
            bodyCone.position = new Vector3(hp.x, hp.y - 0.20f, hp.z);
        }

        private static Material Flat(Color c)
        {
            var m = new Material(Shader.Find("Standard"));
            m.color = c;
            m.SetFloat("_Glossiness", 0.4f);
            m.SetInt("_Cull", 0); // 両面表示
            return m;
        }

        // 単位円錐（基底円が原点、頂点は真下 -Y）
        private static Mesh ConeDownMesh()
        {
            int sides = 14;
            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();
            verts.Add(new Vector3(0f, -1f, 0f));
            for (int i = 0; i < sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
            }
            verts.Add(Vector3.zero);
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                tris.Add(0); tris.Add(1 + j); tris.Add(1 + i);
                tris.Add(1 + i); tris.Add(1 + j); tris.Add(1 + sides);
            }
            var mesh = new Mesh { name = "AvatarCone" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
