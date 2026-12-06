using UnityEngine;
using UnityEngine.XR;

namespace ReLynestra.Combat
{
    /// <summary>
    /// 刀オブジェクト：グリップで掴む。掴んだら手の姿勢に追従し、
    /// 刃の向きは真っ直ぐ固定（自由なのは持つ角度だけ）。
    /// 振り速度を測って斬撃判定の土台にする。
    /// </summary>
    public class KatanaObject : MonoBehaviour
    {
        public float grabDistance = 0.35f;
        public float minSwingSpeed = 2.5f;

        private Transform heldBy;          // 掴んでいる手（null=置いてある）
        private Vector3 lastTipPos;
        private Vector3 lastTipWorld;
        private float swingCooldown;

        public bool IsHeld => heldBy != null;
        public XRNode HeldNode { get; private set; } = XRNode.RightHand;
        public float TipSpeed { get; private set; }

        private Transform Tip => transform.Find("Tip");

        public static GameObject Build(Vector3 position, Quaternion rotation = default)
        {
            var root = new GameObject("Katana");
            root.transform.position = position;
            root.transform.rotation = rotation == default
                ? Quaternion.identity : rotation;

            Material Flat(Color c, float metallic = 0f, float gloss = 0.5f)
            {
                var m = new Material(Shader.Find("Standard"));
                m.color = c;
                m.SetFloat("_Metallic", metallic);
                m.SetFloat("_Glossiness", gloss);
                return m;
            }

            GameObject Part(string name, PrimitiveType type, Vector3 pos, Vector3 scale,
                Material mat, Transform parent = null)
            {
                var go = GameObject.CreatePrimitive(type);
                go.name = name;
                go.transform.SetParent(parent != null ? parent : root.transform);
                go.transform.localPosition = pos;
                go.transform.localScale = scale;
                go.GetComponent<Renderer>().material = mat;
                Object.DestroyImmediate(go.GetComponent<Collider>());
                return go;
            }

            var steel = Flat(new Color(0.52f, 0.55f, 0.60f), 1.0f, 0.62f);
            steel.SetInt("_Cull", 0); // 両面表示（保険）
            steel.SetTexture("_MetallicGlossMap",
                ReLynestra.Effects.EnvLighting.MakeSteelRoughness());
            steel.SetFloat("_GlossMapScale", 1.0f);
            var steelDark = Flat(new Color(0.45f, 0.48f, 0.55f), 0.85f, 0.6f);
            var edgeMat = Flat(new Color(0.96f, 0.98f, 1f), 0.9f, 0.95f);
            var hamonMat = Flat(new Color(0.92f, 0.95f, 1f), 0.4f, 0.7f);
            hamonMat.EnableKeyword("_EMISSION");
            hamonMat.SetColor("_EmissionColor", new Color(0.25f, 0.3f, 0.4f));
            var brass = Flat(new Color(0.72f, 0.55f, 0.22f), 0.85f, 0.65f);
            var gold = Flat(new Color(0.88f, 0.68f, 0.26f), 0.9f, 0.75f);
            var ironDark = Flat(new Color(0.16f, 0.15f, 0.17f), 0.8f, 0.45f);
            var wrapMat = Flat(new Color(0.07f, 0.08f, 0.15f), 0.1f, 0.35f);
            var coreMat = Flat(new Color(0.05f, 0.05f, 0.07f), 0.2f, 0.3f);

            // ===== 刃（六角断面＋切先のカスタムメッシュ、+Zへ真っ直ぐ）=====
            var bladeGroup = new GameObject("Blade");
            bladeGroup.transform.SetParent(root.transform, false);
            var bladeGo = new GameObject("BladeMesh");
            bladeGo.transform.SetParent(bladeGroup.transform, false);
            var bladeMesh = BuildBladeMesh();
            bladeGo.AddComponent<MeshFilter>().sharedMesh = bladeMesh;
            bladeGo.AddComponent<MeshRenderer>().material = steel;

            // 刃先の明るい帯（刃の断面の内側に収まる細さ）
            Part("Edge", PrimitiveType.Cube, new Vector3(0, -0.0228f, 0.40f),
                new Vector3(0.0011f, 0.0022f, 0.66f), edgeMat, bladeGroup.transform);
            // 樋は帯状パーツだと棒に見えるので付けない（溝は陰影で表現）
            // 刃文（波状の明るい帯、両面に小片を並べる）
            // 刃の断面は刃先に向けて細くなるので、面の実際のxに貼る
            for (int i = 0; i < 16; i++)
            {
                float z = 0.10f + i * 0.038f;
                float tz = Mathf.Lerp(0.0095f, 0.0065f, (z - 0.06f) / 0.715f);
                float hh = Mathf.Lerp(0.048f, 0.040f, (z - 0.06f) / 0.715f);
                float y = -0.10f * hh + Mathf.Sin(i * 1.35f) * 0.0018f;
                // 断面P1(-0.18h, 0.30t)→P2(0.12h, 0.50t)区間の面のx
                float frac = Mathf.Clamp01((y / hh + 0.18f) / 0.30f);
                float xf = (0.30f + 0.20f * frac) * tz;
                foreach (float sx in new[] { -1f, 1f })
                {
                    var h = Part("Hamon", PrimitiveType.Cube,
                        new Vector3(sx * (xf - 0.0002f), y, z),
                        new Vector3(0.0007f, 0.005f, 0.034f), hamonMat, bladeGroup.transform);
                    h.transform.localRotation = Quaternion.Euler(
                        Mathf.Sin(i * 1.35f + 0.6f) * 18f, 0f, 0f);
                }
            }
            // 鎺（ハバキ）
            var habaki = Part("Habaki", PrimitiveType.Cylinder, new Vector3(0, 0, 0.082f),
                new Vector3(0.030f, 0.020f, 0.042f), brass, bladeGroup.transform);
            habaki.transform.localRotation = Quaternion.Euler(90f, 0, 0);

            // ===== 鍔まわり =====
            var tsuba = Part("Guard", PrimitiveType.Cylinder, new Vector3(0, 0, 0.052f),
                new Vector3(0.118f, 0.009f, 0.118f), ironDark);
            tsuba.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            var tsubaRim = Part("GuardRim", PrimitiveType.Cylinder, new Vector3(0, 0, 0.052f),
                new Vector3(0.124f, 0.005f, 0.124f), gold);
            tsubaRim.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            var tsubaCore = Part("GuardCore", PrimitiveType.Cylinder, new Vector3(0, 0, 0.058f),
                new Vector3(0.055f, 0.011f, 0.055f), brass);
            tsubaCore.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            foreach (float sz in new[] { -1f, 1f })
            {
                var seppa = Part("Seppa", PrimitiveType.Cylinder, new Vector3(0, 0, 0.052f + sz * 0.008f),
                    new Vector3(0.052f, 0.003f, 0.052f), gold);
                seppa.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            }

            // ===== 柄 =====
            var grip = Part("Grip", PrimitiveType.Cylinder, new Vector3(0, 0, -0.085f),
                new Vector3(0.033f, 0.135f, 0.033f), coreMat);
            grip.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            // 柄巻き（菱形の交差バンド）
            for (int i = 0; i < 9; i++)
            {
                float z = -0.185f + i * 0.024f;
                foreach (float tilt in new[] { 38f, -38f })
                {
                    var band = Part("Wrap", PrimitiveType.Cube, new Vector3(0, 0, z),
                        new Vector3(0.0375f, 0.0125f, 0.0075f), wrapMat);
                    band.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
                }
                // 鮫皮の粒（小さな明るい点）
                Part("Same", PrimitiveType.Sphere, new Vector3(0, 0.0175f, z + 0.012f),
                    new Vector3(0.006f, 0.003f, 0.006f), hamonMat);
            }
            // 目貫（両側の金飾り）
            foreach (float sx in new[] { -1f, 1f })
                Part("Menuki", PrimitiveType.Sphere, new Vector3(sx * 0.0175f, 0, -0.085f),
                    new Vector3(0.004f, 0.012f, 0.020f), gold);
            // 縁（フチ）と頭（カシラ）
            var fuchi = Part("Fuchi", PrimitiveType.Cylinder, new Vector3(0, 0, 0.032f),
                new Vector3(0.037f, 0.014f, 0.037f), brass);
            fuchi.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            Part("Kashira", PrimitiveType.Sphere, new Vector3(0, 0, -0.222f),
                new Vector3(0.036f, 0.036f, 0.020f), brass);

            var tip = new GameObject("Tip");
            tip.transform.SetParent(root.transform);
            tip.transform.localPosition = new Vector3(0, 0, 0.80f);

            root.AddComponent<KatanaObject>();
            return root;
        }

        // 六角断面の刃メッシュ（鎬造り）。根元z=0.06→切先z=0.80
        private static Mesh BuildBladeMesh()
        {
            int stations = 12;
            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();

            Vector3[] Ring(float z, float h, float t, float edgeLift, float shrink)
            {
                float y0 = -h / 2f + edgeLift;
                return new[]
                {
                    new Vector3(0f, y0, z),
                    new Vector3(0.30f * t * shrink, -0.18f * h + edgeLift * 0.5f, z),
                    new Vector3(0.50f * t * shrink, 0.12f * h, z),
                    new Vector3(0.34f * t * shrink, 0.50f * h, z),
                    new Vector3(-0.34f * t * shrink, 0.50f * h, z),
                    new Vector3(-0.50f * t * shrink, 0.12f * h, z),
                    new Vector3(-0.30f * t * shrink, -0.18f * h + edgeLift * 0.5f, z),
                };
            }

            var rings = new System.Collections.Generic.List<Vector3[]>();
            for (int i = 0; i <= stations; i++)
            {
                float f = (float)i / stations;
                float z = Mathf.Lerp(0.06f, 0.775f, f);
                float h = Mathf.Lerp(0.048f, 0.040f, f);
                float t = Mathf.Lerp(0.0095f, 0.0065f, f);
                float lift = f > 0.86f ? (f - 0.86f) / 0.14f * 0.020f : 0f;
                rings.Add(Ring(z, h, t, lift, 1f));
            }
            // 切先（キッサキ）：縮小リング＋先端点
            rings.Add(Ring(0.795f, 0.030f, 0.0045f, 0.020f, 0.8f));
            foreach (var ring in rings)
                foreach (var v in ring) verts.Add(v);
            int tipIndex = verts.Count;
            verts.Add(new Vector3(0f, 0.004f, 0.815f));

            int sides = 7;
            for (int i = 0; i < rings.Count - 1; i++)
            {
                int a = i * sides, b = (i + 1) * sides;
                for (int j = 0; j < sides; j++)
                {
                    int j2 = (j + 1) % sides;
                    tris.Add(a + j); tris.Add(b + j2); tris.Add(b + j);
                    tris.Add(a + j); tris.Add(a + j2); tris.Add(b + j2);
                }
            }
            int last = (rings.Count - 1) * sides;
            for (int j = 0; j < sides; j++)
            {
                int j2 = (j + 1) % sides;
                tris.Add(last + j); tris.Add(last + j2); tris.Add(tipIndex);
            }
            // 根元の蓋
            for (int j = 1; j < sides - 1; j++)
            {
                tris.Add(0); tris.Add(j + 1); tris.Add(j);
            }

            var mesh = new Mesh { name = "KatanaBlade" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static bool GripPressed(XRNode node)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            return device.isValid &&
                   device.TryGetFeatureValue(CommonUsages.gripButton, out bool pressed) && pressed;
        }

        private void Update()
        {
            swingCooldown -= Time.deltaTime;

            if (heldBy == null)
            {
                // 近くの手でグリップ → 掴む
                foreach (var node in new[] { XRNode.RightHand, XRNode.LeftHand })
                {
                    var device = InputDevices.GetDeviceAtXRNode(node);
                    if (!device.isValid) continue;
                    if (!device.TryGetFeatureValue(CommonUsages.devicePosition, out var pos)) continue;
                    // デバイス座標はXR Origin基準。親（シーン直下）前提で近似比較
                    var origin = FindObjectOfType<Unity.XR.CoreUtils.XROrigin>();
                    var worldPos = origin != null
                        ? origin.transform.TransformPoint(pos) : pos;
                    bool nearBand = Sheath.Instance != null
                        && Vector3.Distance(worldPos, Sheath.Instance.BandPosition) <= 0.28f;
                    if (!nearBand
                        && Vector3.Distance(worldPos, transform.position) < grabDistance &&
                        GripPressed(node))
                    {
                        heldBy = FindHandTransform(node);
                        if (heldBy != null)
                        {
                            HeldNode = node;
                            break;
                        }
                    }
                }
            }
            else
            {
                // 手に追従。刃は手の前方へ真っ直ぐ
                transform.position = heldBy.position;
                transform.rotation = heldBy.rotation;

                var node = heldBy.name.Contains("Left") ? XRNode.LeftHand : XRNode.RightHand;
                if (!GripPressed(node)) heldBy = null;
            }

            // 刃先速度：XR Origin基準の相対速度で測る
            // （歩行や旋回で体ごと動いた分は「振り」に数えない）
            if (Tip != null)
            {
                var origin = FindObjectOfType<Unity.XR.CoreUtils.XROrigin>();
                Vector3 tipNow = origin != null
                    ? origin.transform.InverseTransformPoint(Tip.position)
                    : Tip.position;
                TipSpeed = Vector3.Distance(tipNow, lastTipPos) / Mathf.Max(Time.deltaTime, 0.001f);
                lastTipPos = tipNow;
                lastTipWorld = Tip.position;
                if (IsHeld && TipSpeed > minSwingSpeed && swingCooldown <= 0f)
                {
                    swingCooldown = 0.35f;
                    Audio.AudioManager.PlaySwing();
                    bool iaido = Sheath.Instance != null && Sheath.Instance.IaidoArmed;
                    if (iaido)
                    {
                        // 抜刀斬りだけ大きめの水色の弧（本家で未確認のため独自演出）
                        var mid = transform.position + transform.forward * 0.45f;
                        Effects.SlashEffects.SpawnSlash(mid,
                            Tip.position - lastTipWorld,
                            new Color(0.55f, 0.8f, 1f, 0.9f), 1.5f);
                        Audio.AudioManager.PlayIaido();
                    }
                }
            }
        }

        /// <summary>納刀中は刃を隠す（鞘と軸がずれても貫通して見えない）</summary>
        public void SetBladeVisible(bool visible)
        {
            var part = transform.Find("Blade");
            if (part == null) return;
            foreach (var r in part.GetComponentsInChildren<Renderer>(true))
                r.enabled = visible;
        }

        /// <summary>鞘側から抜刀させるための強制掴み</summary>
        public bool ForceGrab(XRNode node)
        {
            var hand = FindHandTransform(node);
            if (hand == null) return false;
            heldBy = hand;
            HeldNode = node;
            return true;
        }

        private static Transform FindHandTransform(XRNode node)
        {
            var origin = FindObjectOfType<Unity.XR.CoreUtils.XROrigin>();
            if (origin == null) return null;
            string keyword = node == XRNode.LeftHand ? "Left" : "Right";
            foreach (var t in origin.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.Contains(keyword) && t.name.Contains("Controller"))
                    return t;
            }
            return null;
        }
    }
}
