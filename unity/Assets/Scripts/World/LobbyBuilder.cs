using UnityEngine;

namespace ReLynestra.World
{
    /// <summary>
    /// ロビー：本家は屋外広場ではなく石造りの屋内ホール。
    /// 動画観察に基づく配置：正面壁 LIMITED OFFERS＋NPC、左に赤天幕のVendor屋台、
    /// 中央奥に石階段（上部に DAILY REWARDS）、階段左に DAILY QUESTS掲示板と赤い宝箱、
    /// 右手前に円形石台座、2階に木製手すりの回廊、壁付け松明の暖色照明。
    /// </summary>
    public static class LobbyBuilder
    {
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

        private static Material Mat(Texture2D tex, float sx, float sy)
        {
            var m = new Material(Shader.Find("Standard"));
            m.mainTexture = tex;
            m.mainTextureScale = new Vector2(sx, sy);
            return m;
        }

        private static Material Flat(Color c)
        {
            var m = new Material(Shader.Find("Standard"));
            m.color = c;
            return m;
        }

        private static Material StoneFloorMat() => Mat(Tex(256, (x, y) =>
        {
            // ダイヤ格子の石タイル（黄土色）
            int d = Mathf.Abs((x + y) % 128 - 64) + Mathf.Abs((x - y + 256) % 128 - 64);
            float shade = 0.48f + Noise(x / 16, y / 16, 3) * 0.12f;
            if (d > 118) shade *= 0.55f; // 目地
            return new Color(shade, shade * 0.82f, shade * 0.58f);
        }), 10, 8);

        private static Material StoneWallMat() => Mat(Tex(256, (x, y) =>
        {
            int row = y / 32;
            int offset = (row % 2) * 32;
            bool mortar = (y % 32 < 3) || ((x + offset) % 64 < 3);
            float shade = 0.55f + Noise((x + offset) / 64, row, 5) * 0.16f + Noise(x, y, 7) * 0.05f;
            if (mortar) shade *= 0.6f;
            return new Color(shade, shade * 0.80f, shade * 0.56f);
        }), 6, 3);

        private static Material WoodMat() => Mat(Tex(128, (x, y) =>
        {
            float grain = Mathf.Sin((x + Noise(x, y, 17) * 6f) * 0.55f) * 0.07f;
            float s = 0.30f + grain + Noise(x, y, 19) * 0.05f;
            return new Color(s, s * 0.66f, s * 0.42f);
        }), 2, 2);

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

        private static void FloatText(Transform parent, string text,
            Vector3 pos, Color color, float size = 0.09f)
        {
            var go = new GameObject("Text_" + text);
            go.transform.SetParent(parent);
            go.transform.localPosition = pos;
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

        private static void Torch(Transform parent, Vector3 pos, Material darkWood, Material flame)
        {
            var t = new GameObject("Torch");
            t.transform.SetParent(parent);
            t.transform.localPosition = pos;
            Box(t.transform, "Bracket", new Vector3(0, 0, 0.18f),
                new Vector3(0.09f, 0.5f, 0.09f), darkWood);
            var cup = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cup.name = "Cup";
            cup.transform.SetParent(t.transform);
            cup.transform.localPosition = new Vector3(0, 0.32f, 0.30f);
            cup.transform.localScale = new Vector3(0.30f, 0.16f, 0.30f);
            cup.GetComponent<Renderer>().material = darkWood;
            var f = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            f.name = "Flame";
            f.transform.SetParent(t.transform);
            f.transform.localPosition = new Vector3(0, 0.55f, 0.30f);
            f.transform.localScale = new Vector3(0.34f, 0.5f, 0.34f);
            f.GetComponent<Renderer>().material = flame;
            var l = t.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.66f, 0.34f);
            l.range = 12f;
            l.intensity = 1.6f;
            l.transform.localPosition = new Vector3(0, 0.6f, 0.45f);
        }

        /// <summary>ホール中心 (0,0,60)、幅34・奥行24・高さ11。スポーンは南側 (0,0,52)。</summary>
        public static GameObject Build()
        {
            var root = new GameObject("Lobby");
            var floor = StoneFloorMat();
            var wall = StoneWallMat();
            var wood = WoodMat();
            var darkWood = Flat(new Color(0.22f, 0.15f, 0.10f));
            var red = Flat(new Color(0.62f, 0.12f, 0.14f));
            var gold = Flat(new Color(0.85f, 0.66f, 0.25f));
            var flame = Flat(new Color(1f, 0.62f, 0.22f));
            flame.EnableKeyword("_EMISSION");
            flame.SetColor("_EmissionColor", new Color(1f, 0.5f, 0.15f) * 2.2f);
            var cyan = new Color(0.45f, 0.9f, 1f);
            var warmWhite = new Color(1f, 0.92f, 0.75f);

            const float W = 34f, D = 24f, H = 11f, CZ = 60f;

            // 床と天井
            Box(root.transform, "Floor", new Vector3(0, -0.05f, CZ),
                new Vector3(W, 0.1f, D), floor);
            Box(root.transform, "Ceiling", new Vector3(0, H, CZ),
                new Vector3(W, 0.4f, D), darkWood);
            for (int i = -3; i <= 3; i++)
                Box(root.transform, "CeilingBeam", new Vector3(i * 4.6f, H - 0.45f, CZ),
                    new Vector3(0.45f, 0.5f, D), darkWood);

            // 壁（北・南・東・西）
            Box(root.transform, "WallNorth", new Vector3(0, H / 2f, CZ + D / 2f),
                new Vector3(W, H, 0.6f), wall);
            Box(root.transform, "WallSouth", new Vector3(0, H / 2f, CZ - D / 2f),
                new Vector3(W, H, 0.6f), wall);
            Box(root.transform, "WallEast", new Vector3(W / 2f, H / 2f, CZ),
                new Vector3(0.6f, H, D), wall);
            Box(root.transform, "WallWest", new Vector3(-W / 2f, H / 2f, CZ),
                new Vector3(0.6f, H, D), wall);

            // 石柱
            foreach (float px in new[] { -12f, -6f, 6f, 12f })
            foreach (float pz in new[] { CZ - 7f, CZ + 7f })
            {
                Box(root.transform, "Pillar", new Vector3(px, H / 2f, pz),
                    new Vector3(1.1f, H, 1.1f), wall);
                Box(root.transform, "PillarBase", new Vector3(px, 0.4f, pz),
                    new Vector3(1.5f, 0.8f, 1.5f), wall);
                Box(root.transform, "PillarCap", new Vector3(px, H - 0.5f, pz),
                    new Vector3(1.5f, 0.7f, 1.5f), wall);
            }

            // 2階回廊（北・東・西）＋木製手すり
            float gy = 5.6f;
            Box(root.transform, "GalleryNorth", new Vector3(0, gy, CZ + D / 2f - 1.6f),
                new Vector3(W - 2f, 0.35f, 3.2f), wood);
            Box(root.transform, "GalleryEast", new Vector3(W / 2f - 1.6f, gy, CZ),
                new Vector3(3.2f, 0.35f, D - 2f), wood);
            Box(root.transform, "GalleryWest", new Vector3(-W / 2f + 1.6f, gy, CZ),
                new Vector3(3.2f, 0.35f, D - 2f), wood);
            for (int i = -14; i <= 14; i++)
                Box(root.transform, "RailN", new Vector3(i * 1.1f, gy + 0.55f, CZ + D / 2f - 3.2f),
                    new Vector3(0.09f, 1.1f, 0.09f), darkWood);
            Box(root.transform, "RailTopN", new Vector3(0, gy + 1.12f, CZ + D / 2f - 3.2f),
                new Vector3(W - 2f, 0.12f, 0.12f), darkWood);
            foreach (int side in new[] { -1, 1 })
            {
                for (int i = -9; i <= 9; i++)
                    Box(root.transform, "RailS", new Vector3(side * (W / 2f - 3.2f), gy + 0.55f, CZ + i * 1.1f),
                        new Vector3(0.09f, 1.1f, 0.09f), darkWood);
                Box(root.transform, "RailTopS", new Vector3(side * (W / 2f - 3.2f), gy + 1.12f, CZ),
                    new Vector3(0.12f, 0.12f, D - 2f), darkWood);
            }

            // 中央奥の石階段（北壁へ）
            int steps = 14;
            for (int i = 0; i < steps; i++)
                Box(root.transform, "Stair", new Vector3(0, 0.2f + i * 0.4f, CZ + 4.6f + i * 0.42f),
                    new Vector3(6f, 0.4f, 0.45f), wall);
            foreach (int side in new[] { -1, 1 })
                Box(root.transform, "StairRail", new Vector3(side * 3.2f, 3.2f, CZ + 7.4f),
                    new Vector3(0.35f, 0.35f, 7.5f), darkWood)
                    .transform.localRotation = Quaternion.Euler(-43f, 0, 0);
            FloatText(root.transform, "DAILY REWARDS",
                new Vector3(-4.6f, 2.6f, CZ + 5.2f), cyan, 0.10f);

            // DAILY QUESTS掲示板（階段左）
            var board = new GameObject("DailyQuestsBoard");
            board.transform.SetParent(root.transform);
            board.transform.localPosition = new Vector3(-7.5f, 0, CZ + 6.5f);
            board.transform.localRotation = Quaternion.Euler(0, 18f, 0);
            Box(board.transform, "Board", new Vector3(0, 2.2f, 0),
                new Vector3(3.6f, 4.2f, 0.18f), Flat(new Color(0.12f, 0.10f, 0.09f)));
            Box(board.transform, "BoardFrame", new Vector3(0, 4.35f, 0),
                new Vector3(3.9f, 0.25f, 0.24f), darkWood);
            foreach (int side in new[] { -1, 1 })
                Box(board.transform, "BoardLeg", new Vector3(side * 1.6f, 0.5f, 0),
                    new Vector3(0.22f, 1f, 0.22f), darkWood);
            FloatText(board.transform, "DAILY QUESTS", new Vector3(0, 3.7f, -0.16f),
                new Color(0.35f, 0.65f, 1f), 0.085f);

            // 赤い宝箱（階段左下）
            var chest = new GameObject("RedChest");
            chest.transform.SetParent(root.transform);
            chest.transform.localPosition = new Vector3(-4.6f, 0, CZ + 5.2f);
            chest.transform.localRotation = Quaternion.Euler(0, -14f, 0);
            Box(chest.transform, "ChestBody", new Vector3(0, 0.45f, 0),
                new Vector3(1.5f, 0.9f, 0.95f), red);
            Box(chest.transform, "ChestLid", new Vector3(0, 1.02f, 0),
                new Vector3(1.55f, 0.28f, 1f), red);
            Box(chest.transform, "ChestBand", new Vector3(0, 0.7f, -0.5f),
                new Vector3(0.22f, 1.1f, 0.06f), gold);

            // 円形石台座（右手前）
            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "RoundPedestal";
            pedestal.transform.SetParent(root.transform);
            pedestal.transform.localPosition = new Vector3(8.5f, 0.35f, CZ - 2f);
            pedestal.transform.localScale = new Vector3(4.6f, 0.35f, 4.6f);
            pedestal.GetComponent<Renderer>().material = wall;
            var pedestalTop = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestalTop.name = "RoundPedestalTop";
            pedestalTop.transform.SetParent(root.transform);
            pedestalTop.transform.localPosition = new Vector3(8.5f, 0.78f, CZ - 2f);
            pedestalTop.transform.localScale = new Vector3(3.6f, 0.12f, 3.6f);
            pedestalTop.GetComponent<Renderer>().material = floor;

            // Vendor屋台（左、赤天幕）
            var stall = new GameObject("VendorStall");
            stall.transform.SetParent(root.transform);
            stall.transform.localPosition = new Vector3(-12.5f, 0, CZ + 2f);
            stall.transform.localRotation = Quaternion.Euler(0, 55f, 0);
            Box(stall.transform, "Counter", new Vector3(0, 0.65f, 0),
                new Vector3(4.2f, 1.3f, 1.4f), wood);
            Box(stall.transform, "CounterTop", new Vector3(0, 1.36f, 0),
                new Vector3(4.5f, 0.12f, 1.7f), darkWood);
            foreach (float px in new[] { -2f, 2f })
            foreach (float pz in new[] { -0.7f, 0.7f })
                Box(stall.transform, "StallPost", new Vector3(px, 1.9f, pz),
                    new Vector3(0.14f, 3.8f, 0.14f), darkWood);
            var canopy = Box(stall.transform, "Canopy", new Vector3(0, 3.95f, 0),
                new Vector3(4.9f, 0.14f, 2.5f), red);
            canopy.transform.localRotation = Quaternion.Euler(10f, 0, 0);
            FloatText(stall.transform, "SHOP", new Vector3(0, 4.7f, -0.6f), new Color(1f, 0.85f, 0.25f), 0.09f);

            // LIMITED OFFERS（北壁沿い、階段右）
            FloatText(root.transform, "LIMITED OFFERS",
                new Vector3(8.5f, 4.4f, CZ + D / 2f - 1.2f), cyan, 0.10f);
            Box(root.transform, "ShelfUnit", new Vector3(12.5f, 1.6f, CZ + D / 2f - 1.1f),
                new Vector3(4.5f, 3.2f, 0.9f), wood);
            for (int i = 0; i < 3; i++)
                Box(root.transform, "Shelf", new Vector3(12.5f, 0.9f + i * 0.95f, CZ + D / 2f - 1.65f),
                    new Vector3(4.2f, 0.1f, 0.5f), darkWood);

            // 壁付け松明
            foreach (float px in new[] { -13f, -6.5f, 6.5f, 13f })
            {
                var t1 = new GameObject("TorchN");
                t1.transform.SetParent(root.transform);
                t1.transform.localPosition = new Vector3(px, 3.6f, CZ + D / 2f - 0.35f);
                t1.transform.localRotation = Quaternion.Euler(0, 180f, 0);
                Torch(t1.transform, Vector3.zero, darkWood, flame);
            }
            foreach (float pz in new[] { CZ - 6f, CZ, CZ + 6f })
            foreach (int side in new[] { -1, 1 })
            {
                var t2 = new GameObject("TorchS");
                t2.transform.SetParent(root.transform);
                t2.transform.localPosition = new Vector3(side * (W / 2f - 0.35f), 3.6f, pz);
                t2.transform.localRotation = Quaternion.Euler(0, side * 90f, 0);
                Torch(t2.transform, Vector3.zero, darkWood, flame);
            }

            // 暖色の環境光
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.32f, 0.22f);
            RenderSettings.fog = false;


            // 中央の赤絨毯（スポーンから階段へ）
            var carpet = Flat(new Color(0.55f, 0.10f, 0.13f));
            Box(root.transform, "Carpet", new Vector3(0, 0.03f, CZ - 1f),
                new Vector3(4.4f, 0.05f, 17f), carpet);
            Box(root.transform, "CarpetTrimL", new Vector3(-2.3f, 0.04f, CZ - 1f),
                new Vector3(0.18f, 0.06f, 17f), gold);
            Box(root.transform, "CarpetTrimR", new Vector3(2.3f, 0.04f, CZ - 1f),
                new Vector3(0.18f, 0.06f, 17f), gold);

            // 上部の暖色窓（北・東西）
            var windowGlow = Flat(new Color(1f, 0.80f, 0.48f));
            windowGlow.EnableKeyword("_EMISSION");
            windowGlow.SetColor("_EmissionColor", new Color(1f, 0.62f, 0.28f) * 1.3f);
            foreach (float px in new[] { -11f, -5.5f, 5.5f, 11f })
            {
                Box(root.transform, "WindowFrameN", new Vector3(px, 8.6f, CZ + D / 2f - 0.32f),
                    new Vector3(2.2f, 3.2f, 0.14f), darkWood);
                Box(root.transform, "WindowGlowN", new Vector3(px, 8.6f, CZ + D / 2f - 0.40f),
                    new Vector3(1.9f, 2.9f, 0.08f), windowGlow);
                Box(root.transform, "WindowBarN", new Vector3(px, 8.6f, CZ + D / 2f - 0.46f),
                    new Vector3(0.12f, 2.9f, 0.05f), darkWood);
            }
            foreach (int side in new[] { -1, 1 })
            foreach (float pz in new[] { CZ - 6f, CZ, CZ + 6f })
            {
                Box(root.transform, "WindowFrameS", new Vector3(side * (W / 2f - 0.32f), 8.6f, pz),
                    new Vector3(0.14f, 3.2f, 2.2f), darkWood);
                Box(root.transform, "WindowGlowS", new Vector3(side * (W / 2f - 0.40f), 8.6f, pz),
                    new Vector3(0.08f, 2.9f, 1.9f), windowGlow);
            }

            // 赤い垂れ幕（北壁）
            foreach (float px in new[] { -8.5f, 8.5f })
            {
                Box(root.transform, "BannerRod", new Vector3(px, 7.4f, CZ + D / 2f - 0.55f),
                    new Vector3(2.2f, 0.1f, 0.1f), gold);
                Box(root.transform, "Banner", new Vector3(px, 5.9f, CZ + D / 2f - 0.55f),
                    new Vector3(1.7f, 2.9f, 0.07f), red);
                Box(root.transform, "BannerTrim", new Vector3(px, 4.55f, CZ + D / 2f - 0.55f),
                    new Vector3(1.7f, 0.22f, 0.08f), gold);
            }

            // シャンデリア
            foreach (float pz in new[] { CZ - 5f, CZ + 3f })
            {
                var ch = new GameObject("Chandelier");
                ch.transform.SetParent(root.transform);
                ch.transform.localPosition = new Vector3(0, 8.2f, pz);
                Box(ch.transform, "Chain", new Vector3(0, 1.4f, 0),
                    new Vector3(0.07f, 2.8f, 0.07f), darkWood);
                var ringObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ringObj.name = "Ring";
                ringObj.transform.SetParent(ch.transform);
                ringObj.transform.localScale = new Vector3(2.6f, 0.12f, 2.6f);
                ringObj.GetComponent<Renderer>().material = darkWood;
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    var candle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    candle.name = "Candle";
                    candle.transform.SetParent(ch.transform);
                    candle.transform.localPosition = new Vector3(Mathf.Cos(a) * 1.2f, 0.32f, Mathf.Sin(a) * 1.2f);
                    candle.transform.localScale = new Vector3(0.20f, 0.34f, 0.20f);
                    candle.GetComponent<Renderer>().material = flame;
                }
                var cl = ch.AddComponent<Light>();
                cl.type = LightType.Point;
                cl.color = new Color(1f, 0.72f, 0.42f);
                cl.range = 16f;
                cl.intensity = 1.8f;
            }

            // NPCたち
            Npc(root.transform, "Vendor", new Vector3(-11.2f, 0, CZ + 3.4f), 140f,
                new Color(0.45f, 0.30f, 0.18f), warmWhite);
            Npc(root.transform, "Villager", new Vector3(6.8f, 0, CZ + 9.6f), 180f,
                new Color(0.35f, 0.42f, 0.30f), warmWhite);
            Npc(root.transform, "Celestial Wanderer", new Vector3(11.5f, 0, CZ + 4f), 215f,
                new Color(0.30f, 0.45f, 0.65f), cyan);
            // VIP像（円形台座の上、金の王冠）
            var vip = Npc(root.transform, "VIP", new Vector3(8.5f, 0.85f, CZ - 2f), 180f,
                new Color(0.55f, 0.52f, 0.48f), new Color(0.9f, 0.72f, 0.3f));
            Box(vip.transform, "Crown", new Vector3(0, 2.05f, 0),
                new Vector3(0.42f, 0.28f, 0.42f), gold);

            // 樽・木箱・棚の品物
            foreach (var p in new[]
            {
                new Vector3(-15f, 0, CZ - 8f), new Vector3(-14.3f, 0, CZ - 7.4f),
                new Vector3(15f, 0, CZ - 8f), new Vector3(-15f, 0, CZ + 9f),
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
                new Vector3(14.8f, 0, CZ + 9f), new Vector3(-14.8f, 0, CZ - 2f),
            })
            {
                Box(root.transform, "Crate", p + new Vector3(0, 0.4f, 0),
                    new Vector3(0.8f, 0.8f, 0.8f), wood, 16f);
                Box(root.transform, "Crate2", p + new Vector3(0.12f, 1.12f, 0.08f),
                    new Vector3(0.6f, 0.6f, 0.6f), wood, -10f);
            }


            // DUNGEONS（右側アーチ、橙テキスト）
            var arch = new GameObject("DungeonsArch");
            arch.transform.SetParent(root.transform);
            arch.transform.localPosition = new Vector3(W / 2f - 0.6f, 0, CZ + 3f);
            arch.transform.localRotation = Quaternion.Euler(0, -90f, 0);
            foreach (int side in new[] { -1, 1 })
                Box(arch.transform, "ArchPillar", new Vector3(side * 2.2f, 2.6f, 0),
                    new Vector3(0.9f, 5.2f, 0.9f), wall);
            Box(arch.transform, "ArchTop", new Vector3(0, 5.6f, 0),
                new Vector3(5.6f, 0.9f, 1f), wall);
            var portalMat = Flat(new Color(0.05f, 0.08f, 0.16f));
            portalMat.EnableKeyword("_EMISSION");
            portalMat.SetColor("_EmissionColor", new Color(0.10f, 0.25f, 0.55f) * 1.2f);
            Box(arch.transform, "Portal", new Vector3(0, 2.5f, 0.25f),
                new Vector3(3.6f, 5f, 0.15f), portalMat);
            FloatText(arch.transform, "DUNGEONS", new Vector3(0, 6.7f, -0.7f),
                new Color(1f, 0.55f, 0.15f), 0.11f);

            // Yamatoポスター（階段右）
            var poster = new GameObject("YamatoPoster");
            poster.transform.SetParent(root.transform);
            poster.transform.localPosition = new Vector3(5.2f, 0, CZ + D / 2f - 1f);
            Box(poster.transform, "PosterBoard", new Vector3(0, 2.3f, 0),
                new Vector3(2f, 4.6f, 0.15f), Flat(new Color(0.08f, 0.08f, 0.10f)));
            FloatText(poster.transform, "FREE LIMITED UGC", new Vector3(0, 4f, -0.14f), warmWhite, 0.055f);
            FloatText(poster.transform, "The Yamato", new Vector3(0, 3.3f, -0.14f), cyan, 0.08f);
            FloatText(poster.transform, "SOLD OUT!", new Vector3(0, 1.2f, -0.14f),
                new Color(1f, 0.4f, 0.35f), 0.07f);

            // 台座に刺さる青く光る刀
            var glowBlade = Flat(new Color(0.55f, 0.85f, 1f));
            glowBlade.EnableKeyword("_EMISSION");
            glowBlade.SetColor("_EmissionColor", new Color(0.35f, 0.7f, 1f) * 2.4f);
            Box(root.transform, "YamatoBlade", new Vector3(8.5f, 1.9f, CZ - 2f),
                new Vector3(0.07f, 2.2f, 0.16f), glowBlade);
            Box(root.transform, "YamatoGuard", new Vector3(8.5f, 2.95f, CZ - 2f),
                new Vector3(0.34f, 0.07f, 0.34f), gold);
            Box(root.transform, "YamatoGrip", new Vector3(8.5f, 3.3f, CZ - 2f),
                new Vector3(0.11f, 0.65f, 0.11f), darkWood);
            var bladeLight = new GameObject("BladeLight");
            bladeLight.transform.SetParent(root.transform);
            bladeLight.transform.localPosition = new Vector3(8.5f, 2.2f, CZ - 2f);
            var bl = bladeLight.AddComponent<Light>();
            bl.type = LightType.Point;
            bl.color = new Color(0.45f, 0.75f, 1f);
            bl.range = 7f;
            bl.intensity = 1.4f;

            // 金貨の山（宝箱の横）
            for (int i = 0; i < 5; i++)
            {
                var pile = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pile.name = "GoldPile";
                pile.transform.SetParent(root.transform);
                pile.transform.localPosition = new Vector3(-3.4f + (i % 3) * 0.5f, 0.10f + i * 0.05f, CZ + 4.6f + (i / 3) * 0.5f);
                pile.transform.localScale = new Vector3(0.55f, 0.10f, 0.55f);
                pile.GetComponent<Renderer>().material = gold;
            }

            // LEADERBOARD（上階回廊の壁）
            Box(root.transform, "Leaderboard", new Vector3(-9f, 8.4f, CZ + D / 2f - 0.45f),
                new Vector3(4.4f, 2.6f, 0.12f), Flat(new Color(0.08f, 0.08f, 0.10f)));
            FloatText(root.transform, "LEADERBOARD", new Vector3(-9f, 9.3f, CZ + D / 2f - 0.6f),
                warmWhite, 0.075f);

            return root;
        }

        private static GameObject Npc(Transform parent, string name, Vector3 pos,
            float rotY, Color robe, Color textColor)
        {
            var npc = new GameObject("Npc_" + name);
            npc.transform.SetParent(parent);
            npc.transform.localPosition = pos;
            npc.transform.localRotation = Quaternion.Euler(0, rotY, 0);
            var robeMat = Flat(robe);
            var skin = Flat(new Color(0.92f, 0.76f, 0.60f));
            // ローブ（円錐状）
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Robe";
            body.transform.SetParent(npc.transform);
            body.transform.localPosition = new Vector3(0, 0.75f, 0);
            body.transform.localScale = new Vector3(0.62f, 0.75f, 0.62f);
            body.GetComponent<Renderer>().material = robeMat;
            Box(npc.transform, "Belt", new Vector3(0, 0.95f, 0),
                new Vector3(0.56f, 0.12f, 0.56f), Flat(new Color(0.25f, 0.18f, 0.12f)));
            foreach (int side in new[] { -1, 1 })
            {
                var arm = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                arm.name = "Arm";
                arm.transform.SetParent(npc.transform);
                arm.transform.localPosition = new Vector3(side * 0.38f, 1.05f, 0);
                arm.transform.localScale = new Vector3(0.16f, 0.42f, 0.16f);
                arm.transform.localRotation = Quaternion.Euler(0, 0, side * 12f);
                arm.GetComponent<Renderer>().material = robeMat;
            }
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.SetParent(npc.transform);
            head.transform.localPosition = new Vector3(0, 1.72f, 0);
            head.transform.localScale = new Vector3(0.42f, 0.46f, 0.42f);
            head.GetComponent<Renderer>().material = skin;
            var hood = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            hood.name = "Hood";
            hood.transform.SetParent(npc.transform);
            hood.transform.localPosition = new Vector3(0, 1.80f, 0.06f);
            hood.transform.localScale = new Vector3(0.50f, 0.52f, 0.50f);
            hood.GetComponent<Renderer>().material = robeMat;
            FloatText(npc.transform, name, new Vector3(0, 2.45f, 0), textColor, 0.07f);
            return npc;
        }
    }
}
