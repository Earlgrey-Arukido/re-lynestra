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
        public List<Transform> fingerBases = new List<Transform>();
        public List<Transform> fingerTips = new List<Transform>();
        public Transform thumbBase;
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
        blackMetal.SetFloat("_Metallic", 0.75f);
        blackMetal.SetFloat("_Glossiness", 0.55f);
        Material crimson = MakeMaterial(new Color(0.55f, 0.07f, 0.12f));
        Material gold = MakeMaterial(new Color(0.8f, 0.62f, 0.28f));
        gold.SetFloat("_Metallic", 0.9f);
        gold.SetFloat("_Glossiness", 0.7f);

        var hand = new GauntletHand();
        var root = new GameObject(name);
        hand.root = root.transform;
        float side = isLeft ? 1f : -1f;

        // 手のひら＋甲プレート＋カフ
        AddBox(hand.root, "Palm", Vector3.zero, new Vector3(0.085f, 0.035f, 0.1f), blackMetal);
        AddBox(hand.root, "KnucklePlate", new Vector3(0f, 0.022f, 0.03f),
            new Vector3(0.09f, 0.018f, 0.05f), blackMetal);
        AddBox(hand.root, "CrimsonTrim", new Vector3(0f, 0.032f, 0.03f),
            new Vector3(0.092f, 0.006f, 0.012f), crimson);
        var cuff = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cuff.name = "Cuff";
        DestroyImmediate(cuff.GetComponent<Collider>());
        cuff.transform.SetParent(hand.root, false);
        cuff.transform.localPosition = new Vector3(0f, 0f, -0.085f);
        cuff.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        cuff.transform.localScale = new Vector3(0.105f, 0.045f, 0.105f);
        cuff.GetComponent<Renderer>().material = blackMetal;
        var cuffTrim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cuffTrim.name = "CuffTrim";
        DestroyImmediate(cuffTrim.GetComponent<Collider>());
        cuffTrim.transform.SetParent(hand.root, false);
        cuffTrim.transform.localPosition = new Vector3(0f, 0f, -0.115f);
        cuffTrim.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        cuffTrim.transform.localScale = new Vector3(0.11f, 0.012f, 0.11f);
        cuffTrim.GetComponent<Renderer>().material = gold;

        // 指4本（2関節）
        float[] fingerX = { -0.033f, -0.011f, 0.011f, 0.033f };
        float[] fingerLen = { 0.042f, 0.048f, 0.045f, 0.036f };
        for (int i = 0; i < 4; i++)
        {
            var baseJoint = new GameObject("Finger" + i);
            baseJoint.transform.SetParent(hand.root, false);
            baseJoint.transform.localPosition = new Vector3(fingerX[i] * side, 0f, 0.05f);
            AddBox(baseJoint.transform, "Seg1", new Vector3(0f, 0f, fingerLen[i] / 2f),
                new Vector3(0.018f, 0.02f, fingerLen[i]), blackMetal);
            var tipJoint = new GameObject("FingerTip" + i);
            tipJoint.transform.SetParent(baseJoint.transform, false);
            tipJoint.transform.localPosition = new Vector3(0f, 0f, fingerLen[i]);
            AddBox(tipJoint.transform, "Seg2", new Vector3(0f, 0f, fingerLen[i] * 0.35f),
                new Vector3(0.016f, 0.018f, fingerLen[i] * 0.7f), blackMetal);
            // 爪（金）
            AddBox(tipJoint.transform, "Claw", new Vector3(0f, 0.004f, fingerLen[i] * 0.78f),
                new Vector3(0.014f, 0.008f, 0.018f), gold);
            hand.fingerBases.Add(baseJoint.transform);
            hand.fingerTips.Add(tipJoint.transform);
        }

        // 親指
        var thumb = new GameObject("Thumb");
        thumb.transform.SetParent(hand.root, false);
        thumb.transform.localPosition = new Vector3(0.045f * side, -0.005f, 0.015f);
        thumb.transform.localRotation = Quaternion.Euler(0f, 40f * side, 0f);
        AddBox(thumb.transform, "ThumbSeg1", new Vector3(0f, 0f, 0.02f),
            new Vector3(0.02f, 0.022f, 0.04f), blackMetal);
        var thumbTip = new GameObject("ThumbTip");
        thumbTip.transform.SetParent(thumb.transform, false);
        thumbTip.transform.localPosition = new Vector3(0f, 0f, 0.04f);
        AddBox(thumbTip.transform, "ThumbSeg2", new Vector3(0f, 0f, 0.014f),
            new Vector3(0.018f, 0.02f, 0.028f), blackMetal);
        hand.thumbBase = thumb.transform;
        hand.thumbTip = thumbTip.transform;

        return hand;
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
            hand.fingerBases[i].localRotation = Quaternion.Euler(c * 75f, 0f, 0f);
            hand.fingerTips[i].localRotation = Quaternion.Euler(c * 85f, 0f, 0f);
        }
        float side = node == XRNode.LeftHand ? 1f : -1f;
        hand.thumbBase.localRotation = Quaternion.Euler(hand.curl * 35f, 40f * side - hand.curl * 25f * side, 0f);
        hand.thumbTip.localRotation = Quaternion.Euler(hand.curl * 55f, 0f, 0f);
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
