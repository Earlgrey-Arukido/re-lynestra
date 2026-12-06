using UnityEngine;

namespace ReLynestra.World
{
    /// <summary>
    /// チュートリアルエリア（ロビーの南、z=-58〜-32）：
    /// 石の部屋、前に進むとポータル、ポータルの先はロビー。
    /// </summary>
    public static class TutorialBuilder
    {
        public static Vector3 PortalPosition => new Vector3(0f, 0f, -34f);
        public static Vector3 LobbySpawn => new Vector3(0f, 0f, 52f);

        private static Material stone, stoneDark, floorMat, woodMat, glowCyan;

        private static Material Mat(Color c, float emission = 0f)
        {
            var m = new Material(Shader.Find("Standard"));
            m.color = c;
            if (emission > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * emission);
            }
            return m;
        }

        private static GameObject Box(Transform parent, string name, Vector3 pos,
            Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = mat;
            return go;
        }

        public static void Build()
        {
            var root = new GameObject("Tutorial").transform;
            stone = Mat(new Color(0.55f, 0.45f, 0.34f));
            stoneDark = Mat(new Color(0.38f, 0.30f, 0.22f));
            floorMat = Mat(new Color(0.48f, 0.38f, 0.27f));
            woodMat = Mat(new Color(0.35f, 0.22f, 0.12f));
            glowCyan = Mat(new Color(0.4f, 0.9f, 1f), 2.2f);

            // 床（x -7〜7、z -60〜-30）
            Box(root, "Floor", new Vector3(0, -0.1f, -45f),
                new Vector3(14f, 0.2f, 30f), floorMat);
            // 壁
            Box(root, "WallW", new Vector3(-7f, 2.5f, -45f),
                new Vector3(0.6f, 5f, 30f), stone);
            Box(root, "WallE", new Vector3(7f, 2.5f, -45f),
                new Vector3(0.6f, 5f, 30f), stone);
            Box(root, "WallS", new Vector3(0, 2.5f, -60f),
                new Vector3(14f, 5f, 0.6f), stone);
            Box(root, "WallN_L", new Vector3(-4.5f, 2.5f, -30f),
                new Vector3(5f, 5f, 0.6f), stone);
            Box(root, "WallN_R", new Vector3(4.5f, 2.5f, -30f),
                new Vector3(5f, 5f, 0.6f), stone);
            Box(root, "WallN_Top", new Vector3(0, 4.4f, -30f),
                new Vector3(4f, 1.2f, 0.6f), stone);
            // 天井
            Box(root, "Ceiling", new Vector3(0, 5.1f, -45f),
                new Vector3(14f, 0.3f, 30f), stoneDark);
            // 柱
            foreach (var z in new[] { -38f, -46f, -54f })
            {
                Box(root, "PillarW", new Vector3(-6.2f, 2.5f, z),
                    new Vector3(1f, 5f, 1f), stoneDark);
                Box(root, "PillarE", new Vector3(6.2f, 2.5f, z),
                    new Vector3(1f, 5f, 1f), stoneDark);
            }
            // 松明（光源は代表2つ）
            foreach (var (x, z, light) in new[]
                     { (-6.4f, -42f, true), (6.4f, -50f, true),
                       (-6.4f, -54f, false), (6.4f, -38f, false) })
            {
                var flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                flame.name = "TorchFlame";
                flame.transform.SetParent(root);
                flame.transform.position = new Vector3(x, 3.1f, z);
                flame.transform.localScale = Vector3.one * 0.22f;
                flame.GetComponent<Renderer>().material =
                    Mat(new Color(1f, 0.55f, 0.15f), 2.5f);
                Object.DestroyImmediate(flame.GetComponent<Collider>());
                if (light)
                {
                    var li = flame.AddComponent<Light>();
                    li.type = LightType.Point;
                    li.color = new Color(1f, 0.6f, 0.25f);
                    li.intensity = 1.6f;
                    li.range = 9f;
                }
            }
            // 移動マーカー（光の輪）
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = "MoveMarker";
            marker.transform.SetParent(root);
            marker.transform.position = new Vector3(0, 0.06f, -50f);
            marker.transform.localScale = new Vector3(1.6f, 0.05f, 1.6f);
            marker.GetComponent<Renderer>().material = glowCyan;
            Object.DestroyImmediate(marker.GetComponent<Collider>());

            // ポータル（北端）：石枠＋水色の渦ディスク＋光
            var portal = new GameObject("Portal").transform;
            portal.SetParent(root);
            portal.position = PortalPosition;
            Box(portal, "FrameL", new Vector3(-1.6f, 2f, 0),
                new Vector3(0.7f, 4.4f, 0.7f), stoneDark);
            Box(portal, "FrameR", new Vector3(1.6f, 2f, 0),
                new Vector3(0.7f, 4.4f, 0.7f), stoneDark);
            Box(portal, "FrameT", new Vector3(0, 4.4f, 0),
                new Vector3(3.9f, 0.7f, 0.7f), stoneDark);
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "PortalDisc";
            disc.transform.SetParent(portal);
            disc.transform.localPosition = new Vector3(0, 2.1f, 0);
            disc.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            disc.transform.localScale = new Vector3(2.6f, 0.08f, 2.6f);
            disc.GetComponent<Renderer>().material = glowCyan;
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            var pl = disc.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.color = new Color(0.4f, 0.9f, 1f);
            pl.intensity = 2f;
            pl.range = 8f;
            var spin = disc.AddComponent<PortalSpin>();
        }
    }

    public class PortalSpin : MonoBehaviour
    {
        private void Update()
        {
            transform.Rotate(0, 0, 40f * Time.deltaTime);
        }
    }
}
