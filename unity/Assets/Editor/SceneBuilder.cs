using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ReLynestra.Player;
using ReLynestra.World;
using ReLynestra.Combat;
using ReLynestra.Enemy;
using ReLynestra.UI;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs;

namespace ReLynestra.EditorTools
{
    /// <summary>Re:Lynestra メインシーンを構築する（メニュー: ReLynestra > Build Main Scene）</summary>
    public static class SceneBuilder
    {
        [MenuItem("ReLynestra/Build Main Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 照明
            var sun = new GameObject("Directional Light");
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.25f;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // XR Origin（XRI Starter Assets）
            string[] guids = AssetDatabase.FindAssets("XR Origin (XR Rig) t:Prefab");
            GameObject rig = null;
            if (guids.Length > 0)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    AssetDatabase.GUIDToAssetPath(guids[0]));
                rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                rig.name = "XR Origin (XR Rig)";
            }
            else
            {
                rig = new GameObject("XR Origin (XR Rig)");
                var cam = new GameObject("Main Camera");
                cam.AddComponent<Camera>();
                cam.tag = "MainCamera";
                cam.transform.SetParent(rig.transform);
                cam.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            }
            rig.transform.position = new Vector3(0f, 0f, -16f);
            rig.AddComponent<PlayerStatus>();
            var cc = rig.GetComponent<CharacterController>() ?? rig.AddComponent<CharacterController>();
            cc.radius = 0.3f;
            cc.height = 1.7f;
            cc.center = new Vector3(0, 0.85f, 0);
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 50f;
            rig.AddComponent<Locomotion>();
            rig.AddComponent<AvatarPlaceholder>();
            rig.AddComponent<HandGloves>();
            rig.AddComponent<GuardInput>();
            // XRI標準の移動/ターン/テレポートは無効化（自前Locomotionと競合するため）
            foreach (var behaviour in rig.GetComponentsInChildren<MonoBehaviour>(true))
            {
                string n = behaviour.GetType().Name;
                if (n.Contains("MoveProvider") || n.Contains("TurnProvider") ||
                    n.Contains("TeleportationProvider") || n.Contains("TeleportationArea") ||
                    n.Contains("TeleportationAnchor"))
                    behaviour.enabled = false;
            }

            // 地面
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = new Vector3(0f, -0.08f, 60f);
            ground.transform.localScale = new Vector3(30f, 1f, 30f);
            var groundMat = new Material(Shader.Find("Standard"));
            groundMat.color = new Color(0.32f, 0.42f, 0.28f);
            ground.GetComponent<Renderer>().material = groundMat;

            // XRI入力アクションを有効化（これがないと頭・手が固定される）
            string[] actionGuids = AssetDatabase.FindAssets("XRI Default Input Actions t:InputActionAsset");
            if (actionGuids.Length > 0)
            {
                var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                    AssetDatabase.GUIDToAssetPath(actionGuids[0]));
                var manager = rig.AddComponent<InputActionManager>();
                manager.actionAssets = new System.Collections.Generic.List<InputActionAsset> { actions };
            }

            LobbyBuilder.Build();
            // チュートリアルエリアはプロトタイプ完全流用（Prefab化された実物）
            var protoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/PrototypeTutorial.prefab");
            if (protoPrefab != null)
            {
                var protoInstance = (GameObject)PrefabUtility.InstantiatePrefab(protoPrefab);
                // ダミー部品をピボットへ付け替えるため、Prefabインスタンスを展開する
                PrefabUtility.UnpackPrefabInstance(protoInstance,
                    PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            }
            KatanaObject.Build(new Vector3(0f, 1.32f, -14.3f), Quaternion.Euler(0f, 90f, 0f));
            var combat = new GameObject("CombatHitSystem");
            combat.AddComponent<CombatHitSystem>();
            combat.AddComponent<KatanaSkills>();
            combat.AddComponent<Sheath>();
            var audio = new GameObject("AudioManager");
            audio.AddComponent<ReLynestra.Audio.AudioManager>();

            var hud = new GameObject("Hud");
            hud.AddComponent<Hud>();
            // チュートリアル用ダミー（プロトタイプの的の位置に3体、動かない）
            combat.AddComponent<KatanaController>();
            var guideObj = new GameObject("TutorialGuide");
            guideObj.AddComponent<TutorialGuide>();
            ReLynestra.World.TrainingPortals.Build();
            ReLynestra.World.TutorialDetails.Build();
            var lobbyRootTx = GameObject.Find("Lobby");
            if (lobbyRootTx != null) lobbyRootTx.AddComponent<ReLynestra.World.HallTexturePass>();
            var tutRootTx = GameObject.Find("PrototypeTutorial");
            if (tutRootTx != null) tutRootTx.AddComponent<ReLynestra.World.HallTexturePass>();
            var dummyHps = new[] { 200f, 1000f, 10000f };
            int dummyIndex = 0;
            foreach (var pos in new[]
                     {
                         new Vector3(0f, 0f, -3.5f),
                         new Vector3(-3.2f, 0f, 3f),
                         new Vector3(3.2f, 0f, 3f),
                     })
            {
                int dummyLevel = dummyIndex + 1;
                float dummyHp = dummyHps[dummyIndex];
                dummyIndex++;
                // 見た目は取り込んだプロトタイプの藁ダミー。当たり判定だけ置く
                var anchor = new GameObject("DummyAnchor");
                anchor.transform.position = pos;
                var rogue = anchor.AddComponent<WretchedRogue>();
                rogue.Init(false);
                rogue.SetPassive(dummyHp);
                anchor.AddComponent<TargetDummy>();
                var reaction = anchor.AddComponent<DummyReaction>();
                reaction.Level = dummyLevel;
                // ダミーは部品がバラバラの兄弟オブジェクトなので、土台位置に
                // ピボットを作り、近くの部品を全部その下に集めて一体で傾けられるようにする
                var tutorialRoot = GameObject.Find("PrototypeTutorial");
                var pivot = new GameObject("DummyVisual");
                pivot.transform.position = pos;
                int moved = 0;
                if (tutorialRoot != null)
                {
                    var parts = new System.Collections.Generic.List<Transform>();
                    foreach (var t in tutorialRoot.GetComponentsInChildren<Transform>(true))
                    {
                        var r = t.GetComponent<Renderer>();
                        if (r == null) continue;
                        Bounds b = r.bounds;
                        if (b.size.x > 2.5f || b.size.y > 2.5f || b.size.z > 2.5f) continue;
                        float d = Vector3.Distance(
                            new Vector3(b.center.x, 0f, b.center.z),
                            new Vector3(pos.x, 0f, pos.z));
                        if (d < 0.85f) parts.Add(t);
                    }
                    foreach (var t in parts)
                    {
                        bool nested = false;
                        foreach (var o in parts)
                            if (o != t && t.IsChildOf(o)) { nested = true; break; }
                        if (nested) continue;
                        t.SetParent(pivot.transform, true);
                        moved++;
                    }
                }
                reaction.visual = pivot.transform;
                Debug.Log($"[Build] dummy pivot for anchor {pos}: moved={moved}");
            }

            EditorSceneManager.SaveScene(scene, "Assets/Main.unity");
            Debug.Log("[ReLynestra] Main scene built.");
        }
    }
}
