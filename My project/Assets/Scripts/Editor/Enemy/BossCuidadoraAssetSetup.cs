using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;
using ProjectRac.Enemy;

namespace ProjectRac.Editor.Enemy
{
    public static class BossCuidadoraAssetSetup
    {
        public const string FbxPath = "Assets/Models/Enemies/BossCuidadora.fbx";
        public const string MaterialsFolder = "Assets/Materials/Enemies/Boss";
        public const string ControllerPath = "Assets/Animations/Enemies/BossCuidadora.controller";
        public const string PrefabPath = "Assets/Prefabs/Enemies/Boss_Cuidadora.prefab";
        public const string CutleryPrefabPath = "Assets/Prefabs/Enemies/BossCutleryProjectile.prefab";

        [MenuItem("Tools/Setup Boss Cuidadora Model & Animations")]
        public static GameObject BuildAll()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ConfigureFbxImporterAndClips();
            AnimatorController controller = BuildAnimatorController();
            GameObject prefab = BuildBossPrefab(controller);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[BossCuidadoraAssetSetup] Boss Cuidadora pronta (IdleAttack 1-40, Walk 40-96) em {PrefabPath}.");
            return prefab;
        }

        private static void ConfigureFbxImporterAndClips()
        {
            var importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError($"[BossCuidadoraAssetSetup] FBX nao encontrado em {FbxPath}.");
                return;
            }

            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.addCollider = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;

            string takeName = importer.defaultClipAnimations != null && importer.defaultClipAnimations.Length > 0
                ? importer.defaultClipAnimations[0].takeName
                : "Take 001";

            importer.clipAnimations = new[]
            {
                MakeClip("IdleAttack", takeName, 1f, 40f, loop: true),
                MakeClip("Walk", takeName, 40f, 96f, loop: true)
            };

            EnsureFolder(MaterialsFolder);
            importer.ExtractTextures(MaterialsFolder);
            importer.SaveAndReimport();
        }

        private static ModelImporterClipAnimation MakeClip(string name, string takeName, float firstFrame, float lastFrame, bool loop)
        {
            return new ModelImporterClipAnimation
            {
                name = name,
                takeName = takeName,
                firstFrame = firstFrame,
                lastFrame = lastFrame,
                loopTime = loop,
                loopPose = loop,
                lockRootRotation = true,
                lockRootHeightY = true,
                lockRootPositionXZ = true
            };
        }

        private static AnimatorController BuildAnimatorController()
        {
            EnsureFolder(Path.GetDirectoryName(ControllerPath)?.Replace("\\", "/"));
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
            {
                AssetDatabase.DeleteAsset(ControllerPath);
            }

            AnimationClip idleAttackClip = LoadClipByName("IdleAttack");
            AnimationClip walkClip = LoadClipByName("Walk");

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ctrl.AddParameter("AnimState", AnimatorControllerParameterType.Int);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState idleState = sm.AddState("Idle");
            idleState.motion = idleAttackClip;
            AnimatorState walkState = sm.AddState("Walk");
            walkState.motion = walkClip;
            AnimatorState attackState = sm.AddState("Attack");
            attackState.motion = idleAttackClip;
            sm.defaultState = idleState;

            AddAnyStateTransition(sm, idleState, EnemyRangedAnimator.StateIdle);
            AddAnyStateTransition(sm, walkState, EnemyRangedAnimator.StateWalk);
            AddAnyStateTransition(sm, attackState, EnemyRangedAnimator.StateAttack);

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        private static void AddAnyStateTransition(AnimatorStateMachine sm, AnimatorState dest, int stateValue)
        {
            var t = sm.AddAnyStateTransition(dest);
            t.hasExitTime = false;
            t.duration = 0.14f;
            t.canTransitionToSelf = false;
            t.AddCondition(AnimatorConditionMode.Equals, stateValue, "AnimState");
        }

        private static AnimationClip LoadClipByName(string clipName)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(FbxPath);
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is AnimationClip clip && !clip.name.StartsWith("__preview__") && clip.name == clipName)
                {
                    return clip;
                }
            }
            return null;
        }

        private static GameObject BuildBossPrefab(AnimatorController controller)
        {
            EnsureFolder(Path.GetDirectoryName(PrefabPath)?.Replace("\\", "/"));
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (modelAsset == null) return null;

            GameObject root = new GameObject("Boss_Cuidadora");
            try
            {
                var agent = root.AddComponent<NavMeshAgent>();
                agent.radius = 0.55f;
                agent.height = 2.15f;
                agent.speed = 4.2f;
                agent.angularSpeed = 420f;
                agent.acceleration = 10f;
                agent.stoppingDistance = 5.5f;

                var cap = root.AddComponent<CapsuleCollider>();
                cap.radius = 0.55f;
                cap.height = 2.15f;
                cap.center = new Vector3(0f, 1.075f, 0f);

                var health = root.AddComponent<EnemyHealth>();
                var hSo = new SerializedObject(health);
                var maxHp = hSo.FindProperty("maxHealth");
                if (maxHp != null) maxHp.floatValue = 320f;
                hSo.ApplyModifiedPropertiesWithoutUndo();

                GameObject modelInst = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
                modelInst.name = "Boss_Model";
                modelInst.transform.SetParent(root.transform, false);
                // RIGBOSS has -90 deg Z in Blender (faces +X in Unity); -90 deg Y aligns her face with root +Z forward!
                modelInst.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                NormalizeModelHeight(modelInst, 2.15f);

                var anim = modelInst.GetComponentInChildren<Animator>() ?? modelInst.AddComponent<Animator>();
                anim.runtimeAnimatorController = controller;
                anim.applyRootMotion = false;

                var rangedAnim = root.AddComponent<EnemyRangedAnimator>();
                var raSo = new SerializedObject(rangedAnim);
                var animProp = raSo.FindProperty("animator");
                if (animProp != null) animProp.objectReferenceValue = anim;
                raSo.ApplyModifiedPropertiesWithoutUndo();

                GameObject fireLeft = new GameObject("FirePoint_Left");
                fireLeft.transform.SetParent(root.transform, false);
                fireLeft.transform.localPosition = new Vector3(-0.90f, 1.45f, 0.35f);

                GameObject fireRight = new GameObject("FirePoint_Right");
                fireRight.transform.SetParent(root.transform, false);
                fireRight.transform.localPosition = new Vector3(0.90f, 1.45f, 0.35f);

                GameObject cutleryPrefab = BuildGlowingCutleryPrefab();
                GameObject poolObj = new GameObject("BossCutleryPool");
                poolObj.transform.SetParent(root.transform, false);
                var cutleryPool = poolObj.AddComponent<EnemyProjectilePool>();
                cutleryPool.Configure(cutleryPrefab, 24);

                var ai = root.AddComponent<EnemyRangedAI>();
                var aiSo = new SerializedObject(ai);
                var fpProp = aiSo.FindProperty("firePointOverride");
                if (fpProp != null) fpProp.objectReferenceValue = fireRight.transform;
                var multiFp = aiSo.FindProperty("multiFirePoints");
                if (multiFp != null)
                {
                    multiFp.arraySize = 2;
                    multiFp.GetArrayElementAtIndex(0).objectReferenceValue = fireLeft.transform;
                    multiFp.GetArrayElementAtIndex(1).objectReferenceValue = fireRight.transform;
                }
                var poolProp = aiSo.FindProperty("projectilePool");
                if (poolProp != null) poolProp.objectReferenceValue = cutleryPool;
                var faceProp = aiSo.FindProperty("alwaysFacePlayer");
                if (faceProp != null) faceProp.boolValue = true;
                var noRetreatProp = aiSo.FindProperty("disableRetreat");
                if (noRetreatProp != null) noRetreatProp.boolValue = true;
                aiSo.ApplyModifiedPropertiesWithoutUndo();

                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildGlowingCutleryPrefab()
        {
            EnsureFolder(MaterialsFolder);
            string bladeMatPath = $"{MaterialsFolder}/Mat_BossCutlery_Glow.mat";
            string handleMatPath = $"{MaterialsFolder}/Mat_BossCutlery_Handle.mat";

            Material bladeMat = AssetDatabase.LoadAssetAtPath<Material>(bladeMatPath);
            if (bladeMat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Universal Render Pipeline/Lit");
                bladeMat = new Material(sh);
                bladeMat.name = "Mat_BossCutlery_Glow";
                AssetDatabase.CreateAsset(bladeMat, bladeMatPath);
            }
            if (bladeMat.HasProperty("_BaseColor")) bladeMat.SetColor("_BaseColor", new Color(1.0f, 0.94f, 0.65f, 1f));
            if (bladeMat.HasProperty("_EmissionColor"))
            {
                bladeMat.EnableKeyword("_EMISSION");
                bladeMat.SetColor("_EmissionColor", new Color(1.0f, 0.85f, 0.35f) * 2.4f);
            }
            EditorUtility.SetDirty(bladeMat);

            Material handleMat = AssetDatabase.LoadAssetAtPath<Material>(handleMatPath);
            if (handleMat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                handleMat = new Material(sh);
                handleMat.name = "Mat_BossCutlery_Handle";
                AssetDatabase.CreateAsset(handleMat, handleMatPath);
            }
            if (handleMat.HasProperty("_BaseColor")) handleMat.SetColor("_BaseColor", new Color(0.24f, 0.14f, 0.08f, 1f));
            EditorUtility.SetDirty(handleMat);

            GameObject proj = new GameObject("BossCutleryProjectile");
            try
            {
                var col = proj.AddComponent<BoxCollider>();
                col.size = new Vector3(0.14f, 0.14f, 0.56f);

                var rb = proj.AddComponent<Rigidbody>();
                rb.mass = 0.1f;
                rb.useGravity = false;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

                // Glowing silver-gold knife blade pointing along +Z
                CreatePart(proj.transform, "Knife_Blade", new Vector3(0f, 0f, 0.12f), new Vector3(0.025f, 0.085f, 0.36f), bladeMat);
                CreatePart(proj.transform, "Knife_Tip", new Vector3(0f, 0.01f, 0.32f), new Vector3(0.022f, 0.050f, 0.10f), bladeMat);
                CreatePart(proj.transform, "Knife_Guard", new Vector3(0f, 0f, -0.06f), new Vector3(0.055f, 0.12f, 0.025f), bladeMat);
                CreatePart(proj.transform, "Knife_Handle", new Vector3(0f, 0f, -0.17f), new Vector3(0.042f, 0.055f, 0.20f), handleMat);

                var lightObj = new GameObject("Cutlery_GlowLight");
                lightObj.transform.SetParent(proj.transform, false);
                var pt = lightObj.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = new Color(1.0f, 0.86f, 0.45f, 1f);
                pt.range = 3.0f;
                pt.intensity = 2.4f;
                pt.shadows = LightShadows.None;

                var trail = proj.AddComponent<TrailRenderer>();
                trail.time = 0.24f;
                trail.startWidth = 0.12f;
                trail.endWidth = 0.01f;
                trail.startColor = new Color(1.0f, 0.90f, 0.48f, 0.95f);
                trail.endColor = new Color(1.0f, 0.65f, 0.15f, 0f);
                trail.sharedMaterial = bladeMat;

                proj.AddComponent<EnemyProjectile>();
                return PrefabUtility.SaveAsPrefabAsset(proj, CutleryPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(proj);
            }
        }

        private static void CreatePart(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = scale;
            var col = part.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            var r = part.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
        }

        private static void NormalizeModelHeight(GameObject model, float targetHeight)
        {
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;

            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);

            if (b.size.y > 0.01f)
            {
                float scale = targetHeight / b.size.y;
                model.transform.localScale = Vector3.one * scale;
                // Re-center X, Z to root (0,0) and ground bottom to local Y = 0!
                b = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
                model.transform.localPosition += new Vector3(-b.center.x, -b.min.y, -b.center.z);
            }
        }

        private static void EnsureFolder(string path)
        {
            if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
            string leaf = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
