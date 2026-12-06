using UnityEngine;
using ReLynestra.Effects;

namespace ReLynestra.World
{
    /// <summary>
    /// チュートリアルエリア（練習場）のディテール追加：
    /// 火鉢×4（炎ゆらぎ＋光）、吊り提灯、武器掛け、木箱と樽、出口ポータル脇の幟、
    /// 藁の練習杭、カーペットの金縁。全部コライダー無しで移動を邪魔しない。
    /// ダミーの部品集め（PrototypeTutorial配下だけが対象）には混ざらない。
    /// </summary>
    public static class TutorialDetails
    {
        private static Transform root;
        private static Material stone, stoneLight, wood, woodDark, gold, clothRed,
            paper, flameOuter, flameCore, straw, ironDark, steel;

        public static void Build()
        {
            root = new GameObject("TutorialDetails").transform;
            stone = Mat(new Color(0.23f, 0.23f, 0.25f), 0.1f);
            stoneLight = Mat(new Color(0.38f, 0.37f, 0.35f), 0.15f);
            wood = Mat(new Color(0.35f, 0.22f, 0.12f), 0.25f);
            woodDark = Mat(new Color(0.20f, 0.12f, 0.06f), 0.2f);
            gold = Mat(new Color(0.85f, 0.62f, 0.20f), 0.75f);
            clothRed = Mat(new Color(0.45f, 0.08f, 0.08f), 0.3f);
            paper = Mat(new Color(1f, 0.85f, 0.60f), 0.4f, new Color(1f, 0.72f, 0.38f) * 0.9f);
            flameOuter = Mat(new Color(0.9f, 0.35f, 0.05f), 0f, new Color(1f, 0.42f, 0.08f) * 1.8f);
            flameCore = Mat(new Color(1f, 0.75f, 0.30f), 0f, new Color(1f, 0.78f, 0.30f) * 2.2f);
            straw = Mat(new Color(0.76f, 0.64f, 0.38f), 0.1f);
            ironDark = Mat(new Color(0.16f, 0.15f, 0.17f), 0.6f);
            steel = Mat(new Color(0.52f, 0.55f, 0.60f), 0.8f);
            ProcTextures.ApplyDetail(stone, ProcTextures.Stone());
            ProcTextures.ApplyDetail(stoneLight, ProcTextures.Stone());
            ProcTextures.ApplyDetail(wood, ProcTextures.Wood());
            ProcTextures.ApplyDetail(woodDark, ProcTextures.Wood());
            ProcTextures.ApplyDetail(clothRed, ProcTextures.Cloth());
            ProcTextures.ApplyDetail(straw, ProcTextures.Straw());
            ProcTextures.ApplyDetail(steel, ProcTextures.Brushed(), 1.5f);
            ProcTextures.ApplyDetail(gold, ProcTextures.Brushed(), 1.5f);
            ProcTextures.ApplyDetail(ironDark, ProcTextures.Generic());

            CarpetBorders();
            foreach (float sx in new[] { -1f, 1f })
            {
                Brazier(sx * 2.6f, -6.5f);
                Brazier(sx * 2.6f, 6.5f);
                StrawPost(sx * 4.6f, 0.5f);
                StandingBanner(sx * 1.9f, 13.0f);
            }
            Lantern(0f, -10f);
            Lantern(0f, -2f);
            Lantern(0f, 6f);
            Lantern(0f, 12f);
            WeaponRack(-3.6f, -13.6f);
            CratesAndBarrels();
        }

        private static Material Mat(Color c, float gloss, Color? emission = null)
        {
            var m = new Material(Shader.Find("Standard"));
            m.color = c;
            m.SetFloat("_Glossiness", gloss);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
            }
            return m;
        }

        private static GameObject Part(PrimitiveType type, Material mat, Vector3 pos,
            Vector3 scale, string name, Transform parent = null, Vector3? rot = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.transform.SetParent(parent != null ? parent : root, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (rot.HasValue) go.transform.localRotation = Quaternion.Euler(rot.Value);
            go.GetComponent<Renderer>().material = mat;
            return go;
        }

        private static void CarpetBorders()
        {
            foreach (float sx in new[] { -1f, 1f })
                Part(PrimitiveType.Cube, gold, new Vector3(sx * 1.06f, 0.012f, -0.5f),
                    new Vector3(0.08f, 0.012f, 27f), "CarpetBorder");
        }

        private static void Brazier(float x, float z)
        {
            var g = new GameObject("Brazier");
            g.transform.SetParent(root, false);
            g.transform.localPosition = new Vector3(x, 0f, z);
            Part(PrimitiveType.Cylinder, stone, new Vector3(0f, 0.09f, 0f),
                new Vector3(0.68f, 0.18f, 0.68f), "Base", g.transform);
            Part(PrimitiveType.Cylinder, stone, new Vector3(0f, 0.45f, 0f),
                new Vector3(0.18f, 0.55f, 0.18f), "Stem", g.transform);
            Part(PrimitiveType.Cylinder, stoneLight, new Vector3(0f, 0.78f, 0f),
                new Vector3(0.86f, 0.16f, 0.86f), "Bowl", g.transform);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 40f - 40f;
                Part(PrimitiveType.Cylinder, woodDark, new Vector3(0f, 0.88f, 0f),
                    new Vector3(0.07f, 0.42f, 0.07f), "Log", g.transform,
                    new Vector3(a, 0f, 25f));
            }
            var flame = Part(PrimitiveType.Cylinder, flameOuter, new Vector3(0f, 1.12f, 0f),
                new Vector3(0.50f, 0.55f, 0.50f), "Flame", g.transform);
            // コーンらしく見せるため上を絞る代わりに内側の明るい芯を置く
            Part(PrimitiveType.Sphere, flameCore, new Vector3(0f, 1.05f, 0f),
                new Vector3(0.30f, 0.42f, 0.30f), "FlameCore", g.transform);
            var flickerObj = new GameObject("Flicker");
            flickerObj.transform.SetParent(g.transform, false);
            flame.transform.SetParent(flickerObj.transform, true);
            var lightObj = new GameObject("FlameLight");
            lightObj.transform.SetParent(flickerObj.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 1.25f, 0f);
            var l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.55f, 0.2f);
            l.intensity = 1.1f;
            l.range = 6.5f;
            flickerObj.AddComponent<FlameFlicker>();
        }

        private static void Lantern(float x, float z)
        {
            var g = new GameObject("Lantern");
            g.transform.SetParent(root, false);
            g.transform.localPosition = new Vector3(x, 0f, z);
            Part(PrimitiveType.Cylinder, ironDark, new Vector3(0f, 4.35f, 0f),
                new Vector3(0.02f, 0.5f, 0.02f), "Cord", g.transform);
            Part(PrimitiveType.Cylinder, paper, new Vector3(0f, 3.95f, 0f),
                new Vector3(0.44f, 0.36f, 0.44f), "Paper", g.transform);
            Part(PrimitiveType.Cylinder, woodDark, new Vector3(0f, 4.16f, 0f),
                new Vector3(0.30f, 0.05f, 0.30f), "CapTop", g.transform);
            Part(PrimitiveType.Cylinder, woodDark, new Vector3(0f, 3.74f, 0f),
                new Vector3(0.30f, 0.05f, 0.30f), "CapBottom", g.transform);
        }

        private static void WeaponRack(float x, float z)
        {
            var g = new GameObject("WeaponRack");
            g.transform.SetParent(root, false);
            g.transform.localPosition = new Vector3(x, 0f, z);
            g.transform.localRotation = Quaternion.Euler(0f, 25f, 0f);
            foreach (float sx in new[] { -1f, 1f })
                Part(PrimitiveType.Cube, wood, new Vector3(sx * 0.55f, 0.55f, 0f),
                    new Vector3(0.08f, 1.1f, 0.08f), "Post", g.transform);
            Part(PrimitiveType.Cube, wood, new Vector3(0f, 1.02f, 0f),
                new Vector3(1.2f, 0.07f, 0.07f), "BarTop", g.transform);
            Part(PrimitiveType.Cube, wood, new Vector3(0f, 0.45f, 0f),
                new Vector3(1.2f, 0.06f, 0.06f), "BarMid", g.transform);
            for (int i = 0; i < 3; i++)
            {
                float px = -0.36f + i * 0.36f;
                Part(PrimitiveType.Cube, steel, new Vector3(px, 0.62f, 0.10f),
                    new Vector3(0.015f, 0.85f, 0.045f), "RackBlade", g.transform,
                    new Vector3(-12f, 0f, 0f));
                Part(PrimitiveType.Cylinder, woodDark, new Vector3(px, 0.13f, 0.035f),
                    new Vector3(0.035f, 0.24f, 0.035f), "RackGrip", g.transform,
                    new Vector3(-12f, 0f, 0f));
            }
        }

        private static void CratesAndBarrels()
        {
            Part(PrimitiveType.Cube, wood, new Vector3(5.0f, 0.28f, -11.5f),
                new Vector3(0.56f, 0.56f, 0.56f), "Crate");
            Part(PrimitiveType.Cube, wood, new Vector3(5.0f, 0.28f, -12.15f),
                new Vector3(0.56f, 0.56f, 0.56f), "Crate");
            Part(PrimitiveType.Cube, woodDark, new Vector3(5.0f, 0.83f, -11.8f),
                new Vector3(0.48f, 0.48f, 0.48f), "CrateTop", null, new Vector3(0f, 20f, 0f));
            foreach (var (bx, bz) in new[] { (-5.0f, -11.8f), (-5.55f, -11.1f) })
            {
                Part(PrimitiveType.Cylinder, wood, new Vector3(bx, 0.38f, bz),
                    new Vector3(0.60f, 0.76f, 0.60f), "Barrel");
                Part(PrimitiveType.Cylinder, ironDark, new Vector3(bx, 0.55f, bz),
                    new Vector3(0.63f, 0.04f, 0.63f), "BarrelBand");
                Part(PrimitiveType.Cylinder, ironDark, new Vector3(bx, 0.20f, bz),
                    new Vector3(0.63f, 0.04f, 0.63f), "BarrelBand");
            }
        }

        private static void StrawPost(float x, float z)
        {
            var g = new GameObject("StrawPost");
            g.transform.SetParent(root, false);
            g.transform.localPosition = new Vector3(x, 0f, z);
            Part(PrimitiveType.Cylinder, woodDark, new Vector3(0f, 0.5f, 0f),
                new Vector3(0.10f, 1.0f, 0.10f), "Post", g.transform);
            Part(PrimitiveType.Cylinder, straw, new Vector3(0f, 1.25f, 0f),
                new Vector3(0.34f, 1.05f, 0.34f), "StrawWrap", g.transform);
            foreach (float y in new[] { 0.95f, 1.55f })
                Part(PrimitiveType.Cylinder, woodDark, new Vector3(0f, y, 0f),
                    new Vector3(0.37f, 0.05f, 0.37f), "Rope", g.transform);
        }

        private static void StandingBanner(float x, float z)
        {
            var g = new GameObject("StandingBanner");
            g.transform.SetParent(root, false);
            g.transform.localPosition = new Vector3(x, 0f, z);
            Part(PrimitiveType.Cylinder, woodDark, new Vector3(0f, 1.3f, 0f),
                new Vector3(0.07f, 2.6f, 0.07f), "Pole", g.transform);
            Part(PrimitiveType.Cube, gold, new Vector3(0f, 2.45f, 0f),
                new Vector3(0.95f, 0.06f, 0.06f), "TopBar", g.transform);
            Part(PrimitiveType.Cube, clothRed, new Vector3(0f, 1.62f, 0f),
                new Vector3(0.80f, 1.55f, 0.03f), "Cloth", g.transform);
            Part(PrimitiveType.Cube, gold, new Vector3(0f, 0.82f, 0f),
                new Vector3(0.84f, 0.05f, 0.05f), "BottomBar", g.transform);
        }
    }
}
