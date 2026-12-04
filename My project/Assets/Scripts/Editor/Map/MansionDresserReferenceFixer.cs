using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ProjectRac.Interaction;

namespace ProjectRac.Editor.Map
{
    /// <summary>
    /// 100% non-destructive surgical upgrades for Game.unity:
    /// 1. Matches all procedural dressers (Test_Dresser, Movel_Cozinha, Movel_QuartoFilha, etc.)
    ///    to the solid gap-free structure of GaveteiroVazio_CorredorF1 WITHOUT removing or moving
    ///    any drawer or contained item.
    /// 2. Builds 3 jumpable collapse floor holes along the final escape path (initially inactive)
    ///    and wires them + the 20s countdown limit into BossDefeatEscapeDirector.
    /// </summary>
    public static class MansionDresserReferenceFixer
    {
        private const string GameScenePath = "Assets/Scenes/Game.unity";
        private const string MatDir = "Assets/Materials/Props";

        [MenuItem("Tools/Fix Dressers from Reference & Build Final Escape Holes")]
        public static void ApplyAll()
        {
            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

            StandardizeDressersFromReference();
            BuildFinalEscapeHoles();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[MansionDresserReferenceFixer] Gavetas padronizadas pela referência e buracos da fuga final (20s) montados!");
        }

        private static void StandardizeDressersFromReference()
        {
            // Reference dresser between Lavanderia and Biblioteca: GaveteiroVazio_CorredorF1
            GameObject refDresser = GameObject.Find("GaveteiroVazio_CorredorF1");
            Material refWoodMat = refDresser != null ? FindCarcassWoodMaterial(refDresser.transform) : null;

            // Group all DrawerControllers by parent dresser
            var groups = new Dictionary<Transform, List<DrawerController>>();
            foreach (var dc in Object.FindObjectsByType<DrawerController>(FindObjectsInactive.Include))
            {
                if (dc == null || dc.transform.parent == null) continue;
                Transform p = dc.transform.parent;
                if (p.name.ToLowerInvariant().Contains("parentsdesk")) continue; // Preserve custom FBX desk untouched
                if (!groups.TryGetValue(p, out var list))
                {
                    list = new List<DrawerController>();
                    groups[p] = list;
                }
                list.Add(dc);
            }

            int fixedCount = 0;
            foreach (var kv in groups)
            {
                Transform dresser = kv.Key;
                List<DrawerController> drawers = kv.Value;

                // Clean only our previous surgical shell/filler additions (NEVER touch drawers or items!)
                for (int i = dresser.childCount - 1; i >= 0; i--)
                {
                    Transform ch = dresser.GetChild(i);
                    if (ch.name.StartsWith("DresserGapFiller_") || ch.name.StartsWith("DresserRefShell_"))
                    {
                        Object.DestroyImmediate(ch.gameObject);
                    }
                }

                Material woodMat = FindCarcassWoodMaterial(dresser) ?? refWoodMat;

                // Compute combined carcass bounds (non-drawer visual boards) and drawer bounds in dresser local space
                Bounds carcassBounds = ComputeCarcassLocalBounds(dresser);
                var drawerEntries = new List<(Bounds lb, Vector3 openDir)>();

                foreach (var dc in drawers)
                {
                    if (!TryComputeDrawerLocalBounds(dresser, dc, out Bounds lb)) continue;
                    var dso = new SerializedObject(dc);
                    Vector3 openOff = dso.FindProperty("openOffset")?.vector3Value ?? new Vector3(0f, 0f, 0.35f);
                    Vector3 worldDir = dc.transform.TransformDirection(openOff);
                    Vector3 localDir = dresser.InverseTransformDirection(worldDir);
                    localDir.y = 0f;
                    if (localDir.sqrMagnitude < 0.0001f) localDir = Vector3.forward;
                    drawerEntries.Add((lb, localDir.normalized));
                }

                if (drawerEntries.Count == 0) continue;

                // Determine primary open axis (local X vs local Z)
                bool frontAlongX = Mathf.Abs(drawerEntries[0].openDir.x) > Mathf.Abs(drawerEntries[0].openDir.z);
                float sign = frontAlongX
                    ? (drawerEntries[0].openDir.x >= 0f ? 1f : -1f)
                    : (drawerEntries[0].openDir.z >= 0f ? 1f : -1f);

                // Compute full drawer enclosure envelope
                Bounds allDrawers = drawerEntries[0].lb;
                for (int i = 1; i < drawerEntries.Count; i++) allDrawers.Encapsulate(drawerEntries[i].lb);

                float envMinY = 0.01f;
                float envMaxY = carcassBounds.size.y > 0.1f ? carcassBounds.max.y - 0.04f : allDrawers.max.y + 0.04f;
                float frontFace = frontAlongX
                    ? (sign > 0f ? allDrawers.max.x : allDrawers.min.x)
                    : (sign > 0f ? allDrawers.max.z : allDrawers.min.z);
                float backFace = frontAlongX
                    ? (sign > 0f ? Mathf.Min(allDrawers.min.x, carcassBounds.min.x) : Mathf.Max(allDrawers.max.x, carcassBounds.max.x))
                    : (sign > 0f ? Mathf.Min(allDrawers.min.z, carcassBounds.min.z) : Mathf.Max(allDrawers.max.z, carcassBounds.max.z));

                float panelFront = frontFace - sign * 0.025f;

                // Sort drawers into vertical columns and seal EVERY gap (bottom, between drawers, and top to tabletop)
                drawerEntries.Sort((a, b) => a.lb.center.y.CompareTo(b.lb.center.y));
                var visited = new bool[drawerEntries.Count];

                for (int i = 0; i < drawerEntries.Count; i++)
                {
                    if (visited[i]) continue;
                    var col = new List<Bounds> { drawerEntries[i].lb };
                    visited[i] = true;
                    float refCross = frontAlongX ? drawerEntries[i].lb.center.z : drawerEntries[i].lb.center.x;
                    for (int j = i + 1; j < drawerEntries.Count; j++)
                    {
                        if (visited[j]) continue;
                        float cross = frontAlongX ? drawerEntries[j].lb.center.z : drawerEntries[j].lb.center.x;
                        if (Mathf.Abs(cross - refCross) < 0.30f)
                        {
                            col.Add(drawerEntries[j].lb);
                            visited[j] = true;
                        }
                    }

                    float colWidth = 0f;
                    float colCenter = 0f;
                    foreach (var b in col)
                    {
                        colWidth = Mathf.Max(colWidth, frontAlongX ? b.size.z : b.size.x);
                        colCenter += frontAlongX ? b.center.z : b.center.x;
                    }
                    colCenter /= col.Count;
                    float fullWidth = colWidth + 0.04f;

                    void AddFrontPanel(string name, float yMin, float yMax)
                    {
                        float h = yMax - yMin;
                        if (h <= 0.005f) return;
                        Vector3 pos = frontAlongX
                            ? new Vector3(panelFront, (yMin + yMax) * 0.5f, colCenter)
                            : new Vector3(colCenter, (yMin + yMax) * 0.5f, panelFront);
                        Vector3 scale = frontAlongX
                            ? new Vector3(0.045f, h + 0.01f, fullWidth)
                            : new Vector3(fullWidth, h + 0.01f, 0.045f);
                        CreateBox(dresser, name, pos, scale, woodMat);
                    }

                    // 1. Solid front plinth below lowest drawer (down to floor y = 0.01)
                    AddFrontPanel($"DresserRefShell_Bottom_{i}", envMinY, col[0].min.y);

                    // 2. Solid front divider rails between stacked drawers
                    for (int k = 0; k < col.Count - 1; k++)
                    {
                        AddFrontPanel($"DresserRefShell_Mid_{i}_{k}", col[k].max.y, col[k + 1].min.y);
                    }

                    // 3. Solid front upper rail from top drawer up to tabletop underside
                    AddFrontPanel($"DresserRefShell_Top_{i}", col[col.Count - 1].max.y, envMaxY);
                }

                // 4. Solid back panel so you can never see through the dresser from any angle
                float totalH = Mathf.Max(0.2f, envMaxY - envMinY);
                float totalSpan = (frontAlongX ? allDrawers.size.z : allDrawers.size.x) + 0.06f;
                float spanCenter = frontAlongX ? allDrawers.center.z : allDrawers.center.x;
                Vector3 backPos = frontAlongX
                    ? new Vector3(backFace + sign * 0.02f, envMinY + totalH * 0.5f, spanCenter)
                    : new Vector3(spanCenter, envMinY + totalH * 0.5f, backFace + sign * 0.02f);
                Vector3 backScale = frontAlongX
                    ? new Vector3(0.035f, totalH, totalSpan)
                    : new Vector3(totalSpan, totalH, 0.035f);
                CreateBox(dresser, "DresserRefShell_Back", backPos, backScale, woodMat);

                EditorUtility.SetDirty(dresser.gameObject);
                fixedCount++;
            }

            Debug.Log($"[MansionDresserReferenceFixer] {fixedCount} gaveteiros padronizados pela referência (0 gavetas ou itens alterados).");
        }

        private static void BuildFinalEscapeHoles()
        {
            GameObject old = GameObject.Find("Mansion_EscapeHoles");
            if (old != null) Object.DestroyImmediate(old);

            GameObject root = new GameObject("Mansion_EscapeHoles");

            Material abyssMat = GetOrCreateMaterial($"{MatDir}/EscapeHole_Abyss.mat", new Color(0.01f, 0.01f, 0.015f, 1f), 0.0f);
            Material plankMat = GetOrCreateMaterial($"{MatDir}/EscapeHole_BrokenPlank.mat", new Color(0.24f, 0.14f, 0.08f, 1f), 0.15f);
            Material warnEdgeMat = GetOrCreateMaterial($"{MatDir}/EscapeHole_EdgeGlow.mat", new Color(0.32f, 0.10f, 0.06f, 1f), 0.1f, new Color(0.35f, 0.08f, 0.03f, 1f));

            // 3 jumpable collapse holes along the escape route from the Attic ladder down to Door_MainEntrance
            CreateEscapeHole(root.transform, "EscapeHole_Floor2_Corridor", new Vector3(-1.00f, 3.85f, -9.80f), 4.6f, 1.75f, abyssMat, plankMat, warnEdgeMat);
            CreateEscapeHole(root.transform, "EscapeHole_Floor1_HallNorth", new Vector3(-1.00f, 0.00f, -6.20f), 5.6f, 1.80f, abyssMat, plankMat, warnEdgeMat);
            CreateEscapeHole(root.transform, "EscapeHole_Floor1_HallSouth", new Vector3(-1.00f, 0.00f, -11.50f), 5.6f, 1.80f, abyssMat, plankMat, warnEdgeMat);

            // Inactive during normal gameplay; BossDefeatEscapeDirector activates on Golden Key escape!
            root.SetActive(false);

            var director = Object.FindAnyObjectByType<BossDefeatEscapeDirector>(FindObjectsInactive.Include);
            if (director != null)
            {
                var so = new SerializedObject(director);
                so.FindProperty("escapeTimeLimit").floatValue = 20f;
                so.FindProperty("escapeHolesRoot").objectReferenceValue = root;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(director);
            }

            EditorUtility.SetDirty(root);
        }

        private static void CreateEscapeHole(
            Transform parent, string name, Vector3 pos, float widthX, float lengthZ,
            Material abyssMat, Material plankMat, Material edgeMat)
        {
            GameObject hole = new GameObject(name);
            hole.transform.SetParent(parent, false);
            hole.transform.position = pos;

            // Pitch-black abyss surface slightly above floor so it reads clearly as a jagged open pit
            CreateBox(hole.transform, "AbyssPit", new Vector3(0f, 0.014f, 0f), new Vector3(widthX, 0.016f, lengthZ), abyssMat);

            // Jagged broken wood trim & splintered floorboards along North & South edges
            CreateBox(hole.transform, "Edge_North", new Vector3(0f, 0.022f, lengthZ * 0.5f), new Vector3(widthX + 0.16f, 0.032f, 0.14f), edgeMat);
            CreateBox(hole.transform, "Edge_South", new Vector3(0f, 0.022f, -lengthZ * 0.5f), new Vector3(widthX + 0.16f, 0.032f, 0.14f), edgeMat);

            for (int i = 0; i < 6; i++)
            {
                float x = Mathf.Lerp(-widthX * 0.42f, widthX * 0.42f, i / 5f);
                float side = (i % 2 == 0) ? 1f : -1f;
                GameObject plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plank.name = $"BrokenPlank_{i}";
                plank.transform.SetParent(hole.transform, false);
                plank.transform.localPosition = new Vector3(x, 0.028f, side * (lengthZ * 0.46f));
                plank.transform.localRotation = Quaternion.Euler(side * 12f, (i * 19f) - 25f, 0f);
                plank.transform.localScale = new Vector3(0.22f, 0.025f, 0.42f);
                Object.DestroyImmediate(plank.GetComponent<Collider>());
                plank.GetComponent<MeshRenderer>().sharedMaterial = plankMat;
            }

            // Trigger kill-zone (slightly narrower than visual pit for fair jumps!)
            var trig = hole.AddComponent<BoxCollider>();
            trig.isTrigger = true;
            trig.center = new Vector3(0f, 0.22f, 0f);
            trig.size = new Vector3(widthX - 0.25f, 0.44f, lengthZ - 0.35f);
            hole.AddComponent<EscapeHoleHazard>();
        }

        private static Bounds ComputeCarcassLocalBounds(Transform dresser)
        {
            Bounds b = new Bounds();
            bool init = false;
            Matrix4x4 inv = dresser.worldToLocalMatrix;
            for (int i = 0; i < dresser.childCount; i++)
            {
                Transform ch = dresser.GetChild(i);
                if (ch.GetComponent<DrawerController>() != null) continue;
                if (ch.name.StartsWith("DresserGapFiller_") || ch.name.StartsWith("DresserRefShell_")) continue;
                var mr = ch.GetComponent<MeshRenderer>();
                if (mr == null) continue;
                Vector3 c = inv.MultiplyPoint3x4(mr.bounds.center);
                Vector3 e = Vector3.Scale(mr.bounds.extents, new Vector3(
                    dresser.lossyScale.x != 0 ? 1f / Mathf.Abs(dresser.lossyScale.x) : 1f,
                    dresser.lossyScale.y != 0 ? 1f / Mathf.Abs(dresser.lossyScale.y) : 1f,
                    dresser.lossyScale.z != 0 ? 1f / Mathf.Abs(dresser.lossyScale.z) : 1f));
                if (!init) { b = new Bounds(c, e * 2f); init = true; }
                else { b.Encapsulate(c + e); b.Encapsulate(c - e); }
            }
            return b;
        }

        private static bool TryComputeDrawerLocalBounds(Transform dresser, DrawerController dc, out Bounds result)
        {
            result = new Bounds();
            bool init = false;
            Matrix4x4 inv = dresser.worldToLocalMatrix;
            foreach (var mr in dc.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr == null) continue;
                string n = mr.gameObject.name.ToLowerInvariant();
                if (n.Contains("handle") || n.Contains("knob") || n.Contains("puxador") || n.Contains("vial")
                    || n.Contains("key") || n.Contains("ammo") || n.Contains("sling") || n.Contains("note")) continue;
                if (mr.GetComponentInParent<IInteractable>() is Component ic && ic != dc) continue;

                Vector3 c = inv.MultiplyPoint3x4(mr.bounds.center);
                Vector3 e = Vector3.Scale(mr.bounds.extents, new Vector3(
                    dresser.lossyScale.x != 0 ? 1f / Mathf.Abs(dresser.lossyScale.x) : 1f,
                    dresser.lossyScale.y != 0 ? 1f / Mathf.Abs(dresser.lossyScale.y) : 1f,
                    dresser.lossyScale.z != 0 ? 1f / Mathf.Abs(dresser.lossyScale.z) : 1f));
                if (!init) { result = new Bounds(c, e * 2f); init = true; }
                else { result.Encapsulate(c + e); result.Encapsulate(c - e); }
            }
            return init;
        }

        private static Material FindCarcassWoodMaterial(Transform dresser)
        {
            for (int i = 0; i < dresser.childCount; i++)
            {
                Transform ch = dresser.GetChild(i);
                if (ch.GetComponent<DrawerController>() != null) continue;
                if (ch.name.StartsWith("DresserGapFiller_") || ch.name.StartsWith("DresserRefShell_")) continue;
                var mr = ch.GetComponent<MeshRenderer>();
                if (mr != null && mr.sharedMaterial != null) return mr.sharedMaterial;
            }
            return null;
        }

        private static Material GetOrCreateMaterial(string assetPath, Color baseColor, float smoothness, Color? emission = null)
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

        private static void CreateBox(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = localScale;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
        }
    }
}
