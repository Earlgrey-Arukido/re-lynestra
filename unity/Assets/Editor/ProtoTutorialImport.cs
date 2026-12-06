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
            var old = GameObject.Find("PrototypeTutorial");
            if (old != null) Object.DestroyImmediate(old);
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

        [MenuItem("ReLynestra/Diagnose Blade")]
        public static void DiagnoseBlade()
        {
            var katana = GameObject.Find("Katana");
            if (katana == null) { Debug.Log("[Diag] Katana not found"); return; }
            var blade = katana.transform.Find("Blade");
            Debug.Log($"[Diag] Katana pos={katana.transform.position} rot={katana.transform.eulerAngles} scale={katana.transform.localScale}");
            if (blade == null) { Debug.Log("[Diag] Blade group missing"); return; }
            foreach (var r in blade.GetComponentsInChildren<Renderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>();
                string meshInfo = mf != null && mf.sharedMesh != null
                    ? $"verts={mf.sharedMesh.vertexCount} bounds={mf.sharedMesh.bounds}"
                    : "no-mesh";
                Debug.Log($"[Diag] {r.gameObject.name} enabled={r.enabled} active={r.gameObject.activeInHierarchy} mat={r.sharedMaterial?.name} {meshInfo}");
            }
            var sv = SceneView.lastActiveSceneView;
            if (sv != null) sv.LookAt(
                katana.transform.position + katana.transform.forward * 0.35f,
                katana.transform.rotation * Quaternion.Euler(15f, -90f, 0f), 0.55f);
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"Katana pos={katana.transform.position} rot={katana.transform.eulerAngles}");
            foreach (var r in katana.GetComponentsInChildren<Renderer>(true))
            {
                sb.AppendLine($"{r.gameObject.name} en={r.enabled} wb={r.bounds}");
            }
            System.IO.File.WriteAllText("Assets/diag.txt", sb.ToString());
        }

        [MenuItem("ReLynestra/Report Prototype Roots")]
        public static void ReportRoots()
        {
            var proto = EditorSceneManager.OpenScene(
                "Assets/ProtoAtmosphere.unity", OpenSceneMode.Additive);
            foreach (var rootObj in proto.GetRootGameObjects())
            {
                Debug.Log($"[ProtoRoots] {rootObj.name} @ {rootObj.transform.position} children={rootObj.transform.childCount}");
                if (rootObj.name == "LynestraHall")
                    for (int i = 0; i < rootObj.transform.childCount; i++)
                    {
                        var ch = rootObj.transform.GetChild(i);
                        Debug.Log($"[ProtoRoots]   - {ch.name} @ {ch.position} children={ch.childCount}");
                    }
            }
            EditorSceneManager.CloseScene(proto, true);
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
            bool inArea = true; // ホール全体を移す
            string n = src.name;
            if (n.Contains("Dummy") || n.Contains("Pedestal") || n.Contains("Katana")
                || n.Contains("Spawn") || n.Contains("Tutorial"))
                report.Add($"{n} @ {wp}");

            // 刀はRe側の実物を使うので静的コピーは除外（ダミーは移す）
            if (n == "Katana") return;

            // XR系・カメラは持ち込まない。ライトは複製する
            if (src.GetComponent<Camera>() != null
                || n.Contains("XR Origin") || n.Contains("XR Interaction"))
                return;
            var srcLight = src.GetComponent<Light>();
            if (srcLight != null && src.GetComponent<MeshFilter>() == null
                && src.GetComponent<TextMesh>() == null)
            {
                var lgo = new GameObject(n);
                lgo.transform.SetParent(parent);
                lgo.transform.position = wp;
                lgo.transform.rotation = src.rotation;
                var nl = lgo.AddComponent<Light>();
                nl.type = srcLight.type;
                nl.color = srcLight.color;
                nl.intensity = srcLight.intensity;
                nl.range = srcLight.range;
                copied++;
                return;
            }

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
        [MenuItem("ReLynestra/Diagnose Dummies")]
        public static void DiagnoseDummies()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var anchor in GameObject.FindObjectsOfType<Transform>())
            {
                if (!anchor.name.StartsWith("DummyAnchor")) continue;
                sb.AppendLine($"ANCHOR {anchor.name} pos={anchor.position}");
                var eb = anchor.GetComponent<ReLynestra.Enemy.EnemyBase>();
                if (eb != null) sb.AppendLine($"  HP {eb.Hp}/{eb.MaxHp}");
                var dr = anchor.GetComponent<ReLynestra.Enemy.DummyReaction>();
                var vis = dr != null ? dr.visual : null;
                sb.AppendLine($"  visual={(vis != null ? vis.name + " pos=" + vis.position : "NULL")}");
                if (vis != null)
                {
                    foreach (var r in vis.GetComponentsInChildren<Renderer>(true))
                    {
                        var b = r.bounds;
                        sb.AppendLine($"    part {r.gameObject.name} center={b.center} size={b.size}");
                    }
                }
            }
            System.IO.File.WriteAllText("Assets/diag-dummies.txt", sb.ToString());
            Debug.Log("[DiagDummies] written");
        }

    }
}
