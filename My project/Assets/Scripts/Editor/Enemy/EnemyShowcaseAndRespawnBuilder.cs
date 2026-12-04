using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using ProjectRac.Enemy;

namespace ProjectRac.Editor.Enemy
{
    public static class EnemyShowcaseAndRespawnBuilder
    {
        public const string GameScenePath = "Assets/Scenes/Game.unity";
        public const string ShowcaseScenePath = "Assets/Scenes/EnemyShowcase.unity";
        private const string ShowcaseCtrlDir = "Assets/Animations/Enemies/Showcase";
        private const string ShowcaseMatDir = "Assets/Materials/Props";

        [MenuItem("Tools/Fix Enemy Respawn Patrol Settings (Game.unity)")]
        public static void FixRespawnManagerInGameScene()
        {
            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            var mgr = Object.FindAnyObjectByType<EnemyRespawnManager>(FindObjectsInactive.Include);
            if (mgr != null)
            {
                var so = new SerializedObject(mgr);
                var delayProp = so.FindProperty("respawnDelay");
                if (delayProp != null) delayProp.floatValue = 20f;
                var killsProp = so.FindProperty("killsToUnlockRespawn");
                if (killsProp != null) killsProp.intValue = 1;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(mgr);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[EnemyShowcaseAndRespawnBuilder] EnemyRespawnManager atualizado em Game.unity (killsToUnlockRespawn=1, respawnDelay=20s).");
        }

        [MenuItem("Tools/Build Enemy Animation Showcase Scene")]
        public static void BuildEnemyShowcaseScene()
        {
            EnsureFolder("Assets/Animations/Enemies", "Showcase");
            EnsureFolder("Assets/Materials", "Props");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.58f, 1f);
            RenderSettings.fog = false;

            // Studio Floor Plane (70m x 20m) so all 3 enemy groups sit cleanly separated along X with zero background overlap!
            Material floorMat = GetOrCreateMat($"{ShowcaseMatDir}/Mat_ShowcaseFloor.mat", new Color(0.24f, 0.22f, 0.20f, 1f), 0.15f);
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Showcase_Floor";
            floor.transform.position = new Vector3(20f, 0f, 0f);
            floor.transform.localScale = new Vector3(7.5f, 1f, 2.2f);
            floor.GetComponent<Renderer>().sharedMaterial = floorMat;

            // Studio Directional Lights (Key + Fill)
            GameObject keyLightObj = new GameObject("KeyLight");
            keyLightObj.transform.rotation = Quaternion.Euler(42f, 155f, 0f);
            var keyLight = keyLightObj.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(1.0f, 0.96f, 0.90f);
            keyLight.intensity = 1.6f;

            GameObject fillLightObj = new GameObject("FillLight");
            fillLightObj.transform.rotation = Quaternion.Euler(25f, -35f, 0f);
            var fillLight = fillLightObj.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.color = new Color(0.76f, 0.84f, 1.0f);
            fillLight.intensity = 0.7f;

            // Group 1: 3 Mordomos around X = 0
            SpawnShowcaseActor("Mordomo_Idle",    MordomoEnemyAssetSetup.PrefabPath, MordomoEnemyAssetSetup.FbxPath, "Idle",       new Vector3(-2.4f, 0f, 0f), 175f);
            SpawnShowcaseActor("Mordomo_Walk",    MordomoEnemyAssetSetup.PrefabPath, MordomoEnemyAssetSetup.FbxPath, "Walk",       new Vector3( 0.0f, 0f, 0f), 175f);
            SpawnShowcaseActor("Mordomo_Attack",  MordomoEnemyAssetSetup.PrefabPath, MordomoEnemyAssetSetup.FbxPath, "Attack",     new Vector3( 2.4f, 0f, 0f), 175f);

            // Group 2: 3 Bonecas around X = 20
            SpawnShowcaseActor("Boneca_Idle",     BonecaEnemyAssetSetup.PrefabPath,  BonecaEnemyAssetSetup.FbxPath,  "Idle",       new Vector3(18.0f, 0f, 0f), 175f);
            SpawnShowcaseActor("Boneca_Walk",     BonecaEnemyAssetSetup.PrefabPath,  BonecaEnemyAssetSetup.FbxPath,  "Walk",       new Vector3(20.0f, 0f, 0f), 175f);
            SpawnShowcaseActor("Boneca_Run",      BonecaEnemyAssetSetup.PrefabPath,  BonecaEnemyAssetSetup.FbxPath,  "Run",        new Vector3(22.0f, 0f, 0f), 175f);

            // Group 3: 2 Bosses Cuidadora around X = 40
            SpawnShowcaseActor("Boss_IdleAttack", BossCuidadoraAssetSetup.PrefabPath, BossCuidadoraAssetSetup.FbxPath, "IdleAttack", new Vector3(38.0f, 0f, 0f), 175f);
            SpawnShowcaseActor("Boss_Walk",       BossCuidadoraAssetSetup.PrefabPath, BossCuidadoraAssetSetup.FbxPath, "Walk",       new Vector3(42.0f, 0f, 0f), 175f);

            // Main Camera with EnemyShowcaseGifRecorder configured for individual + group shots!
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(0f, 1.75f, -5.8f);
            camObj.transform.LookAt(new Vector3(0f, 1.05f, 0f));
            var cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.11f, 0.14f, 1f);
            cam.fieldOfView = 40f;
            cam.farClipPlane = 50f;

            var recorder = camObj.AddComponent<EnemyShowcaseGifRecorder>();
            var shots = new[]
            {
                // Mordomo (X around 0)
                new EnemyShowcaseGifRecorder.CaptureShot { shotName = "Mordomo_3Animacoes", cameraPosition = new Vector3( 0.0f, 1.75f, -5.8f), lookTarget = new Vector3( 0.0f, 1.05f, 0f), durationSeconds = 2.4f, width = 800, height = 450 },
                new EnemyShowcaseGifRecorder.CaptureShot { shotName = "Mordomo_Idle",       cameraPosition = new Vector3(-2.1f, 1.38f, -2.7f), lookTarget = new Vector3(-2.4f, 1.05f, 0f), durationSeconds = 2.3f, width = 560, height = 420 },
                new EnemyShowcaseGifRecorder.CaptureShot { shotName = "Mordomo_Walk",       cameraPosition = new Vector3( 0.3f, 1.38f, -2.7f), lookTarget = new Vector3( 0.0f, 1.05f, 0f), durationSeconds = 1.8f, width = 560, height = 420 },
                new EnemyShowcaseGifRecorder.CaptureShot { shotName = "Mordomo_Attack",     cameraPosition = new Vector3( 2.7f, 1.38f, -2.7f), lookTarget = new Vector3( 2.4f, 1.05f, 0f), durationSeconds = 1.4f, width = 560, height = 420 },

                // Boneca (X around 20)
                new EnemyShowcaseGifRecorder.CaptureShot { shotName = "Boneca_3Animacoes",  cameraPosition = new Vector3(20.0f, 1.55f, -5.2f), lookTarget = new Vector3(20.0f, 0.88f, 0f), durationSeconds = 2.6f, width = 800, height = 450 },
                new EnemyShowcaseGifRecorder.CaptureShot { shotName = "Boneca_Idle",        cameraPosition = new Vector3(18.3f, 1.18f, -2.5f), lookTarget = new Vector3(18.0f, 0.85f, 0f), durationSeconds = 2.0f, width = 560, height = 420 },
                new EnemyShowcaseGifRecorder.CaptureShot { shotName = "Boneca_Walk",        cameraPosition = new Vector3(20.3f, 1.18f, -2.5f), lookTarget = new Vector3(20.0f, 0.85f, 0f), durationSeconds = 2.3f, width = 560, height = 420 },
                new EnemyShowcaseGifRecorder.CaptureShot { shotName = "Boneca_Run",         cameraPosition = new Vector3(22.3f, 1.18f, -2.5f), lookTarget = new Vector3(22.0f, 0.85f, 0f), durationSeconds = 2.7f, width = 560, height = 420 },

                // Boss Cuidadora (X around 40)
                new EnemyShowcaseGifRecorder.CaptureShot { shotName = "Boss_Animacoes",     cameraPosition = new Vector3(40.0f, 2.05f, -5.8f), lookTarget = new Vector3(40.0f, 1.30f, 0f), durationSeconds = 2.4f, width = 800, height = 450 },
                new EnemyShowcaseGifRecorder.CaptureShot { shotName = "Boss_IdleAttack",    cameraPosition = new Vector3(38.3f, 1.65f, -3.4f), lookTarget = new Vector3(38.0f, 1.25f, 0f), durationSeconds = 1.8f, width = 560, height = 420 },
                new EnemyShowcaseGifRecorder.CaptureShot { shotName = "Boss_Walk",          cameraPosition = new Vector3(42.3f, 1.65f, -3.4f), lookTarget = new Vector3(42.0f, 1.25f, 0f), durationSeconds = 2.4f, width = 560, height = 420 }
            };
            recorder.Configure(cam, shots);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ShowcaseScenePath);
            Debug.Log($"[EnemyShowcaseAndRespawnBuilder] Cena {ShowcaseScenePath} criada com 3 Mordomos, 3 Bonecas e 2 Bosses em loop individual.");
        }

        private static void SpawnShowcaseActor(string actorName, string prefabPath, string fbxPath, string clipName, Vector3 pos, float yawDeg)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[EnemyShowcaseAndRespawnBuilder] Prefab não encontrado: {prefabPath}");
                return;
            }

            AnimationClip clip = LoadClipByName(fbxPath, clipName);
            AnimatorController singleCtrl = CreateSingleClipController($"{ShowcaseCtrlDir}/{actorName}.controller", clipName, clip);

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.name = actorName;
            inst.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yawDeg, 0f));

            // Strip AI, NavMesh, Health, Audio, Colliders so ONLY the pure looping animation runs!
            foreach (var mb in inst.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(mb);
            foreach (var agent in inst.GetComponentsInChildren<NavMeshAgent>(true)) Object.DestroyImmediate(agent);
            foreach (var audio in inst.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(audio);
            foreach (var col in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
            foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.updateWhenOffscreen = true;

            Animator anim = inst.GetComponentInChildren<Animator>(true);
            if (anim != null)
            {
                anim.runtimeAnimatorController = singleCtrl;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                anim.speed = 1f;
                EditorUtility.SetDirty(anim);
            }
        }

        private static AnimatorController CreateSingleClipController(string path, string stateName, AnimationClip clip)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            var sm = ctrl.layers[0].stateMachine;
            var st = sm.AddState(stateName);
            st.motion = clip;
            sm.defaultState = st;
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static AnimationClip LoadClipByName(string fbxPath, string clipName)
        {
            foreach (Object sub in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (sub is AnimationClip c && c.name == clipName && !c.name.StartsWith("__preview__"))
                {
                    return c;
                }
            }
            Debug.LogWarning($"[EnemyShowcaseAndRespawnBuilder] Clip '{clipName}' não encontrado em {fbxPath}.");
            return null;
        }

        private static Material GetOrCreateMat(string path, Color color, float smoothness)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{child}"))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
