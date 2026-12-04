using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ProjectRac.Interaction;
using ProjectRac.Inventory;
using ProjectRac.Weapons;

namespace ProjectRac.Editor.Map
{
    /// <summary>
    /// 1. Restores Cama_QuartoFilha, Armario_QuartoFilha, and Tapete_QuartoFilha bit-for-bit
    ///    from _TempRecovery_63ce4ed.unity into their exact original world positions (parented under MansionLoot).
    /// 2. Swaps remaining GaveteiroVazio_* dressers to exact clones of GaveteiroVazio_CorredorF1
    ///    while preserving 100% of all contained items.
    /// 3. Cleanly remodels Kitchen_PrepIsland (middle island in Kitchen) with closed solid cabinetry,
    ///    2 flush drawers (with Drawer_BackWall) and neat kitchen props, preserving any contained items.
    /// </summary>
    public static class MansionRestoreAndKitchenBuilder
    {
        private const string GameScenePath = "Assets/Scenes/Game.unity";
        private const string RecoveryScenePath = "Assets/Scenes/_TempRecovery_63ce4ed.unity";
        private const string MatDir = "Assets/Materials/Props";
        private const string DrawerOpenClipPath = "Assets/Audios/SFX/sfx_drawer_open.ogg";
        private const string DrawerCloseClipPath = "Assets/Audios/SFX/sfx_drawer_close.ogg";

        [MenuItem("Tools/Restore Daughter Room, Sync Remaining Dressers & Remodel Kitchen Island")]
        public static void ApplyAll()
        {
            var mainScene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

            RestoreDaughterRoomFromRecovery(mainScene);
            SwapRemainingDressersToReference();
            RemodelKitchenPrepIsland();
            SyncAllDresserBackWallsInPlace();

            EditorSceneManager.MarkSceneDirty(mainScene);
            EditorSceneManager.SaveScene(mainScene);

            Debug.Log("[MansionRestoreAndKitchenBuilder] Quarto da Filha restaurado, gaveteiros padronizados e ilha da cozinha remodelada!");
        }

        [MenuItem("Tools/Fix Rotated Dresser BackWalls In-Place")]
        public static void FixAllDresserBackWallsOnly()
        {
            var mainScene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            SyncAllDresserBackWallsInPlace();
            EditorSceneManager.MarkSceneDirty(mainScene);
            EditorSceneManager.SaveScene(mainScene);
            Debug.Log("[MansionRestoreAndKitchenBuilder] Todos os Drawer_BackWall padronizados in-place!");
        }

        private static void SyncAllDresserBackWallsInPlace()
        {
            int fixedCount = 0;
            foreach (var dc in Object.FindObjectsByType<DrawerController>(FindObjectsInactive.Include))
            {
                if (dc == null || dc.transform.parent == null) continue;
                string parentName = dc.transform.parent.name;
                string pLow = parentName.ToLowerInvariant();
                if (pLow.Contains("parentsdesk") || pLow.Contains("kitchen_prepisland")) continue;

                Transform back = dc.transform.Find("Drawer_BackWall");
                if (back == null) continue;

                // Flush with Left (-0.414) / Right (+0.414) and height 0.21, sitting cleanly at z = -0.205
                back.localPosition = new Vector3(0f, 0f, -0.205f);
                back.localRotation = Quaternion.identity;
                back.localScale = new Vector3(0.858f, 0.21f, 0.03f);
                EditorUtility.SetDirty(back);
                fixedCount++;
            }
            Debug.Log($"[MansionRestoreAndKitchenBuilder] {fixedCount} Drawer_BackWall ajustados in-place para (0,0,-0.205) scale=(0.858,0.21,0.03).");
        }

        private static void RestoreDaughterRoomFromRecovery(Scene mainScene)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(RecoveryScenePath) == null)
            {
                Debug.LogWarning($"[MansionRestoreAndKitchenBuilder] Cena de recuperação não encontrada em {RecoveryScenePath}.");
                return;
            }

            Scene recScene = EditorSceneManager.OpenScene(RecoveryScenePath, OpenSceneMode.Additive);
            try
            {
                GameObject mansionLoot = FindInScene(mainScene, "MansionLoot");
                Transform targetParent = mansionLoot != null ? mansionLoot.transform : null;

                string[] toRecover = { "Cama_QuartoFilha", "Armario_QuartoFilha", "Tapete_QuartoFilha" };
                int recovered = 0;

                foreach (string objName in toRecover)
                {
                    // Skip if already present in mainScene
                    if (FindInScene(mainScene, objName) != null) continue;

                    GameObject src = FindInScene(recScene, objName);
                    if (src == null)
                    {
                        Debug.LogWarning($"[MansionRestoreAndKitchenBuilder] '{objName}' não encontrado na cena de recuperação.");
                        continue;
                    }

                    Vector3 worldPos = src.transform.position;
                    Quaternion worldRot = src.transform.rotation;
                    Vector3 worldScale = src.transform.lossyScale;

                    GameObject copy = Object.Instantiate(src);
                    copy.name = objName;
                    SceneManager.MoveGameObjectToScene(copy, mainScene);

                    // Set exact world transform BEFORE parenting cleanly under MansionLoot
                    copy.transform.SetPositionAndRotation(worldPos, worldRot);
                    copy.transform.localScale = worldScale;
                    if (targetParent != null) copy.transform.SetParent(targetParent, true);

                    EditorUtility.SetDirty(copy);
                    recovered++;
                    Debug.Log($"[MansionRestoreAndKitchenBuilder] Restaurado '{objName}' em {worldPos} rot={worldRot.eulerAngles}");
                }

                Debug.Log($"[MansionRestoreAndKitchenBuilder] Total de móveis restaurados no Quarto da Filha: {recovered}/3.");
            }
            finally
            {
                EditorSceneManager.CloseScene(recScene, true);
            }
        }

        private static GameObject FindInScene(Scene scene, string exactName)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                {
                    if (tr.name == exactName) return tr.gameObject;
                }
            }
            return null;
        }

        private static void SwapRemainingDressersToReference()
        {
            GameObject refDresser = GameObject.Find("GaveteiroVazio_CorredorF1");
            if (refDresser == null) return;

            string[] targets =
            {
                "GaveteiroVazio_SalaDeJantar",
                "GaveteiroVazio_Suite",
                "GaveteiroVazio_CorredorNorteF2"
            };

            int swapped = 0;
            foreach (string targetName in targets)
            {
                GameObject oldDresser = GameObject.Find(targetName);
                if (oldDresser == null || oldDresser == refDresser) continue;

                // Detach and preserve ALL gameplay items (e.g. HealthPickup_Floor1 / Floor2!)
                var savedItems = new List<(GameObject go, MonoBehaviour interactable, bool inBottom, Quaternion rot)>();
                var seen = new HashSet<GameObject>();
                foreach (var mb in oldDresser.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (mb == null || mb is DrawerController) continue;
                    bool isItem = mb is SlingshotPickup || mb is SlingshotAmmoPickup || mb is ShotgunPickup
                               || mb is KeyItemPickup || mb is HealthItemPickup || mb is ClockPiecePickup
                               || mb is InspectableNote;
                    if (!isItem || !seen.Add(mb.gameObject)) continue;
                    var dc = mb.GetComponentInParent<DrawerController>();
                    bool inBottom = dc != null && dc.name.ToLowerInvariant().Contains("bottom");
                    savedItems.Add((mb.gameObject, mb, inBottom, mb.transform.localRotation));
                    mb.transform.SetParent(null, true);
                }

                Transform parent = oldDresser.transform.parent;
                Vector3 pos = oldDresser.transform.position;
                Quaternion rot = oldDresser.transform.rotation;
                int sibIdx = oldDresser.transform.GetSiblingIndex();

                GameObject clone = Object.Instantiate(refDresser, parent);
                clone.name = targetName;
                clone.transform.SetPositionAndRotation(pos, rot);
                clone.transform.SetSiblingIndex(sibIdx);

                // Strip any item cloned from refDresser so we never duplicate pickups
                var toStrip = new List<GameObject>();
                foreach (var mb in clone.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (mb == null || mb is DrawerController) continue;
                    bool isItem = mb is SlingshotPickup || mb is SlingshotAmmoPickup || mb is ShotgunPickup
                               || mb is KeyItemPickup || mb is HealthItemPickup || mb is ClockPiecePickup
                               || mb is InspectableNote;
                    if (isItem && !toStrip.Contains(mb.gameObject)) toStrip.Add(mb.gameObject);
                }
                foreach (var g in toStrip) Object.DestroyImmediate(g);

                DrawerController topDrawer = null, bottomDrawer = null;
                foreach (var dc in clone.GetComponentsInChildren<DrawerController>(true))
                {
                    if (dc.name.ToLowerInvariant().Contains("bottom")) bottomDrawer = dc;
                    else topDrawer = dc;
                    var dso = new SerializedObject(dc);
                    var cp = dso.FindProperty("containedInteractable");
                    if (cp != null) cp.objectReferenceValue = null;
                    dso.ApplyModifiedPropertiesWithoutUndo();
                }

                foreach (var s in savedItems)
                {
                    DrawerController dest = (s.inBottom && bottomDrawer != null) ? bottomDrawer : topDrawer;
                    if (dest != null)
                    {
                        s.go.transform.SetParent(dest.transform, false);
                        s.go.transform.localPosition = new Vector3(0f, -0.02f, 0.02f);
                        s.go.transform.localRotation = s.rot;
                        var dso = new SerializedObject(dest);
                        var cp = dso.FindProperty("containedInteractable");
                        if (cp != null) cp.objectReferenceValue = s.interactable;
                        dso.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(dest);
                    }
                    else
                    {
                        s.go.transform.SetParent(clone.transform, true);
                    }
                }

                Object.DestroyImmediate(oldDresser);
                EditorUtility.SetDirty(clone);
                swapped++;
            }

            Debug.Log($"[MansionRestoreAndKitchenBuilder] {swapped} gaveteiros restantes padronizados por GaveteiroVazio_CorredorF1.");
        }

        private static void RemodelKitchenPrepIsland()
        {
            GameObject oldIsland = GameObject.Find("Kitchen_PrepIsland");
            if (oldIsland == null)
            {
                Debug.LogWarning("[MansionRestoreAndKitchenBuilder] Kitchen_PrepIsland não encontrado.");
                return;
            }

            // Preserve any contained items inside Left or Right island drawers!
            GameObject savedLeftItem = null;
            GameObject savedRightItem = null;
            foreach (var mb in oldIsland.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null || mb is DrawerController) continue;
                bool isItem = mb is HealthItemPickup || mb is KeyItemPickup || mb is SlingshotAmmoPickup
                           || mb is SlingshotPickup || mb is InspectableNote;
                if (!isItem) continue;
                var dc = mb.GetComponentInParent<DrawerController>();
                if (dc != null && dc.name.EndsWith("_R")) savedRightItem = mb.gameObject;
                else savedLeftItem = mb.gameObject;
                mb.transform.SetParent(null, true);
            }

            Transform parent = oldIsland.transform.parent;
            Vector3 pos = oldIsland.transform.position;
            Quaternion rot = oldIsland.transform.rotation;
            int sibIdx = oldIsland.transform.GetSiblingIndex();

            Object.DestroyImmediate(oldIsland);

            // Materials
            Material woodDark = GetOrCreateMaterial($"{MatDir}/KitchenIsland_WoodDark.mat", new Color(0.20f, 0.12f, 0.07f, 1f), 0.22f);
            Material woodTop = GetOrCreateMaterial($"{MatDir}/KitchenIsland_ButcherTop.mat", new Color(0.46f, 0.30f, 0.17f, 1f), 0.34f);
            Material woodDrawer = GetOrCreateMaterial($"{MatDir}/KitchenIsland_WoodDrawer.mat", new Color(0.30f, 0.18f, 0.10f, 1f), 0.25f);
            Material brassMat = GetOrCreateMaterial($"{MatDir}/KitchenIsland_Brass.mat", new Color(0.80f, 0.64f, 0.25f, 1f), 0.72f);
            Material boardMat = GetOrCreateMaterial($"{MatDir}/KitchenIsland_CuttingBoard.mat", new Color(0.68f, 0.52f, 0.32f, 1f), 0.18f);
            Material copperMat = GetOrCreateMaterial($"{MatDir}/KitchenIsland_Copper.mat", new Color(0.74f, 0.40f, 0.22f, 1f), 0.78f);
            Material ceramicMat = GetOrCreateMaterial($"{MatDir}/KitchenIsland_Ceramic.mat", new Color(0.88f, 0.85f, 0.78f, 1f), 0.45f);

            AudioClip openClip = AssetDatabase.LoadAssetAtPath<AudioClip>(DrawerOpenClipPath);
            AudioClip closeClip = AssetDatabase.LoadAssetAtPath<AudioClip>(DrawerCloseClipPath);

            GameObject island = new GameObject("Kitchen_PrepIsland");
            island.transform.SetParent(parent, false);
            island.transform.SetPositionAndRotation(pos, rot);
            island.transform.SetSiblingIndex(sibIdx);

            // 1. Thick overhanging butcher-block countertop (y = 0.85 .. 0.93)
            CreatePart(island.transform, "Island_Top", new Vector3(0f, 0.89f, 0f), new Vector3(2.12f, 0.08f, 1.04f), woodTop, keepCollider: true);

            // 2. Clean solid Victorian base cabinet (y = 0.00 .. 0.85, front faces -Z)
            CreatePart(island.transform, "Island_BasePlinth", new Vector3(0f, 0.05f, 0f), new Vector3(1.94f, 0.10f, 0.88f), woodDark, keepCollider: true);
            CreatePart(island.transform, "Island_LowerBody", new Vector3(0f, 0.32f, 0f), new Vector3(1.98f, 0.46f, 0.92f), woodDark, keepCollider: true);
            CreatePart(island.transform, "Island_SideL", new Vector3(-0.96f, 0.70f, 0f), new Vector3(0.06f, 0.30f, 0.92f), woodDark, keepCollider: true);
            CreatePart(island.transform, "Island_SideR", new Vector3(0.96f, 0.70f, 0f), new Vector3(0.06f, 0.30f, 0.92f), woodDark, keepCollider: true);
            CreatePart(island.transform, "Island_CenterDivider", new Vector3(0f, 0.70f, 0f), new Vector3(0.08f, 0.30f, 0.92f), woodDark, keepCollider: true);
            CreatePart(island.transform, "Island_BackPanel", new Vector3(0f, 0.70f, 0.43f), new Vector3(1.98f, 0.30f, 0.06f), woodDark, keepCollider: true);
            CreatePart(island.transform, "Island_FrontApronTop", new Vector3(0f, 0.835f, -0.44f), new Vector3(1.98f, 0.03f, 0.04f), woodDark);
            CreatePart(island.transform, "Island_FrontDividerMid", new Vector3(0f, 0.56f, -0.44f), new Vector3(1.98f, 0.03f, 0.04f), woodDark);

            // Decorative paneled cabinet doors on the lower front (-Z) and rear (+Z) faces
            CreatePart(island.transform, "CabinetDoor_FrontL", new Vector3(-0.48f, 0.32f, -0.465f), new Vector3(0.84f, 0.40f, 0.025f), woodDrawer);
            CreatePart(island.transform, "CabinetDoor_FrontR", new Vector3(0.48f, 0.32f, -0.465f), new Vector3(0.84f, 0.40f, 0.025f), woodDrawer);
            CreatePart(island.transform, "CabinetKnob_FrontL", new Vector3(-0.14f, 0.36f, -0.49f), new Vector3(0.04f, 0.04f, 0.04f), brassMat);
            CreatePart(island.transform, "CabinetKnob_FrontR", new Vector3(0.14f, 0.36f, -0.49f), new Vector3(0.04f, 0.04f, 0.04f), brassMat);
            CreatePart(island.transform, "CabinetPanel_RearL", new Vector3(-0.48f, 0.32f, 0.465f), new Vector3(0.84f, 0.40f, 0.025f), woodDrawer);
            CreatePart(island.transform, "CabinetPanel_RearR", new Vector3(0.48f, 0.32f, 0.465f), new Vector3(0.84f, 0.40f, 0.025f), woodDrawer);

            // 3. Two clean inset sliding drawers (Left & Right, sliding out toward -Z) with Drawer_BackWall!
            BuildIslandDrawer(island.transform, "KitchenIsland_Drawer_L", new Vector3(-0.48f, 0.695f, -0.02f), woodDrawer, brassMat, openClip, closeClip, savedLeftItem);
            BuildIslandDrawer(island.transform, "KitchenIsland_Drawer_R", new Vector3(0.48f, 0.695f, -0.02f), woodDrawer, brassMat, openClip, closeClip, savedRightItem);

            // 4. Clean grounded props on top of the countertop (top surface y = 0.93)
            CreatePart(island.transform, "CuttingBoard", new Vector3(-0.48f, 0.945f, -0.04f), new Vector3(0.46f, 0.03f, 0.34f), boardMat);
            CreateCylinder(island.transform, "CopperPot_Body", new Vector3(0.42f, 1.02f, 0.06f), new Vector3(0.28f, 0.09f, 0.28f), copperMat);
            CreateCylinder(island.transform, "CopperPot_Lid", new Vector3(0.42f, 1.115f, 0.06f), new Vector3(0.30f, 0.014f, 0.30f), copperMat);
            CreatePart(island.transform, "CopperPot_Knob", new Vector3(0.42f, 1.145f, 0.06f), new Vector3(0.05f, 0.04f, 0.05f), brassMat);
            CreateCylinder(island.transform, "SpiceJar_1", new Vector3(0.76f, 1.01f, -0.18f), new Vector3(0.11f, 0.08f, 0.11f), ceramicMat);
            CreateCylinder(island.transform, "SpiceJar_2", new Vector3(0.62f, 0.995f, -0.24f), new Vector3(0.09f, 0.065f, 0.09f), ceramicMat);

            EditorUtility.SetDirty(island);
        }

        private static void BuildIslandDrawer(
            Transform island, string name, Vector3 localPos, Material woodMat, Material brassMat,
            AudioClip openClip, AudioClip closeClip, GameObject containedItem)
        {
            GameObject drawer = new GameObject(name);
            drawer.transform.SetParent(island, false);
            drawer.transform.localPosition = localPos;

            // Clean 5-sided drawer box (Bottom + Front + Left + Right + Drawer_BackWall)
            CreatePart(drawer.transform, "Front", new Vector3(0f, 0f, -0.44f), new Vector3(0.86f, 0.24f, 0.04f), woodMat);
            CreatePart(drawer.transform, "Bottom", new Vector3(0f, -0.105f, -0.02f), new Vector3(0.80f, 0.03f, 0.80f), woodMat);
            CreatePart(drawer.transform, "Side_L", new Vector3(-0.39f, -0.01f, -0.02f), new Vector3(0.03f, 0.19f, 0.80f), woodMat);
            CreatePart(drawer.transform, "Side_R", new Vector3(0.39f, -0.01f, -0.02f), new Vector3(0.03f, 0.19f, 0.80f), woodMat);
            CreatePart(drawer.transform, "Drawer_BackWall", new Vector3(0f, -0.01f, 0.37f), new Vector3(0.80f, 0.19f, 0.03f), woodMat);
            CreatePart(drawer.transform, "Handle", new Vector3(0f, 0.01f, -0.475f), new Vector3(0.18f, 0.035f, 0.04f), brassMat);

            var col = drawer.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0f, -0.44f);
            col.size = new Vector3(0.86f, 0.24f, 0.12f);

            var dc = drawer.AddComponent<DrawerController>();
            var so = new SerializedObject(dc);
            var dtProp = so.FindProperty("drawerTransform");
            if (dtProp != null) dtProp.objectReferenceValue = drawer.transform;
            var axisProp = so.FindProperty("localSlideAxis");
            if (axisProp != null) axisProp.vector3Value = new Vector3(0f, 0f, -1f);
            var distProp = so.FindProperty("slideDistance");
            if (distProp != null) distProp.floatValue = 0.42f;
            var speedProp = so.FindProperty("slideSpeed");
            if (speedProp != null) speedProp.floatValue = 8f;
            if (openClip != null)
            {
                var p = so.FindProperty("openSound");
                if (p != null) p.objectReferenceValue = openClip;
            }
            if (closeClip != null)
            {
                var p = so.FindProperty("closeSound");
                if (p != null) p.objectReferenceValue = closeClip;
            }

            if (containedItem != null)
            {
                containedItem.transform.SetParent(drawer.transform, false);
                containedItem.transform.localPosition = new Vector3(0f, -0.04f, -0.10f);
                MonoBehaviour itemMb = containedItem.GetComponent<IInteractable>() as MonoBehaviour;
                var cp = so.FindProperty("containedInteractable");
                if (cp != null && itemMb != null) cp.objectReferenceValue = itemMb;
                EditorUtility.SetDirty(containedItem);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(dc);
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
            else mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreatePart(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider = false)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = localScale;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
        }

        private static void CreateCylinder(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
        }
    }
}
