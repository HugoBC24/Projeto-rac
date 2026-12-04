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
    /// 1. Universal drawer gap fillers using each DrawerController's exact openOffset axis (fills mid, bottom & top gaps).
    /// 2. Victorian Library decor (bookshelves full of books, rug, reading table, brass lamp, armchair — NO ladder).
    /// 3. Decoy pullable wall candlesticks (excluding Quarto dos Pais and Quarto da Maid).
    /// 4. Maid Room secret compartment lights disabled until SecretPassageDoor opens.
    /// 5. Maid Room Order Puzzle upgraded to 4 slots (Sol -> Vela -> Lua -> Estrela) for increased difficulty.
    /// </summary>
    public static class MansionLibraryAndPolishBuilder
    {
        private const string GameScenePath = "Assets/Scenes/Game.unity";
        private const string MatDir = "Assets/Materials/Props";

        [MenuItem("Tools/Apply Library Decor, Universal Drawer Fillers, Decoy Candlesticks & 4-Slot Maid Puzzle")]
        public static void ApplyAll()
        {
            EnsureMatDir();
            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

            FillAllDrawerGapsUniversally();
            BuildVictorianLibraryDecor();
            ConfigureDecoyCandlesticks();
            DarkenMaidSecretCompartment();
            UpgradeMaidRoomOrderPuzzleToFourSlots();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[MansionLibraryAndPolishBuilder] Gavetas vedadas, Biblioteca decorada, castiçais falsos, quarto secreto escuro e puzzle da Maid (4 slots) aplicados!");
        }

        private static void FillAllDrawerGapsUniversally()
        {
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

                for (int i = dresser.childCount - 1; i >= 0; i--)
                {
                    Transform ch = dresser.GetChild(i);
                    if (ch.name.StartsWith("DresserGapFiller_")) Object.DestroyImmediate(ch.gameObject);
                }

                Material woodMat = FindDresserWoodMaterial(dresser);

                // Find tabletop underside height (if dresser has a top board)
                float topBoardMinY = FindCarcassTopBoardMinY(dresser);

                var items = new List<(DrawerController dc, Bounds lb, Vector3 openDir)>();
                foreach (var dc in drawers)
                {
                    if (!TryComputeDrawerLocalBounds(dresser, dc, out Bounds lb)) continue;
                    var dso = new SerializedObject(dc);
                    Vector3 openOff = dso.FindProperty("openOffset")?.vector3Value ?? new Vector3(0f, 0f, 0.35f);
                    // Transform openOffset from drawer local space into dresser local space
                    Vector3 worldDir = dc.transform.TransformDirection(openOff);
                    Vector3 dresserLocalDir = dresser.InverseTransformDirection(worldDir);
                    dresserLocalDir.y = 0f;
                    if (dresserLocalDir.sqrMagnitude < 0.0001f) dresserLocalDir = Vector3.forward;
                    items.Add((dc, lb, dresserLocalDir.normalized));
                }
                if (items.Count == 0) continue;

                items.Sort((a, b) => a.lb.center.y.CompareTo(b.lb.center.y));

                var visited = new bool[items.Count];
                for (int i = 0; i < items.Count; i++)
                {
                    if (visited[i]) continue;
                    bool frontAlongX = Mathf.Abs(items[i].openDir.x) > Mathf.Abs(items[i].openDir.z);
                    var col = new List<(Bounds lb, Vector3 dir)> { (items[i].lb, items[i].openDir) };
                    visited[i] = true;

                    float refCross = frontAlongX ? items[i].lb.center.z : items[i].lb.center.x;
                    for (int j = i + 1; j < items.Count; j++)
                    {
                        if (visited[j]) continue;
                        float cross = frontAlongX ? items[j].lb.center.z : items[j].lb.center.x;
                        if (Mathf.Abs(cross - refCross) < 0.30f)
                        {
                            col.Add((items[j].lb, items[j].openDir));
                            visited[j] = true;
                        }
                    }

                    // Determine front face coordinate and width along the cross axis
                    float sign = frontAlongX ? (col[0].dir.x >= 0f ? 1f : -1f) : (col[0].dir.z >= 0f ? 1f : -1f);
                    float frontCoord = sign > 0f ? float.MinValue : float.MaxValue;
                    float spanWidth = 0f;
                    float crossCenter = 0f;

                    foreach (var entry in col)
                    {
                        if (frontAlongX)
                        {
                            frontCoord = sign > 0f ? Mathf.Max(frontCoord, entry.lb.max.x) : Mathf.Min(frontCoord, entry.lb.min.x);
                            spanWidth = Mathf.Max(spanWidth, entry.lb.size.z);
                            crossCenter += entry.lb.center.z;
                        }
                        else
                        {
                            frontCoord = sign > 0f ? Mathf.Max(frontCoord, entry.lb.max.z) : Mathf.Min(frontCoord, entry.lb.min.z);
                            spanWidth = Mathf.Max(spanWidth, entry.lb.size.x);
                            crossCenter += entry.lb.center.x;
                        }
                    }
                    crossCenter /= col.Count;

                    // Slightly recessed 2.8cm behind the drawer front face so drawers slide smoothly with zero Z-fighting
                    float panelFront = frontCoord - sign * 0.028f;
                    float panelWidth = spanWidth + 0.025f;

                    // Helper to spawn a filler bar oriented along X or Z
                    void SpawnFiller(string fname, float yCenter, float yHeight)
                    {
                        Vector3 pos = frontAlongX
                            ? new Vector3(panelFront, yCenter, crossCenter)
                            : new Vector3(crossCenter, yCenter, panelFront);
                        Vector3 scale = frontAlongX
                            ? new Vector3(0.04f, yHeight, panelWidth)
                            : new Vector3(panelWidth, yHeight, 0.04f);
                        CreateBox(dresser, fname, pos, scale, Quaternion.identity, woodMat);
                        totalFillers++;
                    }

                    // 1. Gaps BETWEEN vertically stacked drawers
                    for (int k = 0; k < col.Count - 1; k++)
                    {
                        float gapBottom = col[k].lb.max.y;
                        float gapTop = col[k + 1].lb.min.y;
                        float gapH = gapTop - gapBottom;
                        if (gapH > 0.006f)
                        {
                            SpawnFiller($"DresserGapFiller_Mid_{i}_{k}", (gapBottom + gapTop) * 0.5f, gapH + 0.012f);
                        }
                    }

                    // 2. Gap BELOW the lowest drawer (down to floor/base y = 0.01) — skip custom FBX ParentsDesk
                    bool isCustomFbxDesk = dresser.name.ToLowerInvariant().Contains("parentsdesk");
                    float lowestMinY = col[0].lb.min.y;
                    if (!isCustomFbxDesk && lowestMinY > 0.025f && lowestMinY < 0.75f)
                    {
                        float fillH = lowestMinY - 0.005f;
                        SpawnFiller($"DresserGapFiller_Bottom_{i}", 0.005f + fillH * 0.5f, fillH);
                    }

                    // 3. Gap ABOVE the highest drawer up to the dresser tabletop
                    float highestMaxY = col[col.Count - 1].lb.max.y;
                    if (topBoardMinY > highestMaxY + 0.010f && (topBoardMinY - highestMaxY) < 0.25f)
                    {
                        float gapH = topBoardMinY - highestMaxY;
                        SpawnFiller($"DresserGapFiller_Top_{i}", highestMaxY + gapH * 0.5f, gapH + 0.01f);
                    }
                }

                EditorUtility.SetDirty(dresser.gameObject);
            }

            Debug.Log($"[MansionLibraryAndPolishBuilder] {totalFillers} travessas cirúrgicas aplicadas em todos os móveis com gavetas.");
        }

        private static float FindCarcassTopBoardMinY(Transform dresser)
        {
            float bestMinY = -1f;
            Matrix4x4 inv = dresser.worldToLocalMatrix;
            for (int i = 0; i < dresser.childCount; i++)
            {
                Transform ch = dresser.GetChild(i);
                if (ch.GetComponent<DrawerController>() != null) continue;
                if (ch.name.StartsWith("DresserGapFiller_")) continue;
                string n = ch.name.ToLowerInvariant();
                if (!n.Contains("top") && !n.Contains("tampo") && !n.Contains("counter")) continue;
                var mr = ch.GetComponent<MeshRenderer>();
                if (mr == null) continue;
                Vector3 c = inv.MultiplyPoint3x4(mr.bounds.center);
                float extY = mr.bounds.extents.y / Mathf.Max(0.01f, Mathf.Abs(dresser.lossyScale.y));
                float minY = c.y - extY;
                if (bestMinY < 0f || minY > bestMinY) bestMinY = minY;
            }
            return bestMinY;
        }

        private static void BuildVictorianLibraryDecor()
        {
            GameObject old = GameObject.Find("Mansion_LibraryDecor");
            if (old != null) Object.DestroyImmediate(old);

            GameObject root = new GameObject("Mansion_LibraryDecor");

            Material woodDark = GetOrCreateMaterial($"{MatDir}/Library_WoodDark.mat", new Color(0.20f, 0.11f, 0.06f, 1f), 0.28f);
            Material woodMid = GetOrCreateMaterial($"{MatDir}/Library_WoodMid.mat", new Color(0.32f, 0.19f, 0.10f, 1f), 0.24f);
            Material rugMat = GetOrCreateMaterial($"{MatDir}/Library_RugCrimson.mat", new Color(0.38f, 0.08f, 0.09f, 1f), 0.05f);
            Material rugTrimMat = GetOrCreateMaterial($"{MatDir}/Library_RugGold.mat", new Color(0.62f, 0.48f, 0.22f, 1f), 0.12f);
            Material brassMat = GetOrCreateMaterial($"{MatDir}/Library_Brass.mat", new Color(0.76f, 0.60f, 0.24f, 1f), 0.72f);
            Material shadeMat = GetOrCreateMaterial($"{MatDir}/Library_LampShade.mat", new Color(0.14f, 0.36f, 0.18f, 1f), 0.35f, new Color(0.18f, 0.42f, 0.18f, 1f));
            Material velvetMat = GetOrCreateMaterial($"{MatDir}/Library_ChairVelvet.mat", new Color(0.32f, 0.09f, 0.11f, 1f), 0.12f);
            Material paperMat = GetOrCreateMaterial($"{MatDir}/Library_OpenBookPaper.mat", new Color(0.90f, 0.85f, 0.74f, 1f), 0.08f);

            Material[] bookMats =
            {
                GetOrCreateMaterial($"{MatDir}/LibraryBook_Crimson.mat", new Color(0.46f, 0.10f, 0.10f, 1f), 0.18f),
                GetOrCreateMaterial($"{MatDir}/LibraryBook_Navy.mat", new Color(0.10f, 0.16f, 0.34f, 1f), 0.18f),
                GetOrCreateMaterial($"{MatDir}/LibraryBook_Forest.mat", new Color(0.11f, 0.28f, 0.14f, 1f), 0.18f),
                GetOrCreateMaterial($"{MatDir}/LibraryBook_Ochre.mat", new Color(0.56f, 0.38f, 0.14f, 1f), 0.20f),
                GetOrCreateMaterial($"{MatDir}/LibraryBook_Leather.mat", new Color(0.28f, 0.16f, 0.09f, 1f), 0.22f),
            };

            // Library interior bounds: X ~ [10.0 .. 22.0], Z ~ [7.0 .. 15.8], floor y = 0.0
            // Puzzle statues are at X=13.5, 16.0, 18.5 (North side ~Z=14.4), Lectern at (16.0, 0, 11.2), Reliquary at (21.2, 0, 11.2)
            // Keep entrance doorway (West wall near Z=8.5..10.5 or South wall) completely clear!

            // 1. Tall Bookshelves along North-West, North-East, East-South and South walls (NO ladder!)
            BuildBookshelf(root.transform, "Bookshelf_NorthWest", new Vector3(11.35f, 0f, 15.25f), 0f, 1.95f, 3.15f, woodDark, woodMid, bookMats, 101);
            BuildBookshelf(root.transform, "Bookshelf_NorthEast", new Vector3(20.65f, 0f, 15.25f), 0f, 1.95f, 3.15f, woodDark, woodMid, bookMats, 202);
            BuildBookshelf(root.transform, "Bookshelf_EastNorth", new Vector3(21.65f, 0f, 13.55f), -90f, 2.10f, 3.15f, woodDark, woodMid, bookMats, 303);
            BuildBookshelf(root.transform, "Bookshelf_EastSouth", new Vector3(21.65f, 0f, 8.65f), -90f, 2.20f, 3.15f, woodDark, woodMid, bookMats, 404);
            BuildBookshelf(root.transform, "Bookshelf_SouthEast", new Vector3(19.20f, 0f, 7.45f), 180f, 2.30f, 3.15f, woodDark, woodMid, bookMats, 505);
            BuildBookshelf(root.transform, "Bookshelf_SouthCenter", new Vector3(15.60f, 0f, 7.45f), 180f, 2.30f, 3.15f, woodDark, woodMid, bookMats, 606);

            // 2. Plush Persian Library Rug in the center-south reading area
            GameObject rug = new GameObject("Library_PersianRug");
            rug.transform.SetParent(root.transform, false);
            rug.transform.position = new Vector3(16.0f, 0.008f, 10.25f);
            CreateBox(rug.transform, "Rug_OuterTrim", Vector3.zero, new Vector3(4.90f, 0.012f, 3.30f), Quaternion.identity, rugTrimMat);
            CreateBox(rug.transform, "Rug_MainCrimson", new Vector3(0f, 0.003f, 0f), new Vector3(4.55f, 0.012f, 2.95f), Quaternion.identity, rugMat);
            CreateBox(rug.transform, "Rug_CenterMedallion", new Vector3(0f, 0.006f, 0f), new Vector3(1.50f, 0.012f, 1.05f), Quaternion.identity, rugTrimMat);

            // 3. Cozy Reading Table + Stacked Books + Open Book + Warm Green Banker's Lamp (South-West corner)
            GameObject readTable = new GameObject("Library_ReadingTable");
            readTable.transform.SetParent(root.transform, false);
            readTable.transform.position = new Vector3(12.25f, 0f, 8.65f);
            CreateBox(readTable.transform, "TableTop", new Vector3(0f, 0.78f, 0f), new Vector3(1.45f, 0.07f, 0.90f), Quaternion.identity, woodDark, keepCollider: true);
            CreateBox(readTable.transform, "Leg_FL", new Vector3(-0.64f, 0.38f, 0.36f), new Vector3(0.08f, 0.76f, 0.08f), Quaternion.identity, woodDark);
            CreateBox(readTable.transform, "Leg_FR", new Vector3(0.64f, 0.38f, 0.36f), new Vector3(0.08f, 0.76f, 0.08f), Quaternion.identity, woodDark);
            CreateBox(readTable.transform, "Leg_BL", new Vector3(-0.64f, 0.38f, -0.36f), new Vector3(0.08f, 0.76f, 0.08f), Quaternion.identity, woodDark);
            CreateBox(readTable.transform, "Leg_BR", new Vector3(0.64f, 0.38f, -0.36f), new Vector3(0.08f, 0.76f, 0.08f), Quaternion.identity, woodDark);

            // Book stack on reading table
            CreateBox(readTable.transform, "BookStack_1", new Vector3(-0.42f, 0.84f, -0.10f), new Vector3(0.24f, 0.045f, 0.30f), Quaternion.Euler(0f, 12f, 0f), bookMats[0]);
            CreateBox(readTable.transform, "BookStack_2", new Vector3(-0.41f, 0.885f, -0.09f), new Vector3(0.22f, 0.042f, 0.28f), Quaternion.Euler(0f, -8f, 0f), bookMats[1]);
            CreateBox(readTable.transform, "BookStack_3", new Vector3(-0.42f, 0.925f, -0.10f), new Vector3(0.20f, 0.038f, 0.26f), Quaternion.Euler(0f, 18f, 0f), bookMats[3]);

            // Open book in the middle
            CreateBox(readTable.transform, "OpenBook_Cover", new Vector3(0.06f, 0.822f, 0.08f), new Vector3(0.42f, 0.012f, 0.28f), Quaternion.Euler(0f, -6f, 0f), bookMats[4]);
            CreateBox(readTable.transform, "OpenBook_Pages", new Vector3(0.06f, 0.835f, 0.08f), new Vector3(0.39f, 0.018f, 0.25f), Quaternion.Euler(0f, -6f, 0f), paperMat);

            // Vintage green banker's lamp + warm subtle light
            GameObject lamp = new GameObject("BankersLamp");
            lamp.transform.SetParent(readTable.transform, false);
            lamp.transform.localPosition = new Vector3(0.46f, 0.815f, -0.18f);
            CreateBox(lamp.transform, "Lamp_Base", new Vector3(0f, 0.02f, 0f), new Vector3(0.16f, 0.04f, 0.16f), Quaternion.identity, brassMat);
            CreateBox(lamp.transform, "Lamp_Stem", new Vector3(0f, 0.17f, 0f), new Vector3(0.03f, 0.28f, 0.03f), Quaternion.identity, brassMat);
            CreateBox(lamp.transform, "Lamp_Shade", new Vector3(0f, 0.32f, 0.03f), new Vector3(0.24f, 0.10f, 0.14f), Quaternion.Euler(12f, 0f, 0f), shadeMat);

            GameObject lampLightGo = new GameObject("Lamp_WarmLight");
            lampLightGo.transform.SetParent(lamp.transform, false);
            lampLightGo.transform.localPosition = new Vector3(0f, 0.26f, 0.04f);
            var pt = lampLightGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(1.0f, 0.82f, 0.52f, 1f);
            pt.intensity = 2.6f;
            pt.range = 6.5f;
            pt.shadows = LightShadows.None;

            // 4. Cozy Victorian Reading Armchair next to the reading table
            GameObject chair = new GameObject("Library_ReadingChair");
            chair.transform.SetParent(root.transform, false);
            chair.transform.position = new Vector3(12.25f, 0f, 9.75f);
            chair.transform.rotation = Quaternion.Euler(0f, 165f, 0f);
            CreateBox(chair.transform, "Seat", new Vector3(0f, 0.44f, 0f), new Vector3(0.72f, 0.14f, 0.68f), Quaternion.identity, velvetMat, keepCollider: true);
            CreateBox(chair.transform, "Backrest", new Vector3(0f, 0.86f, -0.29f), new Vector3(0.72f, 0.78f, 0.12f), Quaternion.identity, velvetMat);
            CreateBox(chair.transform, "Arm_L", new Vector3(-0.32f, 0.62f, 0.02f), new Vector3(0.10f, 0.26f, 0.64f), Quaternion.identity, woodDark);
            CreateBox(chair.transform, "Arm_R", new Vector3(0.32f, 0.62f, 0.02f), new Vector3(0.10f, 0.26f, 0.64f), Quaternion.identity, woodDark);
            CreateBox(chair.transform, "Leg_FL", new Vector3(-0.30f, 0.20f, 0.28f), new Vector3(0.07f, 0.40f, 0.07f), Quaternion.identity, woodDark);
            CreateBox(chair.transform, "Leg_FR", new Vector3(0.30f, 0.20f, 0.28f), new Vector3(0.07f, 0.40f, 0.07f), Quaternion.identity, woodDark);
            CreateBox(chair.transform, "Leg_BL", new Vector3(-0.30f, 0.20f, -0.28f), new Vector3(0.07f, 0.40f, 0.07f), Quaternion.identity, woodDark);
            CreateBox(chair.transform, "Leg_BR", new Vector3(0.30f, 0.20f, -0.28f), new Vector3(0.07f, 0.40f, 0.07f), Quaternion.identity, woodDark);

            EditorUtility.SetDirty(root);
        }

        private static void BuildBookshelf(
            Transform parent, string name, Vector3 pos, float yaw, float width, float height,
            Material frameMat, Material shelfMat, Material[] bookMats, int seed)
        {
            GameObject shelf = new GameObject(name);
            shelf.transform.SetParent(parent, false);
            shelf.transform.position = pos;
            shelf.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            const float depth = 0.42f;
            CreateBox(shelf.transform, "BackPanel", new Vector3(0f, height * 0.5f, depth * 0.45f), new Vector3(width, height, 0.04f), Quaternion.identity, frameMat);
            CreateBox(shelf.transform, "Side_L", new Vector3(-width * 0.5f + 0.04f, height * 0.5f, 0f), new Vector3(0.08f, height, depth), Quaternion.identity, frameMat);
            CreateBox(shelf.transform, "Side_R", new Vector3(width * 0.5f - 0.04f, height * 0.5f, 0f), new Vector3(0.08f, height, depth), Quaternion.identity, frameMat);
            CreateBox(shelf.transform, "CrownTop", new Vector3(0f, height - 0.05f, -0.02f), new Vector3(width + 0.10f, 0.10f, depth + 0.06f), Quaternion.identity, frameMat);
            CreateBox(shelf.transform, "BasePlinth", new Vector3(0f, 0.07f, 0f), new Vector3(width, 0.14f, depth), Quaternion.identity, frameMat);

            // Single clean BoxCollider for the whole shelf
            var col = shelf.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, height * 0.5f, 0f);
            col.size = new Vector3(width, height, depth);

            var rng = new System.Random(seed);
            int rows = 6;
            float usableH = height - 0.34f;
            float rowStep = usableH / rows;

            for (int r = 0; r < rows; r++)
            {
                float shelfY = 0.18f + r * rowStep;
                CreateBox(shelf.transform, $"Shelf_{r}", new Vector3(0f, shelfY, 0f), new Vector3(width - 0.14f, 0.035f, depth - 0.04f), Quaternion.identity, shelfMat);

                // Populate row with varied antique book spines
                float cursorX = -width * 0.5f + 0.12f;
                float maxX = width * 0.5f - 0.12f;
                int bIdx = 0;
                while (cursorX < maxX - 0.06f)
                {
                    // Occasional small gap for realism
                    if (rng.NextDouble() < 0.12)
                    {
                        cursorX += 0.07f;
                        continue;
                    }
                    float bw = 0.035f + (float)rng.NextDouble() * 0.035f;
                    float bh = 0.22f + (float)rng.NextDouble() * 0.14f;
                    float bd = 0.22f + (float)rng.NextDouble() * 0.08f;
                    if (cursorX + bw > maxX) break;

                    Material bm = bookMats[rng.Next(bookMats.Length)];
                    CreateBox(shelf.transform, $"Book_{r}_{bIdx++}",
                        new Vector3(cursorX + bw * 0.5f, shelfY + 0.018f + bh * 0.5f, 0.02f),
                        new Vector3(bw - 0.003f, bh, bd),
                        Quaternion.identity, bm);
                    cursorX += bw + 0.004f;
                }
            }
        }

        private static void ConfigureDecoyCandlesticks()
        {
            var manager = Object.FindAnyObjectByType<CandlestickPuzzleManager>(FindObjectsInactive.Include);
            if (manager == null) return;

            int decoyCount = 0;
            foreach (var cs in Object.FindObjectsByType<CandlestickInteractable>(FindObjectsInactive.Include))
            {
                if (cs == null || cs.IsMechanism) continue;

                string combined = (cs.gameObject.name + " " + cs.LocationLabel).ToLowerInvariant();
                // Explicitly NEVER place decoy pullable candlesticks in Quarto dos Pais or Quarto da Maid!
                bool forbiddenRoom = combined.Contains("pais") || combined.Contains("maid") || combined.Contains("empregada");

                var so = new SerializedObject(cs);
                bool makeDecoy = !forbiddenRoom && decoyCount < 4;
                so.FindProperty("isDecoyMechanism").boolValue = makeDecoy;
                if (makeDecoy)
                {
                    so.FindProperty("puzzleManager").objectReferenceValue = manager;
                    decoyCount++;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(cs);
            }

            Debug.Log($"[MansionLibraryAndPolishBuilder] {decoyCount} castiçais falsos puxáveis configurados (0 no Quarto dos Pais e 0 no Quarto da Maid).");
        }

        private static void DarkenMaidSecretCompartment()
        {
            var door = Object.FindAnyObjectByType<SecretPassageDoor>(FindObjectsInactive.Include);
            if (door == null) return;

            Transform container = door.transform.parent != null ? door.transform.parent : door.transform;
            Light[] lights = container.GetComponentsInChildren<Light>(true);

            var so = new SerializedObject(door);
            var arr = so.FindProperty("secretLights");
            if (arr != null)
            {
                arr.arraySize = lights.Length;
                for (int i = 0; i < lights.Length; i++)
                {
                    arr.GetArrayElementAtIndex(i).objectReferenceValue = lights[i];
                    if (lights[i] != null)
                    {
                        lights[i].enabled = false;
                        EditorUtility.SetDirty(lights[i]);
                    }
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(door);

            Debug.Log($"[MansionLibraryAndPolishBuilder] {lights.Length} luz(es) do compartimento secreto do Quarto da Maid desligadas até a resolução do puzzle.");
        }

        private static void UpgradeMaidRoomOrderPuzzleToFourSlots()
        {
            var manager = Object.FindAnyObjectByType<OrderPuzzleManager>(FindObjectsInactive.Include);
            if (manager == null) return;

            Transform root = manager.transform;

            // Slightly widen display table if present so 4 pedestals sit comfortably
            Transform tableTop = root.Find("Table_Top");
            if (tableTop != null) tableTop.localScale = new Vector3(2.85f, 0.08f, 0.72f);

            // Reuse existing 3 slots & create Slot_4 if missing
            var slot1 = root.Find("Slot_1")?.GetComponent<OrderPuzzleSlot>();
            var slot2 = root.Find("Slot_2")?.GetComponent<OrderPuzzleSlot>();
            var slot3 = root.Find("Slot_3")?.GetComponent<OrderPuzzleSlot>();
            if (slot1 == null || slot2 == null || slot3 == null) return;

            Transform slot4Tf = root.Find("Slot_4");
            OrderPuzzleSlot slot4 = slot4Tf != null ? slot4Tf.GetComponent<OrderPuzzleSlot>() : null;
            if (slot4 == null)
            {
                GameObject s4Obj = Object.Instantiate(slot3.gameObject, root);
                s4Obj.name = "Slot_4";
                slot4 = s4Obj.GetComponent<OrderPuzzleSlot>();
            }

            float[] xs = { -0.96f, -0.32f, 0.32f, 0.96f };
            OrderPuzzleSlot[] allSlots = { slot1, slot2, slot3, slot4 };
            string[] names = { "Espaco 1", "Espaco 2", "Espaco 3", "Espaco 4" };
            for (int i = 0; i < 4; i++)
            {
                allSlots[i].transform.localPosition = new Vector3(xs[i], allSlots[i].transform.localPosition.y, allSlots[i].transform.localPosition.z);
                Transform anchor = allSlots[i].transform.Find("ItemAnchor");
                allSlots[i].Configure(manager, i, names[i], anchor);
                EditorUtility.SetDirty(allSlots[i].gameObject);
            }

            // Locate existing items (Sol, Lua, Estrela/Urso) anywhere under root
            OrderPuzzleItem itemSol = null, itemLua = null, itemEstrela = null, existingVela = null;
            foreach (var it in root.GetComponentsInChildren<OrderPuzzleItem>(true))
            {
                if (it == null) continue;
                string key = (it.name + " " + it.ItemId).ToLowerInvariant();
                if (key.Contains("sol")) itemSol = it;
                else if (key.Contains("lua")) itemLua = it;
                else if (key.Contains("vela")) existingVela = it;
                else itemEstrela = it;
            }
            if (itemSol == null || itemLua == null || itemEstrela == null) return;

            if (existingVela != null) Object.DestroyImmediate(existingVela.gameObject);

            GameObject velaObj = new GameObject("Objeto_Vela");
            velaObj.transform.SetParent(root, false);
            GameObject velaVis = new GameObject("VisualModel");
            velaVis.transform.SetParent(velaObj.transform, false);

            Material brassMat = GetOrCreateMaterial($"{MatDir}/Library_Brass.mat", new Color(0.76f, 0.60f, 0.24f, 1f), 0.72f);
            Material waxMat = GetOrCreateMaterial($"{MatDir}/Puzzle_CandleWax.mat", new Color(0.92f, 0.88f, 0.76f, 1f), 0.15f);
            Material flameMat = GetOrCreateMaterial($"{MatDir}/Puzzle_CandleFlame.mat", new Color(1.0f, 0.76f, 0.24f, 1f), 0.1f, new Color(1.0f, 0.65f, 0.12f, 1f) * 2.2f);

            // Stylized candle on brass holder
            CreateCylinder(velaVis.transform, "HolderBase", new Vector3(0f, 0.015f, 0f), new Vector3(0.16f, 0.015f, 0.16f), brassMat);
            CreateCylinder(velaVis.transform, "WaxBody", new Vector3(0f, 0.125f, 0f), new Vector3(0.065f, 0.10f, 0.065f), waxMat);
            GameObject flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flame.name = "FlameTip";
            flame.transform.SetParent(velaVis.transform, false);
            flame.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            flame.transform.localScale = new Vector3(0.032f, 0.062f, 0.032f);
            Object.DestroyImmediate(flame.GetComponent<Collider>());
            flame.GetComponent<MeshRenderer>().sharedMaterial = flameMat;

            var itemVela = velaObj.AddComponent<OrderPuzzleItem>();
            itemSol.Configure("sol", "Sol", 0, itemSol.transform.Find("VisualModel"));
            itemVela.Configure("vela", "Vela", 1, velaVis.transform);
            itemLua.Configure("lua", "Lua", 2, itemLua.transform.Find("VisualModel"));
            itemEstrela.Configure("estrela", "Estrela", 3, itemEstrela.transform.Find("VisualModel"));

            // Scrambled initial order (0 items in their target slot: [Lua(2), Estrela(3), Sol(0), Vela(1)])
            var scrambled = new[] { itemLua, itemEstrela, itemSol, itemVela };

            var mso = new SerializedObject(manager);
            var slotsProp = mso.FindProperty("slots");
            slotsProp.arraySize = 4;
            for (int i = 0; i < 4; i++) slotsProp.GetArrayElementAtIndex(i).objectReferenceValue = allSlots[i];

            var initProp = mso.FindProperty("initialSlotItems");
            initProp.arraySize = 4;
            for (int i = 0; i < 4; i++) initProp.GetArrayElementAtIndex(i).objectReferenceValue = scrambled[i];
            mso.ApplyModifiedPropertiesWithoutUndo();

            // Update ONLY the Maid Room Order Puzzle hint note (never touching other notes!)
            var note = root.GetComponentInChildren<InspectableNote>(true);
            if (note != null)
            {
                var nso = new SerializedObject(note);
                var bodyProp = nso.FindProperty("noteBody");
                if (bodyProp != null)
                {
                    bodyProp.stringValue =
                        "A ordem que abre o relicário acompanha a passagem das horas:\n\n" +
                        "Primeiro nasce aquilo que aquece a manhã.\n" +
                        "Quando a tarde cai, acende-se a pequena chama dentro de casa.\n" +
                        "Depois sobe no céu o astro silencioso da noite.\n" +
                        "E, por último, o brilho distante que vigia os sonhos.";
                }
                nso.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(note);
            }

            EditorUtility.SetDirty(manager.gameObject);
            Debug.Log("[MansionLibraryAndPolishBuilder] Puzzle do Quarto da Maid atualizado para 4 objetos (Sol -> Vela -> Lua -> Estrela).");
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

        private static void EnsureMatDir()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Materials", "Props");
        }

        private static Material GetOrCreateMaterial(string assetPath, Color baseColor, float smoothness, Color? emission = null)
        {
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

        private static void CreateBox(Transform parent, string name, Vector3 localPos, Vector3 localScale, Quaternion localRot, Material mat, bool keepCollider = false)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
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
