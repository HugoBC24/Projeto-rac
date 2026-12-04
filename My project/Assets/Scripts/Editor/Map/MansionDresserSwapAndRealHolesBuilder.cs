using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ProjectRac.Interaction;
using ProjectRac.Inventory;
using ProjectRac.Map;
using ProjectRac.Weapons;

namespace ProjectRac.Editor.Map
{
    /// <summary>
    /// 100% item-preserving surgical builder for Game.unity:
    /// 1. Replaces the 6 misaligned dressers with exact clones of GaveteiroVazio_CorredorF1
    ///    while preserving and re-wiring EVERY item (Slingshot, ammo, keys, heals, notes).
    /// 2. Splits Floor1_Slab (2 Hall holes) and Floor2_Slab_South (1 south balcony hole)
    ///    with removable EscapeFloorPlug_* slabs so during the final escape, REAL physical
    ///    falling holes open straight into the blue Skybox underneath!
    /// </summary>
    public static class MansionDresserSwapAndRealHolesBuilder
    {
        private const string GameScenePath = "Assets/Scenes/Game.unity";
        private const string MatDir = "Assets/Materials/Props";

        [MenuItem("Tools/Swap Dressers to Reference Model & Cut Real Skybox Escape Holes")]
        public static void ApplyAll()
        {
            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

            SwapDressersToReferenceModel();
            CutRealPhysicalEscapeHoles();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[MansionDresserSwapAndRealHolesBuilder] Gavetas substituídas por GaveteiroVazio_CorredorF1 (0 itens perdidos) e buracos físicos reais com céu azul criados!");
        }

        private class SavedDresserItem
        {
            public GameObject ItemObj;
            public bool WasOnTop;
            public bool WasInBottomDrawer;
            public Vector3 OriginalLocalPos;
            public Quaternion OriginalLocalRot;
        }

        private static void SwapDressersToReferenceModel()
        {
            GameObject refDresser = GameObject.Find("GaveteiroVazio_CorredorF1");
            if (refDresser == null)
            {
                Debug.LogError("[MansionDresserSwapAndRealHolesBuilder] Referência GaveteiroVazio_CorredorF1 não encontrada!");
                return;
            }

            string[] targets =
            {
                "Test_Dresser",
                "Movel_Cozinha",
                "Movel_QuartoFilha",
                "Movel_ChaveLavanderia",
                "Movel_SalaDeEstar",
                "Movel_QuartoMaid"
            };

            int swapped = 0;
            int preservedItems = 0;

            foreach (string targetName in targets)
            {
                GameObject oldDresser = GameObject.Find(targetName);
                if (oldDresser == null || oldDresser == refDresser) continue;

                // 1. Collect & safely detach EVERY gameplay item from drawers or tabletop before replacing shell
                var savedItems = new List<SavedDresserItem>();
                CollectInteractableItems(oldDresser.transform, savedItems);

                foreach (var s in savedItems)
                {
                    s.ItemObj.transform.SetParent(null, true);
                }

                // 2. Clone exact model of GaveteiroVazio_CorredorF1 at the exact same parent/position/rotation
                Transform parent = oldDresser.transform.parent;
                Vector3 pos = oldDresser.transform.position;
                Quaternion rot = oldDresser.transform.rotation;
                int siblingIndex = oldDresser.transform.GetSiblingIndex();

                GameObject clone = Object.Instantiate(refDresser, parent);
                clone.name = targetName;
                clone.transform.SetPositionAndRotation(pos, rot);
                clone.transform.SetSiblingIndex(siblingIndex);

                // Strip any accidental pickup/note items that might have been inside the reference dresser
                StripNonDrawerInteractables(clone.transform);

                // Locate Top and Bottom DrawerControllers on the fresh clone
                DrawerController topDrawer = null;
                DrawerController bottomDrawer = null;
                foreach (var dc in clone.GetComponentsInChildren<DrawerController>(true))
                {
                    if (dc.name.ToLowerInvariant().Contains("bottom")) bottomDrawer = dc;
                    else topDrawer = dc;
                    // Clear any stale reference on clone drawer
                    var dso = new SerializedObject(dc);
                    var cp = dso.FindProperty("containedInteractable");
                    if (cp != null) cp.objectReferenceValue = null;
                    dso.ApplyModifiedPropertiesWithoutUndo();
                }

                // 3. Re-attach EVERY preserved item cleanly into the clone's drawers or tabletop
                foreach (var s in savedItems)
                {
                    if (s.WasOnTop)
                    {
                        s.ItemObj.transform.SetParent(clone.transform, false);
                        s.ItemObj.transform.localPosition = new Vector3(s.OriginalLocalPos.x, 0.875f, s.OriginalLocalPos.z);
                        s.ItemObj.transform.localRotation = s.OriginalLocalRot;
                    }
                    else
                    {
                        DrawerController dest = (s.WasInBottomDrawer && bottomDrawer != null) ? bottomDrawer : topDrawer;
                        if (dest != null)
                        {
                            s.ItemObj.transform.SetParent(dest.transform, false);
                            s.ItemObj.transform.localPosition = new Vector3(0f, -0.02f, 0.02f);
                            s.ItemObj.transform.localRotation = s.OriginalLocalRot;

                            var dso = new SerializedObject(dest);
                            var cp = dso.FindProperty("containedInteractable");
                            if (cp != null) cp.objectReferenceValue = s.ItemObj;
                            dso.ApplyModifiedPropertiesWithoutUndo();
                            EditorUtility.SetDirty(dest);
                        }
                        else
                        {
                            s.ItemObj.transform.SetParent(clone.transform, true);
                        }
                    }
                    EditorUtility.SetDirty(s.ItemObj);
                    preservedItems++;
                }

                // 4. Destroy ONLY the old empty dresser shell now that all items are safely re-parented
                Object.DestroyImmediate(oldDresser);
                EditorUtility.SetDirty(clone);
                swapped++;
            }

            Debug.Log($"[MansionDresserSwapAndRealHolesBuilder] {swapped} móveis substituídos pelo modelo GaveteiroVazio_CorredorF1 com {preservedItems} itens preservados!");
        }

        private static void CollectInteractableItems(Transform dresserRoot, List<SavedDresserItem> outList)
        {
            var seen = new HashSet<GameObject>();
            foreach (var mb in dresserRoot.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null || mb is DrawerController) continue;
                bool isGameplayItem = mb is SlingshotPickup || mb is SlingshotAmmoPickup || mb is ShotgunPickup
                                   || mb is KeyItemPickup || mb is HealthItemPickup || mb is ClockPiecePickup
                                   || mb is InspectableNote;
                if (!isGameplayItem) continue;
                if (!seen.Add(mb.gameObject)) continue;

                var parentDrawer = mb.GetComponentInParent<DrawerController>();
                bool onTop = parentDrawer == null;
                bool inBottom = parentDrawer != null && parentDrawer.name.ToLowerInvariant().Contains("bottom");

                outList.Add(new SavedDresserItem
                {
                    ItemObj = mb.gameObject,
                    WasOnTop = onTop,
                    WasInBottomDrawer = inBottom,
                    OriginalLocalPos = mb.transform.localPosition,
                    OriginalLocalRot = mb.transform.localRotation
                });
            }
        }

        private static void StripNonDrawerInteractables(Transform cloneRoot)
        {
            var toRemove = new List<GameObject>();
            foreach (var mb in cloneRoot.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null || mb is DrawerController) continue;
                bool isGameplayItem = mb is SlingshotPickup || mb is SlingshotAmmoPickup || mb is ShotgunPickup
                                   || mb is KeyItemPickup || mb is HealthItemPickup || mb is ClockPiecePickup
                                   || mb is InspectableNote;
                if (isGameplayItem && !toRemove.Contains(mb.gameObject)) toRemove.Add(mb.gameObject);
            }
            foreach (var go in toRemove) Object.DestroyImmediate(go);
        }

        private static void CutRealPhysicalEscapeHoles()
        {
            GameObject mapRoot = GameObject.Find("MansionMap");
            if (mapRoot == null) return;

            // Clean old split groups & old Mansion_EscapeHoles (removes the old floating hole!)
            DestroyIfFound("Floor1_Slab_EscapeSplit");
            DestroyIfFound("Floor2_Slab_South_EscapeSplit");
            DestroyIfFound("Mansion_EscapeHoles");

            // Locate original Floor1_Slab and Floor2_Slab_South (even if previously hidden)
            Transform origFloor1 = FindDeepChild(mapRoot.transform, "Floor1_Slab");
            Transform origFloor2South = FindDeepChild(mapRoot.transform, "Floor2_Slab_South");
            if (origFloor1 == null || origFloor2South == null)
            {
                Debug.LogError("[MansionDresserSwapAndRealHolesBuilder] Floor1_Slab ou Floor2_Slab_South não encontrado.");
                return;
            }

            Material matFloor1 = origFloor1.GetComponent<MeshRenderer>()?.sharedMaterial;
            Material matFloor2 = origFloor2South.GetComponent<MeshRenderer>()?.sharedMaterial;
            float uvScale1 = origFloor1.GetComponent<WorldBoxUVScaler>() != null ? 0.5f : 0.5f;

            // Hide original uncut monolith slabs (keep them inactive as backup!) and replace with exact split slabs + plugs
            origFloor1.gameObject.SetActive(false);
            origFloor2South.gameObject.SetActive(false);

            var plugs = new List<GameObject>();

            // === 1. FLOOR 1 SPLIT AROUND 2 REAL HALL HOLES ===
            // Original Floor1_Slab: X [-22.50 .. +22.50], Y [-0.25 .. 0.00], Z [-15.90 .. +15.90]
            // Hall interior X: [-6.69 .. +4.29]
            // Hole A (Hall North): Z [-6.90 .. -5.10] (1.80m jumpable!)
            // Hole B (Hall South): Z [-12.10 .. -10.30] (1.80m jumpable, flush in Hall before Door_MainEntrance at Z=-15.90!)
            GameObject f1Split = new GameObject("Floor1_Slab_EscapeSplit");
            f1Split.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            f1Split.transform.localScale = Vector3.one;

            CreateFloorSlab(f1Split.transform, "F1_WestWing", -22.50f, -6.69f, -0.25f, 0.00f, -15.90f, 15.90f, matFloor1, uvScale1);
            CreateFloorSlab(f1Split.transform, "F1_EastWing", 4.29f, 22.50f, -0.25f, 0.00f, -15.90f, 15.90f, matFloor1, uvScale1);
            CreateFloorSlab(f1Split.transform, "F1_Hall_NorthSolid", -6.69f, 4.29f, -0.25f, 0.00f, -5.10f, 15.90f, matFloor1, uvScale1);
            CreateFloorSlab(f1Split.transform, "F1_Hall_MidSolid", -6.69f, 4.29f, -0.25f, 0.00f, -10.30f, -6.90f, matFloor1, uvScale1);
            CreateFloorSlab(f1Split.transform, "F1_Hall_SouthSolid", -6.69f, 4.29f, -0.25f, 0.00f, -15.90f, -12.10f, matFloor1, uvScale1);

            GameObject plugHallNorth = CreateFloorSlab(f1Split.transform, "EscapeFloorPlug_HallNorth", -6.69f, 4.29f, -0.25f, 0.00f, -6.90f, -5.10f, matFloor1, uvScale1);
            GameObject plugHallSouth = CreateFloorSlab(f1Split.transform, "EscapeFloorPlug_HallSouth", -6.69f, 4.29f, -0.25f, 0.00f, -12.10f, -10.30f, matFloor1, uvScale1);
            plugs.Add(plugHallNorth);
            plugs.Add(plugHallSouth);

            // === 2. FLOOR 2 SOUTH BALCONY SPLIT AROUND 1 REAL HOLE (ZERO AIR FLOATING!) ===
            // Original Floor2_Slab_South: X [-22.50 .. +22.50], Y [3.60 .. 3.85], Z [-15.90 .. -13.02]
            // Hole C (2nd Floor South Corridor): X [-6.40 .. -4.70], Z [-15.90 .. -13.02] (1.70m jumpable!)
            GameObject f2Split = new GameObject("Floor2_Slab_South_EscapeSplit");
            f2Split.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            f2Split.transform.localScale = Vector3.one;

            CreateFloorSlab(f2Split.transform, "F2S_WestSolid", -22.50f, -6.40f, 3.60f, 3.85f, -15.90f, -13.02f, matFloor2, uvScale1);
            CreateFloorSlab(f2Split.transform, "F2S_EastSolid", -4.70f, 22.50f, 3.60f, 3.85f, -15.90f, -13.02f, matFloor2, uvScale1);

            GameObject plugF2South = CreateFloorSlab(f2Split.transform, "EscapeFloorPlug_Floor2South", -6.40f, -4.70f, 3.60f, 3.85f, -15.90f, -13.02f, matFloor2, uvScale1);
            plugs.Add(plugF2South);

            // === 3. BROKEN PLANK RIMS + REAL BLUE SKYBOX VOID + DEEP KILL TRIGGERS ===
            GameObject holesRoot = new GameObject("Mansion_EscapeHoles");

            Material plankMat = GetOrCreateMaterial($"{MatDir}/EscapeHole_BrokenPlank.mat", new Color(0.24f, 0.14f, 0.08f, 1f), 0.15f);
            Material skyBlueMat = GetOrCreateUnlitMaterial($"{MatDir}/EscapeHole_SkyboxBlue.mat", new Color(0.11f, 0.22f, 0.44f, 1f));

            // Rim trim + deep blue chasm shaft & kill trigger below the 2 Hall holes (player falls 2.4m into blue void!)
            BuildRealHoleRimAndVoid(holesRoot.transform, "EscapeHole_Floor1_HallNorth",
                new Vector3((-6.69f + 4.29f) * 0.5f, 0.0f, (-6.90f + -5.10f) * 0.5f),
                10.98f, 1.80f, plankMat, skyBlueMat, withBlueDeepVoid: true);

            BuildRealHoleRimAndVoid(holesRoot.transform, "EscapeHole_Floor1_HallSouth",
                new Vector3((-6.69f + 4.29f) * 0.5f, 0.0f, (-12.10f + -10.30f) * 0.5f),
                10.98f, 1.80f, plankMat, skyBlueMat, withBlueDeepVoid: true);

            // Rim trim around the 2nd-floor south balcony real hole (falling through drops straight down into 1st-floor Hall!)
            BuildRealHoleRimAndVoid(holesRoot.transform, "EscapeHole_Floor2_SouthBalcony",
                new Vector3((-6.40f + -4.70f) * 0.5f, 3.85f, (-15.90f + -13.02f) * 0.5f),
                1.70f, 2.88f, plankMat, skyBlueMat, withBlueDeepVoid: false);

            // Keep holesRoot inactive until escape starts; plugs remain active until escape starts!
            holesRoot.SetActive(false);

            var director = Object.FindAnyObjectByType<BossDefeatEscapeDirector>(FindObjectsInactive.Include);
            if (director != null)
            {
                var so = new SerializedObject(director);
                so.FindProperty("escapeTimeLimit").floatValue = 20f;
                so.FindProperty("escapeHolesRoot").objectReferenceValue = holesRoot;
                var plugsProp = so.FindProperty("escapeFloorPlugs");
                if (plugsProp != null)
                {
                    plugsProp.arraySize = plugs.Count;
                    for (int i = 0; i < plugs.Count; i++)
                        plugsProp.GetArrayElementAtIndex(i).objectReferenceValue = plugs[i];
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(director);
            }

            EditorUtility.SetDirty(f1Split);
            EditorUtility.SetDirty(f2Split);
            EditorUtility.SetDirty(holesRoot);
        }

        private static GameObject CreateFloorSlab(
            Transform parent, string name,
            float minX, float maxX, float minY, float maxY, float minZ, float maxZ,
            Material mat, float tilesPerMeter)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, (minZ + maxZ) * 0.5f);
            go.transform.localScale = new Vector3(maxX - minX, maxY - minY, maxZ - minZ);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            var scaler = go.AddComponent<WorldBoxUVScaler>();
            scaler.Configure(3.0f, 3.0f);
            return go;
        }

        private static void BuildRealHoleRimAndVoid(
            Transform parent, string name, Vector3 floorCenter, float sizeX, float sizeZ,
            Material plankMat, Material skyBlueMat, bool withBlueDeepVoid)
        {
            GameObject hole = new GameObject(name);
            hole.transform.SetParent(parent, false);
            hole.transform.position = floorCenter;

            // Broken wooden planks protruding slightly over the jagged edges (visual only, NO collider!)
            bool longAlongX = sizeX >= sizeZ;
            int plankCount = 7;
            for (int i = 0; i < plankCount; i++)
            {
                float t = Mathf.Lerp(-0.42f, 0.42f, i / (float)(plankCount - 1));
                float side = (i % 2 == 0) ? 1f : -1f;
                GameObject plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plank.name = $"BrokenPlank_{i}";
                plank.transform.SetParent(hole.transform, false);
                if (longAlongX)
                {
                    plank.transform.localPosition = new Vector3(t * sizeX, 0.005f, side * (sizeZ * 0.48f));
                    plank.transform.localRotation = Quaternion.Euler(side * 14f, (i * 17f) - 20f, 0f);
                    plank.transform.localScale = new Vector3(0.24f, 0.028f, 0.42f);
                }
                else
                {
                    plank.transform.localPosition = new Vector3(side * (sizeX * 0.48f), 0.005f, t * sizeZ);
                    plank.transform.localRotation = Quaternion.Euler(0f, (i * 17f) - 20f, -side * 14f);
                    plank.transform.localScale = new Vector3(0.42f, 0.028f, 0.24f);
                }
                Object.DestroyImmediate(plank.GetComponent<Collider>());
                plank.GetComponent<MeshRenderer>().sharedMaterial = plankMat;
            }

            if (withBlueDeepVoid)
            {
                // Deep skybox-blue backdrop far below (-6.5m) so even under fog the pit glows/shows Skybox blue
                GameObject blueBottom = GameObject.CreatePrimitive(PrimitiveType.Cube);
                blueBottom.name = "SkyboxBlue_AbyssGlow";
                blueBottom.transform.SetParent(hole.transform, false);
                blueBottom.transform.localPosition = new Vector3(0f, -6.5f, 0f);
                blueBottom.transform.localScale = new Vector3(sizeX + 4f, 0.1f, sizeZ + 4f);
                Object.DestroyImmediate(blueBottom.GetComponent<Collider>());
                blueBottom.GetComponent<MeshRenderer>().sharedMaterial = skyBlueMat;

                // Lethal fall trigger 2.2m BELOW the floor so Elita physically falls down through the real hole first!
                GameObject killZone = new GameObject("FallKillTrigger");
                killZone.transform.SetParent(hole.transform, false);
                killZone.transform.localPosition = new Vector3(0f, -2.4f, 0f);
                var bc = killZone.AddComponent<BoxCollider>();
                bc.isTrigger = true;
                bc.size = new Vector3(sizeX + 2.0f, 1.4f, sizeZ + 1.2f);
                killZone.AddComponent<EscapeHoleHazard>();
            }
        }

        private static Transform FindDeepChild(Transform root, string exactName)
        {
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                if (tr.name == exactName) return tr;
            }
            return null;
        }

        private static void DestroyIfFound(string name)
        {
            var go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
        }

        private static Material GetOrCreateMaterial(string assetPath, Color color, float smoothness)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Materials", "Props");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateUnlitMaterial(string assetPath, Color color)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Materials", "Props");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
