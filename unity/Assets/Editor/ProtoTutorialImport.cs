using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ReLynestra.EditorTools
{
    /// <summary>
    /// プロトタイプの Atmosphere.unity からチュートリアルエリア（z=-22〜16）の
    /// 静的ジオメトリだけを Main シーンへ取り込む（完全流用のための移行ツール）。
    /// プロトタイプ側スクリプトは持ち込まず、見た目（メッシュ・材質・文字）だけを複製する。
    /// </summary>
    public static class ProtoTutorialImport
    {
        [MenuItem("ReLynestra/Import Prototype Tutorial")]
        public static void Import()
        {
            var main = EditorSceneManager.GetActiveScene();
            var proto = EditorSceneManager.OpenScene(
                "Assets/ProtoAtmosphere.unity", OpenSceneMode.Additive);

            var root = new GameObject("PrototypeTutorial");
            int copied = 0;
            var report = new List<string>();

            foreach (var sceneRoot in proto.GetRootGameObjects())
            {
                CopyRecursive(sceneRoot.transform, root.transform, report, ref copied);
            }

            EditorSceneManager.CloseScene(proto, true);
            EditorSceneManager.MarkSceneDirty(main);
            EditorSceneManager.SaveScene(main);
            Debug.Log($"[ProtoImport] copied={copied}");
            foreach (var line in report) Debug.Log("[ProtoImport] " + line);
        }

        [MenuItem("ReLynestra/Report Prototype Katana")]
        public static void ReportKatana()
        {
            var proto = EditorSceneManager.OpenScene(
                "Assets/ProtoAtmosphere.unity", OpenSceneMode.Additive);
            foreach (var rootObj in proto.GetRootGameObjects())
                ReportRecursive(rootObj.transform);
            EditorSceneManager.CloseScene(proto, true);
        }

        private static void ReportRecursive(Transform t)
        {
            if (t.name == "Katana" || t.name == "Pedestal")
                Debug.Log($"[ProtoImport] {t.name} pos={t.position} rot={t.rotation.eulerAngles} scale={t.lossyScale}");
            for (int i = 0; i < t.childCount; i++) ReportRecursive(t.GetChild(i));
        }

        [MenuItem("ReLynestra/Save PrototypeTutorial as Prefab")]
        public static void SavePrefab()
        {
            var root = GameObject.Find("PrototypeTutorial");
            if (root == null) { Debug.LogWarning("[ProtoImport] not found"); return; }
            PrefabUtility.SaveAsPrefabAsset(root, "Assets/PrototypeTutorial.prefab");
            Debug.Log("[ProtoImport] prefab saved");
        }

        private static void CopyRecursive(Transform src, Transform parent,
            List<string> report, ref int copied)
        {
            Vector3 wp = src.position;
            bool inArea = wp.z >= -22f && wp.z <= 16f;
            string n = src.name;
            if (n.Contains("Dummy") || n.Contains("Pedestal") || n.Contains("Katana")
                || n.Contains("Spawn") || n.Contains("Tutorial"))
                report.Add($"{n} @ {wp}");

            // ダミーと刀はRe側の実物を使うので静的コピーは除外
            if (n.StartsWith("TargetDummy") || n == "Katana") return;

            // XR系・ライト・カメラは持ち込まない
            if (src.GetComponent<Camera>() != null
                || src.GetComponent<Light>() != null
                || n.Contains("XR Origin") || n.Contains("XR Interaction"))
                return;

            Transform dst = parent;
            var mf = src.GetComponent<MeshFilter>();
            var mr = src.GetComponent<MeshRenderer>();
            var tm = src.GetComponent<TextMesh>();
            if (inArea && (mf != null || tm != null))
            {
                var go = new GameObject(n);
                go.transform.SetParent(parent);
                go.transform.position = wp;
                go.transform.rotation = src.rotation;
                go.transform.localScale = src.lossyScale;
                if (mf != null)
                {
                    var nf = go.AddComponent<MeshFilter>();
                    nf.sharedMesh = mf.sharedMesh;
                    var nr = go.AddComponent<MeshRenderer>();
                    if (mr != null) nr.sharedMaterials = mr.sharedMaterials;
                    var col = src.GetComponent<Collider>();
                    if (col is BoxCollider bc)
                    {
                        var nc = go.AddComponent<BoxCollider>();
                        nc.center = bc.center; nc.size = bc.size;
                    }
                    else if (col is MeshCollider mc)
                    {
                        var nc = go.AddComponent<MeshCollider>();
                        nc.sharedMesh = mc.sharedMesh;
                    }
                }
                if (tm != null)
                {
                    var nt = go.AddComponent<TextMesh>();
                    nt.text = tm.text;
                    nt.font = tm.font;
                    nt.fontSize = tm.fontSize;
                    nt.characterSize = tm.characterSize;
                    nt.anchor = tm.anchor;
                    nt.color = tm.color;
                    var sr = src.GetComponent<MeshRenderer>();
                    var nr2 = go.GetComponent<MeshRenderer>();
                    if (sr != null && nr2 != null) nr2.sharedMaterial = sr.sharedMaterial;
                }
                copied++;
                dst = go.transform;
            }

            for (int i = 0; i < src.childCount; i++)
                CopyRecursive(src.GetChild(i), dst, report, ref copied);
        }
    }
}
