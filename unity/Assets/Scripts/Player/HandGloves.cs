using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace ReLynestra.Player
{
    /// <summary>
    /// 黒い騎士の篭手（指が曲がる）。プロトタイプから流用（2026-12-06 本人許可）。
    /// グリップで中指〜小指、トリガーで人差し指、親指はグリップ連動。
    /// XR Origin に付ける。
    /// </summary>
    public class HandGloves : MonoBehaviour
    {
        private GauntletHand leftGauntlet;
        private GauntletHand rightGauntlet;

    private class GauntletHand
    {
        public Transform root;
        public Transform wrist;
        public bool isLeft;
        public List<Transform> fingerBases = new List<Transform>();
        public List<Transform> fingerMids = new List<Transform>();
        public List<Transform> fingerTips = new List<Transform>();
        public Transform thumbBase;
        public Transform thumbMid;
        public Transform thumbTip;
        public float curl;
        public float indexCurl;
    }


        private void Start()
        {
            HideControllerVisuals();
            leftGauntlet = BuildGauntlet("GauntletL", true);
            rightGauntlet = BuildGauntlet("GauntletR", false);
        }

    private GauntletHand BuildGauntlet(string name, bool isLeft)
    {
        Material blackMetal = MakeMaterial(new Color(0.13f, 0.13f, 0.16f));
        blackMetal.SetFloat("_Metallic", 0.8f);
        blackMetal.SetFloat("_Glossiness", 0.6f);
        Material darkSteel = MakeMaterial(new Color(0.20f, 0.20f, 0.24f));
        darkSteel.SetFloat("_Metallic", 0.85f);
        darkSteel.SetFloat("_Glossiness", 0.65f);
        Material crimson = MakeMaterial(new Color(0.55f, 0.07f, 0.12f));
        crimson.SetFloat("_Metallic", 0.3f);
        crimson.SetFloat("_Glossiness", 0.5f);
        Material gemMat = MakeMaterial(new Color(0.75f, 0.08f, 0.14f));
        gemMat.EnableKeyword("_EMISSION");
        gemMat.SetColor("_EmissionColor", new Color(0.55f, 0.03f, 0.06f) * 1.4f);
        Material gold = MakeMaterial(new Color(0.82f, 0.64f, 0.28f));
        gold.SetFloat("_Metallic", 0.95f);
        gold.SetFloat("_Glossiness", 0.75f);
        Material leather = MakeMaterial(new Color(0.16f, 0.10f, 0.07f));
        leather.SetFloat("_Glossiness", 0.25f);

        var hand = new GauntletHand();
        var root = new GameObject(name);
        hand.root = root.transform;
        float side = isLeft ? 1f : -1f;

        // 手首関節：手はここから体側へ少し曲がる
        var wrist = new GameObject("Wrist");
        wrist.transform.SetParent(hand.root, false);
        wrist.transform.localPosition = new Vector3(0f, 0f, -0.030f);
        hand.wrist = wrist.transform;
        hand.isLeft = isLeft;
        var core = new GameObject("HandCore");
        core.transform.SetParent(wrist.transform, false);
        core.transform.localPosition = new Vector3(0f, 0f, 0.030f);
        Transform H = core.transform; // 手本体の親

        // 手のひら（内側は革、外側は装甲）
        AddBox(H, "Palm", Vector3.zero, new Vector3(0.085f, 0.035f, 0.1f), blackMetal);
        AddBox(H, "PalmLeather", new Vector3(0f, -0.020f, 0f),
            new Vector3(0.078f, 0.008f, 0.094f), leather);
        AddBox(H, "PalmHeel", new Vector3(0f, -0.002f, -0.052f),
            new Vector3(0.080f, 0.032f, 0.02f), blackMetal);
        // 甲の重ねプレート（3枚のラメッラ）
        for (int i = 0; i < 3; i++)
        {
            float z = -0.018f + i * 0.026f;
            AddBox(H, "HandPlate" + i, new Vector3(0f, 0.021f + i * 0.0015f, z),
                new Vector3(0.088f - i * 0.004f, 0.010f, 0.030f), i == 1 ? darkSteel : blackMetal);
            AddBox(H, "PlateTrim" + i, new Vector3(0f, 0.027f + i * 0.0015f, z + 0.013f),
                new Vector3(0.088f - i * 0.004f, 0.004f, 0.005f), gold);
        }
        // 甲のクリムゾンジェム
        var gem = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        gem.name = "HandGem";
        DestroyImmediate(gem.GetComponent<Collider>());
        gem.transform.SetParent(H, false);
        gem.transform.localPosition = new Vector3(0f, 0.030f, 0.008f);
        gem.transform.localScale = new Vector3(0.020f, 0.010f, 0.026f);
        gem.GetComponent<Renderer>().material = gemMat;
        AddBox(H, "GemFrame", new Vector3(0f, 0.026f, 0.008f),
            new Vector3(0.026f, 0.006f, 0.032f), gold);
        // ナックルガード（4つの小スパイク）
        AddBox(H, "KnuckleBar", new Vector3(0f, 0.020f, 0.052f),
            new Vector3(0.086f, 0.014f, 0.012f), darkSteel);
        float[] kx = { -0.033f, -0.011f, 0.011f, 0.033f };
        foreach (float x in kx)
            AddCone(H, "KnuckleSpike", new Vector3(x * side, 0.030f, 0.052f),
                0.0055f, 0.016f, gold, Quaternion.Euler(90f, 0f, 0f));
        // 手首のラメッラ（3段）
        for (int i = 0; i < 3; i++)
        {
            var lame = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lame.name = "WristLame" + i;
            DestroyImmediate(lame.GetComponent<Collider>());
            lame.transform.SetParent(hand.root, false);
            lame.transform.localPosition = new Vector3(0f, 0f, -0.062f - i * 0.016f);
            lame.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            float r = 0.098f + i * 0.006f;
            lame.transform.localScale = new Vector3(r, 0.009f, r);
            lame.GetComponent<Renderer>().material = i == 1 ? darkSteel : blackMetal;
        }
        // カフ（末広がり＋金の縁）
        var cuff = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cuff.name = "Cuff";
        DestroyImmediate(cuff.GetComponent<Collider>());
        cuff.transform.SetParent(hand.root, false);
        cuff.transform.localPosition = new Vector3(0f, 0f, -0.105f);
        cuff.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        cuff.transform.localScale = new Vector3(0.118f, 0.030f, 0.118f);
        cuff.GetComponent<Renderer>().material = blackMetal;
        var cuffTrim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cuffTrim.name = "CuffTrim";
        DestroyImmediate(cuffTrim.GetComponent<Collider>());
        cuffTrim.transform.SetParent(hand.root, false);
        cuffTrim.transform.localPosition = new Vector3(0f, 0f, -0.122f);
        cuffTrim.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        cuffTrim.transform.localScale = new Vector3(0.124f, 0.010f, 0.124f);
        cuffTrim.GetComponent<Renderer>().material = gold;
        AddBox(hand.root, "CuffCrimson", new Vector3(0f, 0.045f, -0.105f),
            new Vector3(0.030f, 0.030f, 0.020f), crimson);

        // 指4本（3関節＋関節球＋装甲リッジ＋金の爪）
        float[] fingerX = { -0.033f, -0.011f, 0.011f, 0.033f };
        float[] fingerLen = { 0.042f, 0.048f, 0.045f, 0.036f };
        for (int i = 0; i < 4; i++)
        {
            float len = fingerLen[i];
            float l1 = len * 0.46f, l2 = len * 0.34f, l3 = len * 0.30f;
            var baseJoint = new GameObject("Finger" + i);
            baseJoint.transform.SetParent(H, false);
            baseJoint.transform.localPosition = new Vector3(fingerX[i] * side, 0f, 0.05f);
            AddJointBall(baseJoint.transform, 0.0105f, darkSteel);
            AddBox(baseJoint.transform, "Seg1", new Vector3(0f, 0f, l1 / 2f),
                new Vector3(0.018f, 0.020f, l1), blackMetal);
            AddBox(baseJoint.transform, "Seg1Plate", new Vector3(0f, 0.012f, l1 / 2f),
                new Vector3(0.019f, 0.006f, l1 * 0.8f), darkSteel);

            var midJoint = new GameObject("FingerMid" + i);
            midJoint.transform.SetParent(baseJoint.transform, false);
            midJoint.transform.localPosition = new Vector3(0f, 0f, l1);
            AddJointBall(midJoint.transform, 0.0095f, darkSteel);
            AddBox(midJoint.transform, "Seg2", new Vector3(0f, 0f, l2 / 2f),
                new Vector3(0.0165f, 0.018f, l2), blackMetal);
            AddBox(midJoint.transform, "Seg2Plate", new Vector3(0f, 0.011f, l2 / 2f),
                new Vector3(0.0175f, 0.005f, l2 * 0.8f), darkSteel);

            var tipJoint = new GameObject("FingerTip" + i);
            tipJoint.transform.SetParent(midJoint.transform, false);
            tipJoint.transform.localPosition = new Vector3(0f, 0f, l2);
            AddJointBall(tipJoint.transform, 0.0085f, darkSteel);
            AddBox(tipJoint.transform, "Seg3", new Vector3(0f, 0f, l3 / 2f),
                new Vector3(0.015f, 0.016f, l3), blackMetal);
            // 爪（金の円錐、少し下向き）
            AddCone(tipJoint.transform, "Claw", new Vector3(0f, 0.002f, l3 - 0.002f),
                0.0060f, 0.024f, gold, Quaternion.Euler(105f, 0f, 0f));
            hand.fingerBases.Add(baseJoint.transform);
            hand.fingerMids.Add(midJoint.transform);
            hand.fingerTips.Add(tipJoint.transform);
        }

        // 親指（3関節）
        var thumb = new GameObject("Thumb");
        thumb.transform.SetParent(H, false);
        thumb.transform.localPosition = new Vector3(0.045f * side, -0.005f, 0.015f);
        thumb.transform.localRotation = Quaternion.Euler(0f, 40f * side, 0f);
        AddJointBall(thumb.transform, 0.0115f, darkSteel);
        AddBox(thumb.transform, "ThumbSeg1", new Vector3(0f, 0f, 0.011f),
            new Vector3(0.020f, 0.022f, 0.022f), blackMetal);
        var thumbMid = new GameObject("ThumbMid");
        thumbMid.transform.SetParent(thumb.transform, false);
        thumbMid.transform.localPosition = new Vector3(0f, 0f, 0.022f);
        AddJointBall(thumbMid.transform, 0.0105f, darkSteel);
        AddBox(thumbMid.transform, "ThumbSeg2", new Vector3(0f, 0f, 0.009f),
            new Vector3(0.0185f, 0.020f, 0.018f), blackMetal);
        var thumbTip = new GameObject("ThumbTip");
        thumbTip.transform.SetParent(thumbMid.transform, false);
        thumbTip.transform.localPosition = new Vector3(0f, 0f, 0.018f);
        AddJointBall(thumbTip.transform, 0.0095f, darkSteel);
        AddBox(thumbTip.transform, "ThumbSeg3", new Vector3(0f, 0f, 0.008f),
            new Vector3(0.017f, 0.018f, 0.016f), blackMetal);
        AddCone(thumbTip.transform, "ThumbClaw", new Vector3(0f, 0.002f, 0.014f),
            0.0055f, 0.020f, gold, Quaternion.Euler(105f, 0f, 0f));
        hand.thumbBase = thumb.transform;
        hand.thumbMid = thumbMid.transform;
        hand.thumbTip = thumbTip.transform;

        return hand;
    }

    private static void AddJointBall(Transform parent, float radius, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Joint";
        DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localScale = Vector3.one * radius * 2f;
        go.GetComponent<Renderer>().material = mat;
    }

    private static void AddCone(Transform parent, string name, Vector3 pos,
        float radius, float height, Material mat, Quaternion rot)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = new Vector3(radius, radius, height);
        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = ConeMesh(radius, height);
        go.AddComponent<MeshRenderer>().material = mat;
    }

    private static Mesh coneCache;
    private static Mesh ConeMesh(float radius, float height)
    {
        // サイズ違いでも形は同じなので単位円錐を使い回し、スケールで調整する
        if (coneCache != null) return coneCache;
        int sides = 10;
        var verts = new System.Collections.Generic.List<Vector3>();
        var tris = new System.Collections.Generic.List<int>();
        verts.Add(new Vector3(0f, 0f, 1f)); // 先端（+Z）
        for (int i = 0; i < sides; i++)
        {
            float a = i / (float)sides * Mathf.PI * 2f;
            verts.Add(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f));
        }
        verts.Add(Vector3.zero); // 底の中心
        for (int i = 0; i < sides; i++)
        {
            int j = (i + 1) % sides;
            tris.Add(0); tris.Add(1 + j); tris.Add(1 + i);
            tris.Add(1 + i); tris.Add(1 + j); tris.Add(1 + sides);
        }
        var mesh = new Mesh { name = "UnitCone" };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        coneCache = mesh;
        return mesh;
    }


        private float hideTimer;

        // コントローラーモデルとテレポートのレイ／レティクルを隠す
        // （モデルは遅れて生成されるので定期的に再実行）
        private void HideControllerVisuals()
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.Contains("Controller")) continue;
                foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                    r.enabled = false;
                foreach (var behaviour in t.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    string n = behaviour.GetType().Name;
                    if (n.Contains("RayInteractor") || n.Contains("Teleport"))
                        behaviour.enabled = false;
                }
            }
        }

        private void LateUpdate()
        {
            hideTimer -= Time.deltaTime;
            if (hideTimer <= 0f)
            {
                hideTimer = 1f;
                HideControllerVisuals();
            }
            UpdateHand(leftGauntlet, XRNode.LeftHand);
            UpdateHand(rightGauntlet, XRNode.RightHand);
        }

    private void UpdateHand(GauntletHand hand, XRNode node)
    {
        if (hand == null) return;
        if (!TryGetHandPose(node, out Vector3 pos, out Quaternion rot)) return;
        float roll = node == XRNode.LeftHand ? 90f : -90f;
        hand.root.rotation = rot * Quaternion.Euler(90f, 0f, roll);
        // 手首：手本体をワールドのY軸まわりに体側へ20°向ける
        if (hand.wrist != null)
        {
            float ang = hand.isLeft ? -20f : 20f;
            hand.wrist.rotation =
                Quaternion.AngleAxis(ang, Vector3.up) * hand.root.rotation;
        }
        hand.root.position = pos - hand.root.forward * 0.07f;

        InputDevice device = InputDevices.GetDeviceAtXRNode(node);
        float grip = 0f, trigger = 0f;
        if (device.isValid)
        {
            device.TryGetFeatureValue(CommonUsages.grip, out grip);
            device.TryGetFeatureValue(CommonUsages.trigger, out trigger);
        }
        hand.curl = Mathf.Lerp(hand.curl, grip, Time.deltaTime * 18f);
        hand.indexCurl = Mathf.Lerp(hand.indexCurl, Mathf.Max(trigger, grip), Time.deltaTime * 18f);

        for (int i = 0; i < hand.fingerBases.Count; i++)
        {
            float c = i == 0 ? hand.indexCurl : hand.curl;
            hand.fingerBases[i].localRotation = Quaternion.Euler(c * 55f, 0f, 0f);
            hand.fingerMids[i].localRotation = Quaternion.Euler(c * 80f, 0f, 0f);
            hand.fingerTips[i].localRotation = Quaternion.Euler(c * 90f, 0f, 0f);
        }
        float side = node == XRNode.LeftHand ? 1f : -1f;
        hand.thumbBase.localRotation = Quaternion.Euler(hand.curl * 30f, 40f * side - hand.curl * 25f * side, 0f);
        hand.thumbMid.localRotation = Quaternion.Euler(hand.curl * 50f, 0f, 0f);
        hand.thumbTip.localRotation = Quaternion.Euler(hand.curl * 60f, 0f, 0f);
    }


    private bool TryGetHandPose(XRNode node, out Vector3 position, out Quaternion rotation)
    {
        position = Vector3.zero;
        rotation = Quaternion.identity;
        InputDevice device = InputDevices.GetDeviceAtXRNode(node);
        if (!device.isValid) return false;
        if (!device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 localPos)) return false;
        device.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion localRot);
        position = transform.TransformPoint(localPos);
        rotation = transform.rotation * localRot;
        return true;
    }

    private static void AddBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().material = mat;
    }


        private static Material MakeMaterial(Color color)
        {
            var mat = new Material(Shader.Find("Standard"));
            mat.color = color;
            return mat;
        }
    }
}
