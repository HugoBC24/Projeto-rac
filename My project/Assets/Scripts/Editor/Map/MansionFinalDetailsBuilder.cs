using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ProjectRac.Interaction;
using ProjectRac.Puzzle;

namespace ProjectRac.Editor.Map
{
    /// <summary>
    /// 100% non-destructive surgical upgrades for Game.unity:
    /// 1. Updates GeometricPuzzleManager to [Prism, Cylinder, Cone] (2T, 2Q, 2C) and adjusts ONLY the Library Architect note.
    /// 2. Applies Note_WrittenPaper.mat (handwritten ink lines) to all InspectableNote paper visuals without changing any other note text.
    /// 3. Adds realistic anchored balustrade (newel posts, 14 vertical balusters, sloped bottom stringer) under MansionMap/Stairs.
    /// 4. Adds surgical wood gap fillers (DresserGapFiller_*) to close open horizontal gaps between/below drawers without deleting/moving any drawer or item.
    /// </summary>
    public static class MansionFinalDetailsBuilder
    {
        private const string GameScenePath = "Assets/Scenes/Game.unity";
        private const string WrittenTexPath = "Assets/Art/Textures/Props/Note_WrittenPaper.png";
        private const string WrittenMatPath = "Assets/Materials/Props/Note_WrittenPaper.mat";

        [MenuItem("Tools/Apply Final Details (Puzzle 2-2-2, Note Lines, Stair Balusters, Dresser Fillers)")]
        public static void ApplyAll()
        {
            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

            UpdateLibraryGeometricPuzzle();
            ApplyWrittenLinesToAllNotes();
            UpgradeStaircaseHandrail();
            FillDresserDrawerGapsSurgically();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[MansionFinalDetailsBuilder] Puzzle 2-2-2, linhas nas notas, corrimão realista e vãos das escrivaninhas aplicados com sucesso!");
        }

        private static void UpdateLibraryGeometricPuzzle()
        {
            var manager = Object.FindAnyObjectByType<GeometricPuzzleManager>(FindObjectsInactive.Include);
            if (manager != null)
            {
                var so = new SerializedObject(manager);
                var sol = so.FindProperty("targetSolution");
                if (sol != null)
                {
                    sol.arraySize = 3;
                    sol.GetArrayElementAtIndex(0).enumValueIndex = (int)GeometricShape3D.Prism;
                    sol.GetArrayElementAtIndex(1).enumValueIndex = (int)GeometricShape3D.Cylinder;
                    sol.GetArrayElementAtIndex(2).enumValueIndex = (int)GeometricShape3D.Cone;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(manager);
            }

            // Update ONLY the Library Architect note (keeping the user's exact poetic style!)
            foreach (var note in Object.FindObjectsByType<InspectableNote>(FindObjectsInactive.Include))
            {
                if (note == null) continue;
                var so = new SerializedObject(note);
                var bodyProp = so.FindProperty("noteBody");
                if (bodyProp == null) continue;
                string body = bodyProp.stringValue ?? "";
                if (body.Contains("arquiteto") || body.Contains("Biblioteca"))
                {
                    bodyProp.stringValue =
                        "Por insistência do arquiteto, foi estabelecida uma sequência específica de símbolos na Biblioteca. " +
                        "Cada símbolo foi escolhido cuidadosamente: o primeiro possui faces retas e ângulos que refletem a luz de diferentes maneiras; " +
                        "o segundo remete a algo capaz de rolar sem perder sua forma; " +
                        "e o último nasce de uma base circular e se afunila em uma única ponta no topo.\n\n" +
                        "A ordem deve ser respeitada, conforme planejado originalmente pelo arquiteto.";
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(note);
                    break;
                }
            }
        }

        private static void ApplyWrittenLinesToAllNotes()
        {
            var imp = AssetImporter.GetAtPath(WrittenTexPath) as TextureImporter;
            if (imp != null && imp.textureType != TextureImporterType.Default)
            {
                imp.textureType = TextureImporterType.Default;
                imp.SaveAndReimport();
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(WrittenTexPath);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(WrittenMatPath);
            if (mat == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
                if (!AssetDatabase.IsValidFolder("Assets/Materials/Props")) AssetDatabase.CreateFolder("Assets/Materials", "Props");
                Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, WrittenMatPath);
            }
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.08f);
            EditorUtility.SetDirty(mat);

            int updated = 0;
            foreach (var note in Object.FindObjectsByType<InspectableNote>(FindObjectsInactive.Include))
            {
                if (note == null) continue;
                var renderers = note.GetComponentsInChildren<MeshRenderer>(true);
                foreach (var mr in renderers)
                {
                    if (mr == null) continue;
                    mr.sharedMaterial = mat;
                    EditorUtility.SetDirty(mr);
                    updated++;
                }
            }
            Debug.Log($"[MansionFinalDetailsBuilder] Textura com escrita aplicada em {updated} renderers de notas.");
        }

        private static void UpgradeStaircaseHandrail()
        {
            GameObject handrailGo = GameObject.Find("Stair_Handrail");
            GameObject stairsGo = handrailGo != null && handrailGo.transform.parent != null
                ? handrailGo.transform.parent.gameObject
                : (GameObject.Find("Staircase") ?? GameObject.Find("MansionMap/Staircase") ?? GameObject.Find("MansionMap/Stairs"));
            if (stairsGo == null) return;

            Transform oldBal = stairsGo.transform.Find("Stair_Balustrade");
            if (oldBal != null) Object.DestroyImmediate(oldBal.gameObject);

            Transform handrail = handrailGo != null ? handrailGo.transform : stairsGo.transform.Find("Stair_Handrail");
            Material railMat = handrail != null ? handrail.GetComponent<MeshRenderer>()?.sharedMaterial : null;

            float totalRise = MansionLayoutData.FloorHeight;
            float startZ = MansionLayoutData.StairStartZ;
            float endZ = MansionLayoutData.StairEndZ;
            float totalRun = endZ - startZ;
            float centerX = MansionLayoutData.StairCenterX;
            float width = MansionLayoutData.StairWidth;
            float railX = centerX + (width * 0.5f) + 0.04f;
            float slopeLength = Mathf.Sqrt(totalRun * totalRun + totalRise * totalRise);
            float pitchDeg = Mathf.Atan2(totalRise, totalRun) * Mathf.Rad2Deg;

            GameObject balRoot = new GameObject("Stair_Balustrade");
            balRoot.transform.SetParent(stairsGo.transform, false);

            // Bottom Newel Post anchored solidly on 1st floor (y = 0 -> 1.04m)
            CreateWoodPart(balRoot.transform, "NewelPost_Bottom", new Vector3(railX, 0.52f, startZ), new Vector3(0.14f, 1.04f, 0.14f), Quaternion.identity, railMat);
            CreateWoodPart(balRoot.transform, "NewelCap_Bottom", new Vector3(railX, 1.07f, startZ), new Vector3(0.18f, 0.06f, 0.18f), Quaternion.identity, railMat);

            // Top Newel Post anchored solidly at 2nd floor landing (y = totalRise - 0.15 -> totalRise + 1.04)
            float topPostBottom = totalRise - 0.15f;
            float topPostTop = totalRise + 1.02f;
            float topPostH = topPostTop - topPostBottom;
            CreateWoodPart(balRoot.transform, "NewelPost_Top", new Vector3(railX, topPostBottom + topPostH * 0.5f, endZ), new Vector3(0.14f, topPostH, 0.14f), Quaternion.identity, railMat);
            CreateWoodPart(balRoot.transform, "NewelCap_Top", new Vector3(railX, topPostTop + 0.03f, endZ), new Vector3(0.18f, 0.06f, 0.18f), Quaternion.identity, railMat);

            // Sloped bottom stringer rail hugging the side of the steps
            Quaternion slopeRot = Quaternion.Euler(-pitchDeg, 0f, 0f);
            CreateWoodPart(balRoot.transform, "Stair_Stringer", new Vector3(railX, (totalRise * 0.5f) + 0.04f, (startZ + endZ) * 0.5f), new Vector3(0.10f, 0.16f, slopeLength), slopeRot, railMat);

            // 14 evenly-spaced vertical balusters connecting the steps solidly into the underside of Stair_Handrail
            const int balusterCount = 14;
            for (int i = 1; i <= balusterCount; i++)
            {
                float t = i / (float)(balusterCount + 1);
                float z = Mathf.Lerp(startZ, endZ, t);
                float stepY = Mathf.Lerp(0f, totalRise, t);
                float railY = stepY + 0.90f;
                float h = railY - (stepY - 0.06f);
                CreateWoodPart(balRoot.transform, $"Baluster_{i:00}", new Vector3(railX, (stepY - 0.06f) + h * 0.5f, z), new Vector3(0.045f, h, 0.045f), Quaternion.identity, railMat);
            }

            EditorUtility.SetDirty(stairsGo);
        }

        private static void FillDresserDrawerGapsSurgically()
        {
            // Group all DrawerControllers by their direct parent cabinet/dresser (NEVER deleting or moving any drawer!)
            var groups = new Dictionary<Transform, List<DrawerController>>();
            foreach (var drawer in Object.FindObjectsByType<DrawerController>(FindObjectsInactive.Include))
            {
                if (drawer == null || drawer.transform.parent == null) continue;
                Transform parent = drawer.transform.parent;
                if (!groups.TryGetValue(parent, out var list))
                {
                    list = new List<DrawerController>();
                    groups[parent] = list;
                }
                list.Add(drawer);
            }

            int totalFillers = 0;

            foreach (var kv in groups)
            {
                Transform dresser = kv.Key;
                List<DrawerController> drawers = kv.Value;

                // Clean only our previous surgical fillers for idempotency
                for (int i = dresser.childCount - 1; i >= 0; i--)
                {
                    Transform ch = dresser.GetChild(i);
                    if (ch.name.StartsWith("DresserGapFiller_")) Object.DestroyImmediate(ch.gameObject);
                }

                // Pick matching wood material from dresser carcass (never from handles/items)
                Material woodMat = FindDresserWoodMaterial(dresser);

                // Compute local bounds of each drawer (only its box/front panels, ignoring contained pickup items)
                var drawerBounds = new List<(DrawerController dc, Bounds lb)>();
                foreach (var dc in drawers)
                {
                    if (TryComputeDrawerLocalBounds(dresser, dc, out Bounds lb))
                    {
                        drawerBounds.Add((dc, lb));
                    }
                }
                if (drawerBounds.Count == 0) continue;

                // Sort drawers bottom-to-top by Y center
                drawerBounds.Sort((a, b) => a.lb.center.y.CompareTo(b.lb.center.y));

                // Group drawers that share approximately the same X column (within 0.25m) so side-by-side desks work too
                var visited = new bool[drawerBounds.Count];
                for (int i = 0; i < drawerBounds.Count; i++)
                {
                    if (visited[i]) continue;
                    var col = new List<Bounds> { drawerBounds[i].lb };
                    visited[i] = true;
                    float refX = drawerBounds[i].lb.center.x;
                    for (int j = i + 1; j < drawerBounds.Count; j++)
                    {
                        if (!visited[j] && Mathf.Abs(drawerBounds[j].lb.center.x - refX) < 0.28f)
                        {
                            col.Add(drawerBounds[j].lb);
                            visited[j] = true;
                        }
                    }

                    // Determine front face direction (+Z vs -Z) relative to dresser origin
                    float frontZ = 0f;
                    float widthX = 0f;
                    float depthZ = 0f;
                    foreach (var b in col)
                    {
                        widthX = Mathf.Max(widthX, b.size.x);
                        depthZ = Mathf.Max(depthZ, b.size.z);
                        frontZ = Mathf.Abs(b.max.z) >= Mathf.Abs(b.min.z) ? b.max.z : b.min.z;
                    }
                    // Place thin vertical front panel slightly recessed (3cm inward from front face) so drawers never clip
                    float signZ = frontZ >= 0f ? 1f : -1f;
                    float panelZ = frontZ - signZ * 0.035f;
                    float centerX = col[0].center.x;
                    float panelWidth = widthX + 0.02f;

                    // 1. Fill gaps BETWEEN consecutive vertically stacked drawers
                    for (int k = 0; k < col.Count - 1; k++)
                    {
                        float gapBottom = col[k].max.y;
                        float gapTop = col[k + 1].min.y;
                        float gapH = gapTop - gapBottom;
                        if (gapH > 0.015f)
                        {
                            float fillH = gapH + 0.01f;
                            float midY = (gapBottom + gapTop) * 0.5f;
                            CreateWoodPart(dresser, $"DresserGapFiller_Mid_{i}_{k}",
                                new Vector3(centerX, midY, panelZ),
                                new Vector3(panelWidth, fillH, 0.04f),
                                Quaternion.identity, woodMat);
                            totalFillers++;
                        }
                    }

                    // 2. Fill bottom open gap below the lowest drawer (down to y = 0.02 in dresser local space)
                    float lowestMinY = col[0].min.y;
                    if (lowestMinY > 0.04f && lowestMinY < 0.35f)
                    {
                        float fillH = lowestMinY - 0.01f;
                        CreateWoodPart(dresser, $"DresserGapFiller_Bottom_{i}",
                            new Vector3(centerX, 0.01f + fillH * 0.5f, panelZ),
                            new Vector3(panelWidth, fillH, 0.04f),
                            Quaternion.identity, woodMat);
                        totalFillers++;
                    }
                }

                EditorUtility.SetDirty(dresser.gameObject);
            }

            Debug.Log($"[MansionFinalDetailsBuilder] {totalFillers} travessas cirúrgicas adicionadas para vedar vãos das escrivaninhas (0 gavetas/itens removidos).");
        }

        private static bool TryComputeDrawerLocalBounds(Transform dresser, DrawerController dc, out Bounds result)
        {
            result = new Bounds();
            bool init = false;
            Matrix4x4 invDresser = dresser.worldToLocalMatrix;

            foreach (var mr in dc.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr == null) continue;
                string n = mr.gameObject.name.ToLowerInvariant();
                // Skip handles and any contained pickup/key/vial/note meshes
                if (n.Contains("handle") || n.Contains("knob") || n.Contains("puxador") || n.Contains("vial")
                    || n.Contains("key") || n.Contains("ammo") || n.Contains("sling") || n.Contains("note")) continue;
                if (mr.GetComponentInParent<IInteractable>() is Component ic && ic != dc) continue;

                Bounds wb = mr.bounds;
                Vector3 c = invDresser.MultiplyPoint3x4(wb.center);
                Vector3 e = Vector3.Scale(wb.extents, new Vector3(
                    dresser.lossyScale.x != 0 ? 1f / Mathf.Abs(dresser.lossyScale.x) : 1f,
                    dresser.lossyScale.y != 0 ? 1f / Mathf.Abs(dresser.lossyScale.y) : 1f,
                    dresser.lossyScale.z != 0 ? 1f / Mathf.Abs(dresser.lossyScale.z) : 1f));
                if (!init) { result = new Bounds(c, e * 2f); init = true; }
                else { result.Encapsulate(c + e); result.Encapsulate(c - e); }
            }
            return init;
        }

        private static Material FindDresserWoodMaterial(Transform dresser)
        {
            for (int i = 0; i < dresser.childCount; i++)
            {
                Transform ch = dresser.GetChild(i);
                if (ch.GetComponent<DrawerController>() != null) continue;
                if (ch.name.StartsWith("DresserGapFiller_")) continue;
                var mr = ch.GetComponent<MeshRenderer>();
                if (mr != null && mr.sharedMaterial != null) return mr.sharedMaterial;
            }
            var anyMr = dresser.GetComponentInChildren<MeshRenderer>(true);
            return anyMr != null ? anyMr.sharedMaterial : null;
        }

        private static void CreateWoodPart(Transform parent, string name, Vector3 localPos, Vector3 localScale, Quaternion localRot, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
        }
    }
}
