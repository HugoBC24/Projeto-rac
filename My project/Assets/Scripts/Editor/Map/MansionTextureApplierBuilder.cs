using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ProjectRac.Map;

namespace ProjectRac.Editor.Map
{
    public static class MansionTextureApplierBuilder
    {
        private const string TexFolder = "Assets/Art/Textures/Mansion";
        private const string MatFolder = "Assets/Materials/Mansion";

        [MenuItem("Tools/Apply Mansion Floor & Wall Textures")]
        public static string ApplyAll()
        {
            EnsureFolder("Assets/Materials", "Mansion");

            Material matFloor = CreateTexturedMaterial("Mat_Mansion_Floor", $"{TexFolder}/Tex_Floor_Mansion.jpg", 0.25f);
            Material matWallF1 = CreateTexturedMaterial("Mat_Mansion_Wall_F1", $"{TexFolder}/Tex_Wall_Floor1.jpg", 0.15f);
            Material matWallF2 = CreateTexturedMaterial("Mat_Mansion_Wall_F2", $"{TexFolder}/Tex_Wall_Floor2.jpg", 0.15f);
            Material matWallParents = CreateTexturedMaterial("Mat_Mansion_Wall_ParentsRoom", $"{TexFolder}/Tex_Wall_ParentsRoom.jpg", 0.18f);
            Material matWallProta = CreateTexturedMaterial("Mat_Mansion_Wall_ProtaRoom", $"{TexFolder}/Tex_Wall_ProtaRoom.jpg", 0.18f);

            int floorsApplied = 0;
            int wallsApplied = 0;

            GameObject mansion = GameObject.Find(MansionMapBuilder.MansionRootName);
            if (mansion != null)
            {
                Transform f1 = mansion.transform.Find("Floor1");
                if (f1 != null)
                {
                    ApplyToFloorGroup(f1, matFloor, matWallF1, null, null, ref floorsApplied, ref wallsApplied);
                }

                Transform f2 = mansion.transform.Find("Floor2");
                if (f2 != null)
                {
                    ApplyToFloorGroup(f2, matFloor, matWallF2, matWallParents, matWallProta, ref floorsApplied, ref wallsApplied);
                }

                Transform roof = mansion.transform.Find("Roof");
                if (roof != null)
                {
                    foreach (var mr in roof.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        ApplyMaterialAndUV(mr, matFloor, 2.8f, 2.8f);
                        floorsApplied++;
                    }
                }
            }

            var scene = EditorSceneManager.GetActiveScene();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            string report = $"MansionTextureApplierBuilder OK: floors={floorsApplied}, walls={wallsApplied}";
            Debug.Log("[MansionTextureApplierBuilder] " + report);
            return report;
        }

        private static void ApplyToFloorGroup(
            Transform floorRoot,
            Material floorMat,
            Material defaultWallMat,
            Material parentsWallMat,
            Material protaWallMat,
            ref int floorsApplied,
            ref int wallsApplied)
        {
            foreach (var mr in floorRoot.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr == null) continue;
                string name = mr.gameObject.name;
                string parentName = mr.transform.parent != null ? mr.transform.parent.name : "";

                // Skip doors, door frames, railings, balcony columns, and furniture props
                if (name.Contains("Door") || parentName.Contains("Door") ||
                    name.Contains("Railing") || parentName.Contains("Railing") ||
                    name.Contains("Balcony") || name.Contains("Chest") || parentName.Contains("Chest"))
                {
                    continue;
                }

                if (name.Contains("Slab"))
                {
                    ApplyMaterialAndUV(mr, floorMat, 2.8f, 2.8f);
                    floorsApplied++;
                    continue;
                }

                Material targetWallMat = defaultWallMat;
                if (parentsWallMat != null && IsParentsRoomWall(name, parentName))
                {
                    targetWallMat = parentsWallMat;
                }
                else if (protaWallMat != null && IsProtaRoomWall(name, parentName))
                {
                    targetWallMat = protaWallMat;
                }

                ApplyMaterialAndUV(mr, targetWallMat, 3.2f, 3.6f);
                wallsApplied++;
            }
        }

        private static bool IsParentsRoomWall(string objName, string parentName)
        {
            string combined = $"{parentName}/{objName}";
            return combined.Contains("QuartoPais") || combined.Contains("Pais_NorthStub") || combined.Contains("F2_Ext_East");
        }

        private static bool IsProtaRoomWall(string objName, string parentName)
        {
            string combined = $"{parentName}/{objName}";
            return combined.Contains("QuartoFilha");
        }

        private static void ApplyMaterialAndUV(MeshRenderer mr, Material mat, float tileW, float tileH)
        {
            if (mr == null || mat == null) return;
            mr.sharedMaterial = mat;

            var scaler = mr.GetComponent<WorldBoxUVScaler>();
            if (scaler == null) scaler = mr.gameObject.AddComponent<WorldBoxUVScaler>();
            scaler.Configure(tileW, tileH);

            EditorUtility.SetDirty(mr);
            EditorUtility.SetDirty(scaler);
        }

        private static Material CreateTexturedMaterial(string matName, string texPath, float smoothness)
        {
            var importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (importer != null)
            {
                bool changed = false;
                if (importer.wrapMode != TextureWrapMode.Repeat) { importer.wrapMode = TextureWrapMode.Repeat; changed = true; }
                if (importer.maxTextureSize > 2048) { importer.maxTextureSize = 2048; changed = true; }
                if (importer.anisoLevel < 4) { importer.anisoLevel = 4; changed = true; }
                if (changed) importer.SaveAndReimport();
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            string matPath = $"{MatFolder}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (shader != null)
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string full = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(full)) AssetDatabase.CreateFolder(parent, child);
        }
    }
}
