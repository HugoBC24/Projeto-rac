using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;
using UnityEngine;
using ProjectRac.Editor.Enemy;
using ProjectRac.Enemy;

namespace ProjectRac.Editor.Map
{
    /// <summary>
    /// Surgical in-place NavMesh blocker for Dining Room table/chairs and Library furniture + Boss advance tuning.
    /// Never destroys existing scene furniture.
    /// </summary>
    public static class DiningTableNavMeshAndBossTuneBuilder
    {
        private const string GameScenePath = "Assets/Scenes/Game.unity";
        private const int NotWalkableArea = 1; // Unity built-in "Not Walkable" NavMesh area

        [MenuItem("Tools/Fix Dining & Library NavMesh and Tune Boss Advance")]
        public static void ApplyAll()
        {
            // 1. Update Boss_Cuidadora.prefab first so prefab and scene stay in sync
            GameObject bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossCuidadoraAssetSetup.PrefabPath);
            if (bossPrefab != null)
            {
                using (var scope = new PrefabUtility.EditPrefabContentsScope(BossCuidadoraAssetSetup.PrefabPath))
                {
                    var prefabAI = scope.prefabContentsRoot.GetComponent<EnemyRangedAI>();
                    if (prefabAI != null) ConfigureBossAdvance(prefabAI);
                }
            }

            // 2. Open Game.unity and apply in-place NavMesh modifiers + Boss instance tuning
            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

            // 2a. Dining Room Table & 6 Chairs (Mesa_SalaDeJantar)
            GameObject diningTable = GameObject.Find("Mesa_SalaDeJantar");
            if (diningTable != null)
            {
                ApplyNotWalkableModifier(diningTable);
                ApplyNotWalkableVolume(diningTable, new Vector3(0f, 0.90f, 0f), new Vector3(3.35f, 1.80f, 5.45f));
                Debug.Log("[DiningTableNavMeshAndBossTuneBuilder] Mesa_SalaDeJantar bloqueada no NavMesh (Not Walkable).");
            }

            // 2b. Library Furniture (Reading Table, Reading Chair, Bookshelves & Puzzle Pedestals — keep Rug walkable!)
            GameObject readTable = GameObject.Find("Library_ReadingTable");
            if (readTable != null)
            {
                ApplyNotWalkableModifier(readTable);
                ApplyNotWalkableVolume(readTable, new Vector3(0f, 0.70f, 0f), new Vector3(1.65f, 1.40f, 1.10f));
            }

            GameObject readChair = GameObject.Find("Library_ReadingChair");
            if (readChair != null)
            {
                ApplyNotWalkableModifier(readChair);
                ApplyNotWalkableVolume(readChair, new Vector3(0f, 0.65f, 0f), new Vector3(0.95f, 1.30f, 0.95f));
            }

            GameObject libDecor = GameObject.Find("Mansion_LibraryDecor");
            if (libDecor != null)
            {
                foreach (Transform ch in libDecor.transform)
                {
                    if (ch.name.Contains("Bookshelf") || ch.name.Contains("Table") || ch.name.Contains("Chair"))
                    {
                        ApplyNotWalkableModifier(ch.gameObject);
                    }
                }
            }

            GameObject libPuzzle = GameObject.Find("Mansion_LibraryPuzzle");
            if (libPuzzle != null)
            {
                foreach (Transform ch in libPuzzle.transform)
                {
                    string low = ch.name.ToLowerInvariant();
                    if (low.Contains("pedestal") || low.Contains("reliquary") || low.Contains("table") || low.Contains("stand") || low.Contains("desk"))
                    {
                        ApplyNotWalkableModifier(ch.gameObject);
                        Bounds b = ComputeHierarchyBounds(ch);
                        if (b.size.sqrMagnitude > 0.05f)
                        {
                            Vector3 localCenter = ch.InverseTransformPoint(b.center);
                            ApplyNotWalkableVolume(ch.gameObject, localCenter, b.size + new Vector3(0.18f, 0.40f, 0.18f));
                        }
                    }
                }
            }

            // 2c. Tune Boss_Cuidadora instance in Game.unity
            foreach (var ai in Object.FindObjectsByType<EnemyRangedAI>(FindObjectsInactive.Include))
            {
                if (ai != null && ai.name.Contains("Boss_Cuidadora"))
                {
                    ConfigureBossAdvance(ai);
                }
            }

            // 2d. Rebake all NavMeshSurfaces in Game.unity
            int rebaked = 0;
            foreach (var surface in Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include))
            {
                if (surface == null) continue;
                surface.BuildNavMesh();
                EditorUtility.SetDirty(surface);
                rebaked++;
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[DiningTableNavMeshAndBossTuneBuilder] NavMesh da Sala de Jantar e Biblioteca corrigido ({rebaked} surfaces) e aproximação da Boss configurada.");
        }

        private static void ConfigureBossAdvance(EnemyRangedAI ai)
        {
            var so = new SerializedObject(ai);
            SetFloat(so, "attackRange", 11.5f);
            SetFloat(so, "attackExitRange", 14.0f);
            SetBool(so, "advanceWhileAttacking", true);
            SetFloat(so, "advanceStopDistance", 6.5f);
            SetFloat(so, "advanceAttackSpeed", 2.6f);
            SetBool(so, "disableRetreat", true);
            SetBool(so, "alwaysFacePlayer", true);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ai);
        }

        private static void ApplyNotWalkableModifier(GameObject go)
        {
            var mod = go.GetComponent<NavMeshModifier>() ?? go.AddComponent<NavMeshModifier>();
            mod.overrideArea = true;
            mod.area = NotWalkableArea;
            EditorUtility.SetDirty(mod);
        }

        private static void ApplyNotWalkableVolume(GameObject go, Vector3 center, Vector3 size)
        {
            var vol = go.GetComponent<NavMeshModifierVolume>() ?? go.AddComponent<NavMeshModifierVolume>();
            vol.center = center;
            vol.size = size;
            vol.area = NotWalkableArea;
            EditorUtility.SetDirty(vol);
        }

        private static Bounds ComputeHierarchyBounds(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(root.position, Vector3.zero);
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        private static void SetFloat(SerializedObject so, string propName, float value)
        {
            var p = so.FindProperty(propName);
            if (p != null) p.floatValue = value;
        }

        private static void SetBool(SerializedObject so, string propName, bool value)
        {
            var p = so.FindProperty(propName);
            if (p != null) p.boolValue = value;
        }
    }
}
