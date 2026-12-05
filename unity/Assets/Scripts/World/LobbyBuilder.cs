using UnityEngine;

namespace ReLynestra.World
{
    /// <summary>
    /// ロビー（集落プラザ）を手続き生成する。
    /// 配置は本家観察に基づく：北壁 DUNGEONS→CRAFT→TRADE、南壁 SHOP→QUESTS→REWARDS。
    /// </summary>
    public static class LobbyBuilder
    {
        private static Material Mat(Color c)
        {
            var m = new Material(Shader.Find("Standard"));
            m.color = c;
            return m;
        }

        private static GameObject Box(Transform parent, string name,
            Vector3 pos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = Mat(color);
            return go;
        }

        private static void Sign(Transform parent, string text,
            Vector3 pos, Color color)
        {
            var go = new GameObject("Sign_" + text);
            go.transform.SetParent(parent);
            go.transform.localPosition = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = 0.08f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = color;
            var font = Resources.Load<Font>("GameFont");
            if (font != null)
            {
                tm.font = font;
                go.GetComponent<Renderer>().material = font.material;
            }
        }

        public static GameObject Build()
        {
            var root = new GameObject("Lobby");
            var stone = new Color(0.55f, 0.52f, 0.48f);
            var plaster = new Color(0.85f, 0.78f, 0.66f);
            var timber = new Color(0.35f, 0.24f, 0.16f);
            var roof = new Color(0.45f, 0.25f, 0.20f);
            var cyan = new Color(0.3f, 0.9f, 1f);
            var orange = new Color(1f, 0.55f, 0.15f);

            // 広場の床
            Box(root.transform, "PlazaFloor", new Vector3(0, -0.05f, 60),
                new Vector3(36, 0.1f, 24), stone);

            // 北壁の施設
            Facility(root.transform, "DUNGEONS", new Vector3(-12, 0, 72), plaster, roof, orange);
            Facility(root.transform, "CRAFT STATION", new Vector3(-4, 0, 72), plaster, roof, cyan);
            Facility(root.transform, "TRADE CENTER", new Vector3(6, 0, 72), plaster, roof, cyan);
            // 南壁の施設
            Facility(root.transform, "SHOP", new Vector3(-10, 0, 48), plaster, roof, cyan, true);
            Facility(root.transform, "DAILY QUESTS", new Vector3(0, 0, 48), plaster, roof, cyan, true);
            Facility(root.transform, "DAILY REWARDS", new Vector3(10, 0, 48), plaster, roof, cyan, true);

            // 木骨造りの2階建て（北壁中央）
            var hall = new GameObject("TimberHall");
            hall.transform.SetParent(root.transform);
            hall.transform.localPosition = new Vector3(1, 0, 73);
            Box(hall.transform, "Walls", new Vector3(0, 3, 0), new Vector3(8, 6, 3), plaster);
            Box(hall.transform, "Roof", new Vector3(0, 6.6f, 0), new Vector3(9, 1.2f, 4), roof);
            for (int i = -3; i <= 3; i++)
                Box(hall.transform, "Beam", new Vector3(i * 1.2f, 3, -1.55f),
                    new Vector3(0.25f, 6, 0.1f), timber);

            // 提灯柱
            for (int i = -2; i <= 2; i++)
            {
                var post = new GameObject("LanternPost");
                post.transform.SetParent(root.transform);
                post.transform.localPosition = new Vector3(i * 7, 0, 60);
                Box(post.transform, "Post", new Vector3(0, 1.5f, 0),
                    new Vector3(0.18f, 3, 0.18f), timber);
                var lamp = Box(post.transform, "Lamp", new Vector3(0, 3.1f, 0),
                    new Vector3(0.45f, 0.55f, 0.45f), new Color(1f, 0.8f, 0.45f));
                var l = lamp.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1f, 0.75f, 0.45f);
                l.range = 9f;
                l.intensity = 1.2f;
            }

            return root;
        }

        private static void Facility(Transform parent, string name, Vector3 pos,
            Color wall, Color roofColor, Color signColor, bool flip = false)
        {
            var f = new GameObject(name.Replace(" ", ""));
            f.transform.SetParent(parent);
            f.transform.localPosition = pos;
            if (flip) f.transform.localRotation = Quaternion.Euler(0, 180, 0);
            Box(f.transform, "Walls", new Vector3(0, 2.2f, 0),
                new Vector3(7, 4.4f, 2.5f), wall);
            Box(f.transform, "Roof", new Vector3(0, 4.9f, 0),
                new Vector3(8, 1f, 3.5f), roofColor);
            Box(f.transform, "Doorway", new Vector3(0, 1.4f, -1.28f),
                new Vector3(1.8f, 2.8f, 0.1f), new Color(0.12f, 0.1f, 0.14f));
            Sign(f.transform, name, new Vector3(0, 3.9f, -1.35f), signColor);
        }
    }
}
