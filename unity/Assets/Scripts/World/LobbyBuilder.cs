using UnityEngine;

namespace ReLynestra.World
{
    /// <summary>
    /// ロビー（集落プラザ）を手続き生成する。
    /// 配置は本家観察に基づく：北壁 DUNGEONS→CRAFT→TRADE、南壁 SHOP→QUESTS→REWARDS。
    /// テクスチャは全てコード生成（石畳・漆喰・木目・屋根瓦）。
    /// </summary>
    public static class LobbyBuilder
    {
        // ---------- 手続きテクスチャ ----------
        private static Texture2D Tex(int size, System.Func<int, int, Color> pixel)
        {
            var t = new Texture2D(size, size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    t.SetPixel(x, y, pixel(x, y));
            t.Apply();
            t.wrapMode = TextureWrapMode.Repeat;
            return t;
        }

        private static float Noise(int x, int y, int seed)
        {
            int h = (x * 374761393 + y * 668265263 + seed * 1274126177) >> 13;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }

        private static Material StoneFloor()
        {
            var tex = Tex(256, (x, y) =>
            {
                int tile = 64;
                int tx = x / tile, ty = y / tile;
                float edge = Mathf.Min(x % tile, y % tile);
                edge = Mathf.Min(edge, Mathf.Min(tile - x % tile, tile - y % tile));
                float baseShade = 0.42f + Noise(tx, ty, 3) * 0.18f;
                float grain = Noise(x, y, 7) * 0.08f;
                if (edge < 3) return new Color(0.22f, 0.20f, 0.18f);
                float s = baseShade + grain;
                return new Color(s, s * 0.96f, s * 0.88f);
            });
            var m = new Material(Shader.Find("Standard"));
            m.mainTexture = tex;
            m.mainTextureScale = new Vector2(18, 12);
            return m;
        }

        private static Material Plaster()
        {
            var tex = Tex(128, (x, y) =>
            {
                float s = 0.80f + Noise(x / 4, y / 4, 11) * 0.10f + Noise(x, y, 13) * 0.04f;
                return new Color(s, s * 0.92f, s * 0.78f);
            });
            var m = new Material(Shader.Find("Standard"));
            m.mainTexture = tex;
            m.mainTextureScale = new Vector2(3, 2);
            return m;
        }

        private static Material Wood()
        {
            var tex = Tex(128, (x, y) =>
            {
                float grain = Mathf.Sin((x + Noise(x, y, 17) * 6f) * 0.55f) * 0.08f;
                float s = 0.34f + grain + Noise(x, y, 19) * 0.05f;
                return new Color(s, s * 0.68f, s * 0.45f);
            });
            var m = new Material(Shader.Find("Standard"));
            m.mainTexture = tex;
            return m;
        }

        private static Material RoofTiles()
        {
            var tex = Tex(128, (x, y) =>
            {
                int row = y / 16;
                float shade = 0.30f + (row % 2) * 0.05f + Noise(x / 8, row, 23) * 0.08f;
                if (y % 16 < 2) shade *= 0.6f;
                return new Color(shade * 1.5f, shade * 0.75f, shade * 0.6f);
            });
            var m = new Material(Shader.Find("Standard"));
            m.mainTexture = tex;
            m.mainTextureScale = new Vector2(6, 3);
            return m;
        }

        private static Material Flat(Color c)
        {
            var m = new Material(Shader.Find("Standard"));
            m.color = c;
            return m;
        }

        // ---------- 部品 ----------
        private static GameObject Box(Transform parent, string name,
            Vector3 pos, Vector3 scale, Material mat, float rotY = 0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(0, rotY, 0);
            go.GetComponent<Renderer>().material = mat;
            return go;
        }

        /// <summary>切妻屋根（2枚の斜面＋妻壁）</summary>
        private static void GableRoof(Transform parent, Vector3 pos,
            float width, float depth, float height, Material roof, Material wall)
        {
            float slopeLen = Mathf.Sqrt((depth / 2f) * (depth / 2f) + height * height);
            float angle = Mathf.Atan2(height, depth / 2f) * Mathf.Rad2Deg;
            foreach (int side in new[] { -1, 1 })
            {
                var slab = Box(parent, "RoofSlab",
                    pos + new Vector3(0, height / 2f, side * depth / 4f),
                    new Vector3(width, 0.15f, slopeLen), roof);
                slab.transform.localRotation = Quaternion.Euler(side * angle, 0, 0);
            }
            // 棟
            Box(parent, "Ridge", pos + new Vector3(0, height + 0.05f, 0),
                new Vector3(width, 0.18f, 0.3f), roof);
            // 妻壁（三角は箱で近似し、屋根で隠す）
            foreach (int side in new[] { -1, 1 })
                Box(parent, "Gable", pos + new Vector3(side * (width / 2f - 0.4f), height / 2f - 0.2f, 0),
                    new Vector3(0.2f, height, depth * 0.7f), wall);
        }

        private static void Sign(Transform parent, string text,
            Vector3 pos, Color color, float size = 0.11f, bool flip = false)
        {
            var go = new GameObject("Sign_" + text);
            go.transform.SetParent(parent);
            go.transform.localPosition = pos;
            if (flip) go.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 96;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = color;
            var font = Resources.Load<Font>("GameFont");
            if (font != null)
            {
                tm.font = font;
                go.GetComponent<Renderer>().material = font.material;
            }
        }

        private static void Window(Transform parent, Vector3 pos, Material frame, Material glow)
        {
            Box(parent, "WindowFrame", pos, new Vector3(0.95f, 1.35f, 0.12f), frame);
            Box(parent, "WindowGlow", pos + new Vector3(0, 0, -0.04f),
                new Vector3(0.78f, 1.18f, 0.06f), glow);
            Box(parent, "WindowBarV", pos + new Vector3(0, 0, -0.08f),
                new Vector3(0.07f, 1.18f, 0.04f), frame);
            Box(parent, "WindowBarH", pos + new Vector3(0, 0, -0.08f),
                new Vector3(0.78f, 0.07f, 0.04f), frame);
        }

        // ---------- 本体 ----------
        public static GameObject Build()
        {
            var root = new GameObject("Lobby");
            var stone = StoneFloor();
            var plaster = Plaster();
            var wood = Wood();
            var roof = RoofTiles();
            var darkWood = Flat(new Color(0.23f, 0.16f, 0.11f));
            var glow = Flat(new Color(1f, 0.78f, 0.42f));
            glow.EnableKeyword("_EMISSION");
            glow.SetColor("_EmissionColor", new Color(1f, 0.62f, 0.25f) * 1.4f);
            var cyan = new Color(0.35f, 0.92f, 1f);
            var orange = new Color(1f, 0.58f, 0.16f);

            // 広場（石畳＋縁石＋中央円形模様）
            var floor = Box(root.transform, "PlazaFloor", new Vector3(0, -0.05f, 60),
                new Vector3(38, 0.1f, 26), stone);
            Box(root.transform, "PlazaTrimN", new Vector3(0, 0.06f, 72.8f),
                new Vector3(38, 0.22f, 0.5f), Flat(new Color(0.35f, 0.33f, 0.30f)));
            Box(root.transform, "PlazaTrimS", new Vector3(0, 0.06f, 47.2f),
                new Vector3(38, 0.22f, 0.5f), Flat(new Color(0.35f, 0.33f, 0.30f)));
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "CenterRing";
            ring.transform.SetParent(root.transform);
            ring.transform.localPosition = new Vector3(0, 0.02f, 60);
            ring.transform.localScale = new Vector3(7, 0.04f, 7);
            ring.GetComponent<Renderer>().material = Flat(new Color(0.30f, 0.28f, 0.34f));

            Facility(root.transform, "DUNGEONS", new Vector3(-14f, 0, 72.5f),
                plaster, wood, roof, darkWood, glow, orange, true);
            Facility(root.transform, "CRAFT STATION", new Vector3(-6f, 0, 72.5f),
                plaster, wood, roof, darkWood, glow, cyan, false);
            Facility(root.transform, "TRADE CENTER", new Vector3(10.5f, 0, 72.5f),
                plaster, wood, roof, darkWood, glow, cyan, false);
            Facility(root.transform, "SHOP", new Vector3(-11, 0, 47.5f),
                plaster, wood, roof, darkWood, glow, cyan, false, true);
            Facility(root.transform, "DAILY QUESTS", new Vector3(0, 0, 47.5f),
                plaster, wood, roof, darkWood, glow, cyan, false, true);
            Facility(root.transform, "DAILY REWARDS", new Vector3(11, 0, 47.5f),
                plaster, wood, roof, darkWood, glow, cyan, false, true);

            // 木骨造りの館（北壁中央、2階建て＋バルコニー＋赤い旗）
            var hall = new GameObject("TimberHall");
            hall.transform.SetParent(root.transform);
            hall.transform.localPosition = new Vector3(2.2f, 0, 73.5f);
            Box(hall.transform, "Walls1F", new Vector3(0, 1.8f, 0), new Vector3(7.5f, 3.6f, 3.2f), plaster);
            Box(hall.transform, "Walls2F", new Vector3(0, 5.1f, 0.2f), new Vector3(7.5f, 3f, 2.8f), plaster);
            GableRoof(hall.transform, new Vector3(0, 6.6f, 0.2f), 8.6f, 4.2f, 1.9f, roof, plaster);
            for (int i = -3; i <= 3; i++)
            {
                Box(hall.transform, "Beam", new Vector3(i * 1.15f, 1.8f, -1.63f),
                    new Vector3(0.22f, 3.6f, 0.08f), darkWood);
                Box(hall.transform, "Beam2F", new Vector3(i * 1.15f, 5.1f, -1.23f),
                    new Vector3(0.22f, 3f, 0.08f), darkWood);
            }
            Box(hall.transform, "BeamH", new Vector3(0, 3.6f, -1.63f),
                new Vector3(7.5f, 0.25f, 0.08f), darkWood);
            Box(hall.transform, "Balcony", new Vector3(0, 3.75f, -1.9f),
                new Vector3(7.5f, 0.15f, 0.9f), wood);
            for (int i = -6; i <= 6; i++)
                Box(hall.transform, "Rail", new Vector3(i * 0.58f, 4.2f, -2.3f),
                    new Vector3(0.07f, 0.8f, 0.07f), darkWood);
            Box(hall.transform, "RailTop", new Vector3(0, 4.62f, -2.3f),
                new Vector3(7.5f, 0.09f, 0.09f), darkWood);
            Window(hall.transform, new Vector3(-2.4f, 5.2f, -1.22f), darkWood, glow);
            Window(hall.transform, new Vector3(2.4f, 5.2f, -1.22f), darkWood, glow);
            Window(hall.transform, new Vector3(-2.4f, 1.9f, -1.62f), darkWood, glow);
            Window(hall.transform, new Vector3(2.4f, 1.9f, -1.62f), darkWood, glow);
            Box(hall.transform, "Archway", new Vector3(0, 1.5f, -1.62f),
                new Vector3(1.9f, 3f, 0.12f), Flat(new Color(0.10f, 0.09f, 0.13f)));
            // 赤いペナント
            var crimson = Flat(new Color(0.62f, 0.10f, 0.14f));
            foreach (float fx in new[] { -3.4f, 3.4f })
            {
                Box(hall.transform, "PennantPole", new Vector3(fx, 5.4f, -1.7f),
                    new Vector3(0.06f, 2.6f, 0.06f), darkWood);
                Box(hall.transform, "Pennant", new Vector3(fx + 0.32f, 6.2f, -1.7f),
                    new Vector3(0.6f, 1.1f, 0.04f), crimson);
            }

            // 提灯柱（光付き）
            for (int i = -2; i <= 2; i++)
            {
                if (i == 0) continue;
                var post = new GameObject("LanternPost");
                post.transform.SetParent(root.transform);
                post.transform.localPosition = new Vector3(i * 7.5f, 0, 60);
                Box(post.transform, "Base", new Vector3(0, 0.25f, 0),
                    new Vector3(0.55f, 0.5f, 0.55f), Flat(new Color(0.38f, 0.36f, 0.33f)));
                Box(post.transform, "Post", new Vector3(0, 1.9f, 0),
                    new Vector3(0.16f, 3.3f, 0.16f), darkWood);
                Box(post.transform, "LampFrame", new Vector3(0, 3.75f, 0),
                    new Vector3(0.55f, 0.7f, 0.55f), darkWood);
                Box(post.transform, "LampGlow", new Vector3(0, 3.75f, 0),
                    new Vector3(0.44f, 0.58f, 0.44f), glow);
                Box(post.transform, "LampRoof", new Vector3(0, 4.25f, 0),
                    new Vector3(0.8f, 0.12f, 0.8f), roof);
                var l = post.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1f, 0.72f, 0.42f);
                l.range = 11f;
                l.intensity = 1.5f;
                l.transform.localPosition = new Vector3(0, 3.75f, 0);
            }

            // 樽と木箱
            foreach (var p in new[]
            {
                new Vector3(-8.5f, 0, 69.5f), new Vector3(-7.8f, 0, 69.2f),
                new Vector3(4.8f, 0, 69.5f), new Vector3(-6.5f, 0, 50.5f),
                new Vector3(6.8f, 0, 50.5f), new Vector3(14.5f, 0, 69.5f),
            })
            {
                var barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                barrel.name = "Barrel";
                barrel.transform.SetParent(root.transform);
                barrel.transform.localPosition = p + new Vector3(0, 0.45f, 0);
                barrel.transform.localScale = new Vector3(0.62f, 0.45f, 0.62f);
                barrel.GetComponent<Renderer>().material = wood;
            }
            foreach (var p in new[]
            {
                new Vector3(-15.5f, 0, 69.5f), new Vector3(15.5f, 0, 50.5f),
                new Vector3(-15.5f, 0, 50.5f),
            })
            {
                Box(root.transform, "Crate", p + new Vector3(0, 0.4f, 0),
                    new Vector3(0.8f, 0.8f, 0.8f), wood, 18f);
                Box(root.transform, "Crate2", p + new Vector3(0.15f, 1.15f, 0.1f),
                    new Vector3(0.62f, 0.62f, 0.62f), wood, -12f);
            }

            return root;
        }

        private static void Facility(Transform parent, string name, Vector3 pos,
            Material plaster, Material wood, Material roof, Material darkWood,
            Material glow, Color signColor, bool portal, bool flip = false)
        {
            var f = new GameObject(name.Replace(" ", ""));
            f.transform.SetParent(parent);
            f.transform.localPosition = pos;
            if (flip) f.transform.localRotation = Quaternion.Euler(0, 180, 0);

            // 石の土台＋漆喰壁＋木骨
            Box(f.transform, "Foundation", new Vector3(0, 0.3f, 0),
                new Vector3(7.4f, 0.6f, 3.4f), Flat(new Color(0.40f, 0.38f, 0.35f)));
            Box(f.transform, "Walls", new Vector3(0, 2.6f, 0),
                new Vector3(7f, 4f, 3f), plaster);
            foreach (float bx in new[] { -3.4f, -1.7f, 1.7f, 3.4f })
                Box(f.transform, "Beam", new Vector3(bx, 2.6f, -1.53f),
                    new Vector3(0.24f, 4f, 0.08f), darkWood);
            Box(f.transform, "BeamTop", new Vector3(0, 4.55f, -1.53f),
                new Vector3(7f, 0.26f, 0.08f), darkWood);
            Box(f.transform, "BeamMid", new Vector3(0, 0.75f, -1.53f),
                new Vector3(7f, 0.22f, 0.08f), darkWood);

            GableRoof(f.transform, new Vector3(0, 4.6f, 0), 8.2f, 4.4f, 1.8f, roof, plaster);

            // 入口（アーチ＋扉 or ポータル）
            Box(f.transform, "DoorFrame", new Vector3(0, 1.75f, -1.53f),
                new Vector3(2.1f, 3.5f, 0.14f), darkWood);
            if (portal)
            {
                var portalMat = Flat(new Color(0.55f, 0.85f, 1f));
                portalMat.EnableKeyword("_EMISSION");
                portalMat.SetColor("_EmissionColor", new Color(0.35f, 0.7f, 1f) * 2f);
                Box(f.transform, "Portal", new Vector3(0, 1.75f, -1.58f),
                    new Vector3(1.75f, 3.15f, 0.08f), portalMat);
                var pl = f.AddComponent<Light>();
                pl.type = LightType.Point;
                pl.color = new Color(0.45f, 0.75f, 1f);
                pl.range = 8f;
                pl.intensity = 1.6f;
                pl.transform.localPosition = new Vector3(0, 2f, -2.2f);
            }
            else
            {
                Box(f.transform, "Door", new Vector3(0, 1.75f, -1.58f),
                    new Vector3(1.75f, 3.15f, 0.08f), wood);
                Box(f.transform, "DoorBar", new Vector3(0, 1.75f, -1.64f),
                    new Vector3(0.09f, 3.15f, 0.05f), darkWood);
            }

            Window(f.transform, new Vector3(-2.55f, 2.9f, -1.52f), darkWood, glow);
            Window(f.transform, new Vector3(2.55f, 2.9f, -1.52f), darkWood, glow);

            // 看板（木板＋文字）
            Box(f.transform, "SignBoard", new Vector3(0, 4.05f, -1.68f),
                new Vector3(4.6f, 0.85f, 0.1f), darkWood);
            Sign(f.transform, name, new Vector3(0, 4.05f, -1.78f), signColor, 0.11f, flip);

            // 入口の階段
            Box(f.transform, "Step1", new Vector3(0, 0.18f, -2.1f),
                new Vector3(2.6f, 0.36f, 0.9f), Flat(new Color(0.42f, 0.40f, 0.37f)));
            Box(f.transform, "Step2", new Vector3(0, 0.45f, -1.85f),
                new Vector3(2.3f, 0.3f, 0.6f), Flat(new Color(0.45f, 0.43f, 0.40f)));
        }
    }
}
