using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ProjectRac.Audio;
using ProjectRac.Enemy;
using ProjectRac.Interaction;
using ProjectRac.Inventory;
using ProjectRac.Player;
using ProjectRac.Puzzle;
using ProjectRac.Weapons;

namespace ProjectRac.Editor.Map
{
    /// <summary>
    /// Surgically applies world polish to Game.unity (100% non-destructive to existing furniture/keys):
    /// 1. Wires BGM + Boss Fight music (MansionMusicController).
    /// 2. Wires Player walk/sprint footsteps + distinct Mordomo and Boneca footsteps (scene + prefabs).
    /// 3. Places 2 healing vials (HealthItemPickup) inside 2 currently empty drawers (1st floor + 2nd floor).
    /// 4. Scatters static non-pushable CardboardBox.fbx props in natural corners under Mansion_CardboardBoxes.
    /// 5. Replaces Objeto_Lua's cylindrical placeholder with a sculpted 3D CrescentMoon mesh asset.
    /// </summary>
    public static class MansionWorldPolishBuilder
    {
        private const string GameScenePath = "Assets/Scenes/Game.unity";
        private const string CardboardBoxAPath = "Assets/Models/Props/CardboardBox_A.fbx";
        private const string CardboardBoxBPath = "Assets/Models/Props/CardboardBox_B.fbx";
        private const string CrescentMoonMeshPath = "Assets/Models/Props/CrescentMoon.asset";
        private const string MoonMatPath = "Assets/Materials/Props/Moon_Silver.mat";
        private const string HealBottleMatPath = "Assets/Materials/Props/HealVial_Green.mat";
        private const string HealCapMatPath = "Assets/Materials/Props/HealVial_Cap.mat";

        private const string BgmExplorationPath = "Assets/Audios/Music/bgm_mansion_ambient.wav";
        private const string BgmBossPath = "Assets/Audios/Music/bgm_boss_fight.wav";
        private const string PlayerStep1Path = "Assets/Audios/SFX/sfx_player_step_1.wav";
        private const string PlayerStep2Path = "Assets/Audios/SFX/sfx_player_step_2.wav";
        private const string MordomoStepPath = "Assets/Audios/SFX/sfx_mordomo_step.wav";
        private const string BonecaStepPath = "Assets/Audios/SFX/sfx_boneca_step.wav";
        private const string HealClipPath = "Assets/Audios/SFX/sfx_heal_pickup.wav";
        private const string BossKnifeClipPath = "Assets/Audios/SFX/sfx_boss_knife_throw.wav";
        private const string MordomoShootClipPath = "Assets/Audios/SFX/sfx_mordomo_shoot.wav";

        [MenuItem("Tools/Apply Mansion World Polish (Audio, Heals, Boxes, Moon)")]
        public static void ApplyAll()
        {
            EnsureDirs();
            WireEnemyPrefabsFootsteps();

            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

            SetupMusicController();
            WirePlayerFootsteps();
            WireSceneEnemyFootsteps();
            PlaceTwoDrawerHeals();
            ScatterStaticCardboardBoxes();
            UpgradeMaidRoomMoonVisual();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[MansionWorldPolishBuilder] Audio, Curas, Caixas de Papelão e Lua 3D aplicados em Game.unity!");
        }

        private static void SetupMusicController()
        {
            AudioClip expClip = AssetDatabase.LoadAssetAtPath<AudioClip>(BgmExplorationPath);
            AudioClip bossClip = AssetDatabase.LoadAssetAtPath<AudioClip>(BgmBossPath);

            var existing = Object.FindAnyObjectByType<MansionMusicController>(FindObjectsInactive.Include);
            GameObject go = existing != null ? existing.gameObject : new GameObject("Mansion_MusicController");
            var ctrl = existing != null ? existing : go.AddComponent<MansionMusicController>();

            var so = new SerializedObject(ctrl);
            so.FindProperty("explorationClip").objectReferenceValue = expClip;
            so.FindProperty("bossFightClip").objectReferenceValue = bossClip;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ctrl);
        }

        private static void WirePlayerFootsteps()
        {
            var fps = Object.FindAnyObjectByType<FirstPersonController>(FindObjectsInactive.Include);
            if (fps == null) return;

            AudioClip s1 = AssetDatabase.LoadAssetAtPath<AudioClip>(PlayerStep1Path);
            AudioClip s2 = AssetDatabase.LoadAssetAtPath<AudioClip>(PlayerStep2Path);

            var so = new SerializedObject(fps);
            var arr = so.FindProperty("footstepClips");
            if (arr != null)
            {
                arr.arraySize = 2;
                arr.GetArrayElementAtIndex(0).objectReferenceValue = s1;
                arr.GetArrayElementAtIndex(1).objectReferenceValue = s2;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(fps);
        }

        private static void WireEnemyPrefabsFootsteps()
        {
            AudioClip mordomoClip = AssetDatabase.LoadAssetAtPath<AudioClip>(MordomoStepPath);
            AudioClip bonecaClip = AssetDatabase.LoadAssetAtPath<AudioClip>(BonecaStepPath);
            AudioClip mordomoShoot = AssetDatabase.LoadAssetAtPath<AudioClip>(MordomoShootClipPath);
            AudioClip bossKnife = AssetDatabase.LoadAssetAtPath<AudioClip>(BossKnifeClipPath);

            WirePrefabFootstep("Assets/Prefabs/Enemies/Mordomo_RangedEnemy.prefab", mordomoClip, 0.66f, 0.34f, 0.85f, new Vector2(0.86f, 0.96f), mordomoShoot, -1f, 0.36f);
            WirePrefabFootstep("Assets/Prefabs/Enemies/Boneca_MeleeEnemy.prefab", bonecaClip, 0.40f, 0.22f, 0.78f, new Vector2(0.98f, 1.14f), null, -1f, 0.38f);
            WirePrefabAttackOnly("Assets/Prefabs/Enemies/Boss_Cuidadora.prefab", bossKnife, 15.5f, 0.42f);
        }

        private static void WirePrefabFootstep(string prefabPath, AudioClip clip, float interval, float minInt, float vol, Vector2 pitch, AudioClip shootClip, float speedOverride, float releaseNorm)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null) return;
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) return;
            try
            {
                if (clip != null)
                {
                    var foot = root.GetComponent<EnemyFootstepAudio>() ?? root.AddComponent<EnemyFootstepAudio>();
                    SetFootstepSerialized(foot, clip, interval, minInt, vol, pitch);
                }
                var ranged = root.GetComponent<EnemyRangedAI>();
                if (ranged != null) SetRangedAttackSerialized(ranged, shootClip, speedOverride, releaseNorm);
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void WirePrefabAttackOnly(string prefabPath, AudioClip shootClip, float speedOverride, float releaseNorm)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null) return;
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) return;
            try
            {
                var ranged = root.GetComponent<EnemyRangedAI>();
                if (ranged != null) SetRangedAttackSerialized(ranged, shootClip, speedOverride, releaseNorm);
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void WireSceneEnemyFootsteps()
        {
            AudioClip mordomoClip = AssetDatabase.LoadAssetAtPath<AudioClip>(MordomoStepPath);
            AudioClip bonecaClip = AssetDatabase.LoadAssetAtPath<AudioClip>(BonecaStepPath);
            AudioClip mordomoShoot = AssetDatabase.LoadAssetAtPath<AudioClip>(MordomoShootClipPath);
            AudioClip bossKnife = AssetDatabase.LoadAssetAtPath<AudioClip>(BossKnifeClipPath);

            foreach (var ranged in Object.FindObjectsByType<EnemyRangedAI>(FindObjectsInactive.Include))
            {
                if (ranged == null) continue;
                string n = ranged.gameObject.name.ToLowerInvariant();
                if (n.Contains("boss") || n.Contains("cuidadora"))
                {
                    SetRangedAttackSerialized(ranged, bossKnife, 15.5f, 0.42f);
                    EditorUtility.SetDirty(ranged);
                    continue;
                }
                var foot = ranged.GetComponent<EnemyFootstepAudio>() ?? ranged.gameObject.AddComponent<EnemyFootstepAudio>();
                SetFootstepSerialized(foot, mordomoClip, 0.66f, 0.34f, 0.85f, new Vector2(0.86f, 0.96f));
                SetRangedAttackSerialized(ranged, mordomoShoot, -1f, 0.36f);
                EditorUtility.SetDirty(foot);
                EditorUtility.SetDirty(ranged);
            }

            foreach (var melee in Object.FindObjectsByType<EnemyMeleeAI>(FindObjectsInactive.Include))
            {
                if (melee == null) continue;
                var foot = melee.GetComponent<EnemyFootstepAudio>() ?? melee.gameObject.AddComponent<EnemyFootstepAudio>();
                SetFootstepSerialized(foot, bonecaClip, 0.40f, 0.22f, 0.78f, new Vector2(0.98f, 1.14f));
                EditorUtility.SetDirty(foot);
            }
        }

        private static void SetRangedAttackSerialized(EnemyRangedAI ranged, AudioClip shootClip, float speedOverride, float releaseNorm)
        {
            var so = new SerializedObject(ranged);
            if (shootClip != null) so.FindProperty("shootSound").objectReferenceValue = shootClip;
            if (speedOverride > 0f) so.FindProperty("projectileSpeed").floatValue = speedOverride;
            var relProp = so.FindProperty("attackReleaseNormalized");
            if (relProp != null) relProp.floatValue = releaseNorm;
            var syncProp = so.FindProperty("syncWindupToCycle");
            if (syncProp != null) syncProp.boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFootstepSerialized(EnemyFootstepAudio foot, AudioClip clip, float interval, float minInt, float vol, Vector2 pitch)
        {
            var so = new SerializedObject(foot);
            so.FindProperty("stepClip").objectReferenceValue = clip;
            so.FindProperty("baseStepInterval").floatValue = interval;
            so.FindProperty("minStepInterval").floatValue = minInt;
            so.FindProperty("stepVolume").floatValue = vol;
            so.FindProperty("pitchRange").vector2Value = pitch;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void PlaceTwoDrawerHeals()
        {
            // Remove previous heal pickups if re-running idempotently
            foreach (var existing in Object.FindObjectsByType<HealthItemPickup>(FindObjectsInactive.Include))
            {
                if (existing != null) Object.DestroyImmediate(existing.gameObject);
            }

            Material bottleMat = GetOrCreateMaterial(HealBottleMatPath, new Color(0.14f, 0.72f, 0.28f, 1f), 0.75f, new Color(0.06f, 0.38f, 0.14f, 1f));
            Material capMat = GetOrCreateMaterial(HealCapMatPath, new Color(0.55f, 0.38f, 0.20f, 1f), 0.2f);
            AudioClip healClip = AssetDatabase.LoadAssetAtPath<AudioClip>(HealClipPath);

            DrawerController floor1Drawer = null;
            DrawerController floor2Drawer = null;

            foreach (var drawer in Object.FindObjectsByType<DrawerController>(FindObjectsInactive.Include))
            {
                if (drawer == null) continue;
                var so = new SerializedObject(drawer);
                var containedProp = so.FindProperty("containedInteractable");
                if (containedProp != null && containedProp.objectReferenceValue != null) continue;

                // Ensure drawer has no existing pickup/note children
                if (drawer.GetComponentInChildren<KeyItemPickup>(true) != null) continue;
                if (drawer.GetComponentInChildren<SlingshotAmmoPickup>(true) != null) continue;
                if (drawer.GetComponentInChildren<InspectableNote>(true) != null) continue;
                if (drawer.GetComponentInChildren<ClockPiecePickup>(true) != null) continue;

                float y = drawer.transform.position.y;
                if (floor1Drawer == null && y < 2.5f) floor1Drawer = drawer;
                else if (floor2Drawer == null && y >= 2.5f) floor2Drawer = drawer;

                if (floor1Drawer != null && floor2Drawer != null) break;
            }

            if (floor1Drawer != null) CreateHealInDrawer(floor1Drawer, "HealthPickup_Floor1", bottleMat, capMat, healClip);
            if (floor2Drawer != null) CreateHealInDrawer(floor2Drawer, "HealthPickup_Floor2", bottleMat, capMat, healClip);
        }

        private static void CreateHealInDrawer(DrawerController drawer, string name, Material bottleMat, Material capMat, AudioClip clip)
        {
            GameObject item = new GameObject(name);
            item.transform.SetParent(drawer.transform, false);
            item.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            item.transform.localRotation = Quaternion.identity;

            // Stylized medicinal vial (green glass cylinder + cork cap)
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "VialBody";
            body.transform.SetParent(item.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.045f, 0f);
            body.transform.localScale = new Vector3(0.065f, 0.055f, 0.065f);
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.GetComponent<MeshRenderer>().sharedMaterial = bottleMat;

            GameObject neck = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            neck.name = "VialCap";
            neck.transform.SetParent(item.transform, false);
            neck.transform.localPosition = new Vector3(0f, 0.11f, 0f);
            neck.transform.localScale = new Vector3(0.036f, 0.018f, 0.036f);
            Object.DestroyImmediate(neck.GetComponent<Collider>());
            neck.GetComponent<MeshRenderer>().sharedMaterial = capMat;

            var col = item.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.06f, 0f);
            col.size = new Vector3(0.14f, 0.16f, 0.14f);

            var pickup = item.AddComponent<HealthItemPickup>();
            var pso = new SerializedObject(pickup);
            pso.FindProperty("healAmount").floatValue = 45f;
            pso.FindProperty("healSound").objectReferenceValue = clip;
            pso.ApplyModifiedPropertiesWithoutUndo();

            var dso = new SerializedObject(drawer);
            var prop = dso.FindProperty("containedInteractable");
            if (prop != null) prop.objectReferenceValue = item;
            dso.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(drawer);
            EditorUtility.SetDirty(item);
        }

        private static void ScatterStaticCardboardBoxes()
        {
            GameObject fbxA = AssetDatabase.LoadAssetAtPath<GameObject>(CardboardBoxAPath);
            GameObject fbxB = AssetDatabase.LoadAssetAtPath<GameObject>(CardboardBoxBPath);
            if (fbxA == null && fbxB == null)
            {
                Debug.LogWarning("[MansionWorldPolishBuilder] CardboardBox_A/B.fbx não encontrados.");
                return;
            }
            if (fbxA == null) fbxA = fbxB;
            if (fbxB == null) fbxB = fbxA;

            GameObject oldRoot = GameObject.Find("Mansion_CardboardBoxes");
            if (oldRoot != null) Object.DestroyImmediate(oldRoot);

            GameObject root = new GameObject("Mansion_CardboardBoxes");

            Bounds boundsA = ComputePrefabBounds(fbxA);
            Bounds boundsB = ComputePrefabBounds(fbxB);
            float scaleA = boundsA.size.y > 0.01f ? (0.56f / boundsA.size.y) : 1f;
            float scaleB = boundsB.size.y > 0.01f ? (0.48f / boundsB.size.y) : 1f;

            // Safe corner placements across 1st floor (y=0) and 2nd floor (y=3.85) ONLY.
            // Explicitly excludes the Attic (y>=7) and the 2nd-floor area under the attic hatch entrance!
            var placements = new (Vector3 pos, float yaw, float scaleMult, bool useB)[]
            {
                // 1st Floor - Lavanderia corners
                (new Vector3(-6.15f, 0.0f, 15.10f), 12f, 1.00f, false),
                (new Vector3(-5.42f, 0.0f, 15.15f), -18f, 0.92f, true),
                (new Vector3(-6.10f, 0.56f, 15.12f), 26f, 0.85f, true),
                (new Vector3(4.65f, 0.0f, 15.05f), -8f, 1.04f, false),

                // 1st Floor - Cozinha corner
                (new Vector3(-12.20f, 0.0f, 14.90f), 14f, 0.96f, false),
                (new Vector3(-11.45f, 0.0f, 15.05f), -22f, 0.95f, true),

                // 1st Floor - Hall / Sala de Estar / Sala de Jantar corners
                (new Vector3(4.45f, 0.0f, -14.80f), 6f, 0.92f, true),
                (new Vector3(-19.80f, 0.0f, -13.90f), 25f, 1.00f, false),
                (new Vector3(-19.10f, 0.0f, -13.85f), -14f, 0.90f, true),
                (new Vector3(17.60f, 0.0f, 14.60f), 18f, 0.95f, false),

                // 2nd Floor - Maid Room & North/East corners (well away from south attic hatch entrance!)
                (new Vector3(-11.60f, 3.85f, 14.95f), 18f, 0.96f, false),
                (new Vector3(-11.55f, 4.39f, 14.95f), -15f, 0.88f, true),
                (new Vector3(11.40f, 3.85f, 14.60f), -24f, 0.95f, true),
                (new Vector3(11.95f, 3.85f, 14.55f), 11f, 0.90f, false),
            };

            for (int i = 0; i < placements.Length; i++)
            {
                var p = placements[i];
                GameObject src = p.useB ? fbxB : fbxA;
                float baseS = p.useB ? scaleB : scaleA;

                GameObject box = (GameObject)PrefabUtility.InstantiatePrefab(src, root.transform);
                box.name = $"CaixaPapelao_{(p.useB ? "B" : "A")}_{i + 1:00}";
                box.transform.localScale = Vector3.one * (baseS * p.scaleMult);
                box.transform.rotation = Quaternion.Euler(0f, p.yaw, 0f);

                box.transform.position = p.pos;
                Bounds wb = ComputeInstanceBounds(box);
                float liftY = p.pos.y - wb.min.y;
                box.transform.position = new Vector3(p.pos.x, p.pos.y + liftY, p.pos.z);

                foreach (var rb in box.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);
                foreach (var col in box.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);

                var bc = box.AddComponent<BoxCollider>();
                Bounds localB = ComputeLocalBounds(box);
                bc.center = localB.center;
                bc.size = localB.size;
                box.isStatic = true;
            }

            EditorUtility.SetDirty(root);
        }

        private static void UpgradeMaidRoomMoonVisual()
        {
            Mesh moonMesh = GetOrCreateCrescentMoonMesh();
            Material moonMat = GetOrCreateMaterial(MoonMatPath, new Color(0.84f, 0.90f, 1.0f, 1f), 0.65f, new Color(0.22f, 0.30f, 0.45f, 1f));

            OrderPuzzleItem moonItem = null;
            foreach (var item in Object.FindObjectsByType<OrderPuzzleItem>(FindObjectsInactive.Include))
            {
                if (item != null && (item.name.ToLowerInvariant().Contains("lua") || item.ItemId.ToLowerInvariant().Contains("lua")))
                {
                    moonItem = item;
                    break;
                }
            }

            if (moonItem == null)
            {
                Debug.LogWarning("[MansionWorldPolishBuilder] Objeto_Lua não encontrado em Game.unity.");
                return;
            }

            Transform visualRoot = moonItem.transform.Find("VisualModel");
            if (visualRoot == null)
            {
                var vr = new GameObject("VisualModel");
                vr.transform.SetParent(moonItem.transform, false);
                visualRoot = vr.transform;
            }

            for (int i = visualRoot.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(visualRoot.GetChild(i).gameObject);
            }

            GameObject crescentGo = new GameObject("CrescentMoon_Mesh");
            crescentGo.transform.SetParent(visualRoot, false);
            crescentGo.transform.localPosition = new Vector3(0f, 0.16f, 0f);
            crescentGo.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
            crescentGo.transform.localScale = Vector3.one * 0.145f;

            var mf = crescentGo.AddComponent<MeshFilter>();
            mf.sharedMesh = moonMesh;
            var mr = crescentGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = moonMat;

            EditorUtility.SetDirty(moonItem.gameObject);
        }

        private static Mesh GetOrCreateCrescentMoonMesh()
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(CrescentMoonMeshPath);
            if (existing != null) return existing;

            // Procedurally sculpt a clean solid extruded 3D Crescent Moon (front + back + outer/inner rim)
            const int segs = 28;
            const float outerR = 1.0f;
            const float innerR = 0.80f;
            const float innerOffsetX = 0.42f;
            const float halfDepth = 0.22f;

            // Compute intersection angle between outer circle (0,0,outerR) and inner circle (innerOffsetX,0,innerR)
            float xInt = (outerR * outerR - innerR * innerR + innerOffsetX * innerOffsetX) / (2f * innerOffsetX);
            float yInt = Mathf.Sqrt(Mathf.Max(0.0001f, outerR * outerR - xInt * xInt));
            float aOuterStart = Mathf.Atan2(yInt, xInt);
            float aOuterEnd = 2f * Mathf.PI - aOuterStart; // long arc around left side
            float aInnerStart = Mathf.Atan2(yInt, xInt - innerOffsetX);
            float aInnerEnd = 2f * Mathf.PI - aInnerStart;

            var outline = new List<Vector2>();
            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float a = Mathf.Lerp(aOuterStart, aOuterEnd, t);
                outline.Add(new Vector2(Mathf.Cos(a) * outerR, Mathf.Sin(a) * outerR));
            }
            for (int i = segs - 1; i >= 1; i--)
            {
                float t = i / (float)segs;
                float a = Mathf.Lerp(aInnerStart, aInnerEnd, t);
                outline.Add(new Vector2(innerOffsetX + Mathf.Cos(a) * innerR, Mathf.Sin(a) * innerR));
            }

            // Build quad strip between outer arc and inner arc on front (+Z) and back (-Z), plus rim quads
            var verts = new List<Vector3>();
            var tris = new List<int>();

            int frontStart = 0;
            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float ao = Mathf.Lerp(aOuterStart, aOuterEnd, t);
                float ai = Mathf.Lerp(aInnerStart, aInnerEnd, t);
                Vector2 pOut = new Vector2(Mathf.Cos(ao) * outerR, Mathf.Sin(ao) * outerR);
                Vector2 pIn = new Vector2(innerOffsetX + Mathf.Cos(ai) * innerR, Mathf.Sin(ai) * innerR);
                verts.Add(new Vector3(pOut.x, pOut.y, halfDepth));
                verts.Add(new Vector3(pIn.x, pIn.y, halfDepth));
            }
            for (int i = 0; i < segs; i++)
            {
                int a = frontStart + i * 2;
                int b = a + 1;
                int c = a + 2;
                int d = a + 3;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }

            int backStart = verts.Count;
            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float ao = Mathf.Lerp(aOuterStart, aOuterEnd, t);
                float ai = Mathf.Lerp(aInnerStart, aInnerEnd, t);
                Vector2 pOut = new Vector2(Mathf.Cos(ao) * outerR, Mathf.Sin(ao) * outerR);
                Vector2 pIn = new Vector2(innerOffsetX + Mathf.Cos(ai) * innerR, Mathf.Sin(ai) * innerR);
                verts.Add(new Vector3(pOut.x, pOut.y, -halfDepth));
                verts.Add(new Vector3(pIn.x, pIn.y, -halfDepth));
            }
            for (int i = 0; i < segs; i++)
            {
                int a = backStart + i * 2;
                int b = a + 1;
                int c = a + 2;
                int d = a + 3;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(b); tris.Add(d); tris.Add(c);
            }

            // Side rim connecting front & back along the closed outline
            int count = outline.Count;
            int rimStart = verts.Count;
            for (int i = 0; i < count; i++)
            {
                Vector2 p0 = outline[i];
                Vector2 p1 = outline[(i + 1) % count];
                int idx = verts.Count;
                verts.Add(new Vector3(p0.x, p0.y, halfDepth));
                verts.Add(new Vector3(p1.x, p1.y, halfDepth));
                verts.Add(new Vector3(p1.x, p1.y, -halfDepth));
                verts.Add(new Vector3(p0.x, p0.y, -halfDepth));
                tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 1);
                tris.Add(idx); tris.Add(idx + 3); tris.Add(idx + 2);
            }

            var mesh = new Mesh { name = "CrescentMoon" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            AssetDatabase.CreateAsset(mesh, CrescentMoonMeshPath);
            AssetDatabase.SaveAssets();
            return mesh;
        }

        private static Bounds ComputePrefabBounds(GameObject prefab)
        {
            var temp = Object.Instantiate(prefab);
            try { return ComputeInstanceBounds(temp); }
            finally { Object.DestroyImmediate(temp); }
        }

        private static Bounds ComputeInstanceBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.5f);
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        private static Bounds ComputeLocalBounds(GameObject go)
        {
            var mfs = go.GetComponentsInChildren<MeshFilter>(true);
            if (mfs.Length == 0) return new Bounds(Vector3.zero, Vector3.one * 0.5f);
            bool init = false;
            Bounds b = new Bounds();
            Matrix4x4 inv = go.transform.worldToLocalMatrix;
            foreach (var mf in mfs)
            {
                if (mf.sharedMesh == null) continue;
                Bounds mb = mf.sharedMesh.bounds;
                Matrix4x4 toRoot = inv * mf.transform.localToWorldMatrix;
                Vector3 c = toRoot.MultiplyPoint3x4(mb.center);
                Vector3 e = Vector3.Scale(mb.extents, mf.transform.lossyScale);
                if (!init) { b = new Bounds(c, e * 2f); init = true; }
                else { b.Encapsulate(c + e); b.Encapsulate(c - e); }
            }
            return init ? b : new Bounds(Vector3.zero, Vector3.one * 0.5f);
        }

        private static void EnsureDirs()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder("Assets/Materials/Props")) AssetDatabase.CreateFolder("Assets/Materials", "Props");
            if (!AssetDatabase.IsValidFolder("Assets/Models")) AssetDatabase.CreateFolder("Assets", "Models");
            if (!AssetDatabase.IsValidFolder("Assets/Models/Props")) AssetDatabase.CreateFolder("Assets/Models", "Props");
        }

        private static Material GetOrCreateMaterial(string assetPath, Color baseColor, float smoothness, Color? emission = null)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            else mat.color = baseColor;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
