using UnityEngine;
using UnityEditor;
using System.IO;

namespace ProjectRac.Editor
{
    public static class ShotgunPrefabGenerator
    {
        public const string PrefabPath = "Assets/Prefabs/Shotgun_Viewmodel.prefab";
        public const string WorldPrefabPath = "Assets/Prefabs/Shotgun_WorldModel.prefab";
        public const string ShotgunFbxPath = "Assets/Models/Weapons/Escopeta.fbx";
        public const string ArmFbxPath = SlingshotPrefabGenerator.ArmFbxPath;
        public const string HandTexturePath = SlingshotPrefabGenerator.HandTexturePath;

        private const string WeaponMaterialsFolder = "Assets/Materials/Weapons";
        private const string PlayerMaterialsFolder = "Assets/Materials/Player";

        [MenuItem("Tools/Generate Shotgun Prefab (Two-Handed)")]
        public static GameObject GeneratePrefab()
        {
            EnsureFolder("Assets/Prefabs");

            Material woodMat = GetOrCreateUrpMaterial($"{WeaponMaterialsFolder}/Mat_Escopeta_Wood.mat", new Color(0.154f, 0.053f, 0.03f), 0.59f, 0.146f);
            Material metalMat = GetOrCreateUrpMaterial($"{WeaponMaterialsFolder}/Mat_Escopeta_Metal.mat", new Color(0.38f, 0.38f, 0.38f), 0.30f, 1.0f);
            Material[] shotgunMaterials = new[] { woodMat, metalMat };

            GameObject root = new GameObject("Shotgun_Viewmodel");

            if (!AttachShotgunMesh(root.transform, shotgunMaterials, new Vector3(0f, 0f, 0.22f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 0.85f, UnityEngine.Rendering.ShadowCastingMode.Off))
            {
                // Fallback to primitives if FBX is missing
                CreateShotgunPart(root.transform, PrimitiveType.Cylinder, "Barrel_Left",
                    new Vector3(-0.02f, 0f, 0.30f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.035f, 0.25f, 0.035f), metalMat);
                CreateShotgunPart(root.transform, PrimitiveType.Cylinder, "Barrel_Right",
                    new Vector3(0.02f, 0f, 0.30f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.035f, 0.25f, 0.035f), metalMat);
                CreateShotgunPart(root.transform, PrimitiveType.Cube, "Stock",
                    new Vector3(0f, -0.04f, 0.05f), Quaternion.Euler(15f, 0f, 0f), new Vector3(0.06f, 0.09f, 0.25f), woodMat);
                CreateShotgunPart(root.transform, PrimitiveType.Cube, "Forend",
                    new Vector3(0f, -0.03f, 0.28f), Quaternion.identity, new Vector3(0.068f, 0.045f, 0.19f), woodMat);
            }

            // Attach both protagonist arms (right hand on stock/grip, left hand supporting forend)
            AttachTwoHandedPlayerArms(root.transform);

            GameObject prefabAsset = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            // Also generate world pickup prefab (without player arms)
            GenerateWorldPrefab(shotgunMaterials);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[ShotgunPrefabGenerator] Prefab da escopeta atualizado em: {PrefabPath}");
            return prefabAsset;
        }

        public static GameObject GenerateWorldPrefab(Material[] shotgunMaterials = null)
        {
            EnsureFolder("Assets/Prefabs");
            if (shotgunMaterials == null)
            {
                Material woodMat = GetOrCreateUrpMaterial($"{WeaponMaterialsFolder}/Mat_Escopeta_Wood.mat", new Color(0.154f, 0.053f, 0.03f), 0.59f, 0.146f);
                Material metalMat = GetOrCreateUrpMaterial($"{WeaponMaterialsFolder}/Mat_Escopeta_Metal.mat", new Color(0.38f, 0.38f, 0.38f), 0.30f, 1.0f);
                shotgunMaterials = new[] { woodMat, metalMat };
            }

            GameObject worldRoot = new GameObject("Shotgun_WorldModel");
            AttachShotgunMesh(worldRoot.transform, shotgunMaterials, new Vector3(0f, 0.08f, 0f), Quaternion.Euler(0f, 180f, 0f), Vector3.one, UnityEngine.Rendering.ShadowCastingMode.On);
            GameObject worldPrefab = PrefabUtility.SaveAsPrefabAsset(worldRoot, WorldPrefabPath);
            Object.DestroyImmediate(worldRoot);
            return worldPrefab;
        }

        private static bool AttachShotgunMesh(
            Transform parent, Material[] materials, Vector3 localPos, Quaternion localRot, Vector3 localScale,
            UnityEngine.Rendering.ShadowCastingMode shadowMode)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ShotgunFbxPath);
            if (fbx == null) return false;
            MeshFilter srcFilter = fbx.GetComponentInChildren<MeshFilter>();
            if (srcFilter == null || srcFilter.sharedMesh == null) return false;

            GameObject meshObj = new GameObject("Escopeta_Model");
            meshObj.transform.SetParent(parent, false);
            meshObj.transform.localPosition = localPos;
            meshObj.transform.localRotation = localRot;
            meshObj.transform.localScale = localScale;

            var mf = meshObj.AddComponent<MeshFilter>();
            mf.sharedMesh = srcFilter.sharedMesh;

            var mr = meshObj.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials;
            mr.shadowCastingMode = shadowMode;
            return true;
        }

        private static void AttachTwoHandedPlayerArms(Transform shotgunRoot)
        {
            GameObject armModel = AssetDatabase.LoadAssetAtPath<GameObject>(ArmFbxPath);
            if (armModel == null)
            {
                Debug.LogWarning($"[ShotgunPrefabGenerator] Modelo do braco nao encontrado em {ArmFbxPath}.");
                return;
            }

            MeshFilter srcFilter = armModel.GetComponentInChildren<MeshFilter>();
            if (srcFilter == null || srcFilter.sharedMesh == null)
            {
                Debug.LogWarning("[ShotgunPrefabGenerator] Nenhuma malha encontrada em BracoProta_Arm.fbx.");
                return;
            }

            Texture2D handTex = AssetDatabase.LoadAssetAtPath<Texture2D>(HandTexturePath);
            Material sleeveMat = GetOrCreateUrpMaterial($"{PlayerMaterialsFolder}/Mat_PlayerArm_Sleeve.mat", new Color(0.84f, 0.84f, 0.86f), 0.12f, 0f);
            Material handMat = GetOrCreateUrpMaterial($"{PlayerMaterialsFolder}/Mat_PlayerArm_Hand.mat", Color.white, 0.14f, 0f, handTex);
            Material[] armMaterials = new[] { sleeveMat, handMat };

            // Right arm gripping the stock/trigger area
            CreateArmObject(
                shotgunRoot, "PlayerArm_Right", srcFilter.sharedMesh, armMaterials,
                new Vector3(0.032f, -0.065f, 0.015f),
                Quaternion.Euler(-6f, -12f, 8f),
                Vector3.one);

            // Left arm mirrored on X supporting the wooden forend under the barrels
            CreateArmObject(
                shotgunRoot, "PlayerArm_Left", srcFilter.sharedMesh, armMaterials,
                new Vector3(-0.048f, -0.055f, 0.24f),
                Quaternion.Euler(6f, 26f, -16f),
                new Vector3(-1f, 1f, 1f));
        }

        private static void CreateArmObject(
            Transform parent, string name, Mesh mesh, Material[] materials,
            Vector3 localPos, Quaternion localRot, Vector3 localScale)
        {
            GameObject armObj = new GameObject(name);
            armObj.transform.SetParent(parent, false);
            armObj.transform.localPosition = localPos;
            armObj.transform.localRotation = localRot;
            armObj.transform.localScale = localScale;

            var mf = armObj.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;

            var mr = armObj.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void CreateShotgunPart(
            Transform parent, PrimitiveType type, string name,
            Vector3 localPos, Quaternion localRot, Vector3 localScale, Material mat)
        {
            GameObject obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localRotation = localRot;
            obj.transform.localScale = localScale;
            Object.DestroyImmediate(obj.GetComponent<Collider>());

            var mr = obj.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        private static Material GetOrCreateUrpMaterial(string assetPath, Color baseColor, float smoothness, float metallic, Texture2D mainTex = null)
        {
            string folder = Path.GetDirectoryName(assetPath)?.Replace("\\", "/");
            if (!string.IsNullOrEmpty(folder)) EnsureFolder(folder);

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            else mat.color = baseColor;

            if (mainTex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolder(string assetFolder)
        {
            if (AssetDatabase.IsValidFolder(assetFolder)) return;
            string[] parts = assetFolder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
