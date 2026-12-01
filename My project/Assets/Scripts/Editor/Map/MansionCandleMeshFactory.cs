using UnityEditor;
using UnityEngine;
using ProjectRac.Map;
using ProjectRac.Puzzle;

namespace ProjectRac.Editor.Map
{
    public static class MansionCandleMeshFactory
    {
        private const string MaterialsFolder = "Assets/Materials/Lighting";

        public struct CandleMaterials
        {
            public Material Iron;
            public Material Brass;
            public Material Wax;
            public Material Flame;
        }

        public static CandleMaterials LoadOrCreateMaterials()
        {
            EnsureMaterialsFolder();
            return new CandleMaterials
            {
                Iron = GetOrCreateLitMaterial("Mat_Candle_Iron", new Color(0.14f, 0.13f, 0.14f, 1f), 0.65f, 0.35f),
                Brass = GetOrCreateLitMaterial("Mat_Candle_Brass", new Color(0.68f, 0.52f, 0.22f, 1f), 0.78f, 0.55f),
                Wax = GetOrCreateLitMaterial("Mat_Candle_Wax", new Color(0.92f, 0.87f, 0.74f, 1f), 0.0f, 0.30f),
                Flame = GetOrCreateEmissiveMaterial("Mat_Candle_Flame", new Color(1.0f, 0.76f, 0.28f, 1f), new Color(1.0f, 0.56f, 0.14f) * 3.4f)
            };
        }

        public static GameObject CreateCeilingChandelier(
            Transform parent,
            string name,
            Vector3 ceilingAnchorWorldPos,
            float chainDrop,
            float ringRadius,
            int candleCount,
            float lightIntensity,
            float lightRange,
            CandleMaterials mats)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = ceilingAnchorWorldPos;

            float bodyY = -chainDrop;

            // Ceiling rosette & vertical chain rod
            CreatePart(PrimitiveType.Cylinder, root.transform, "Ceiling_Mount",
                new Vector3(0f, -0.03f, 0f), new Vector3(0.24f, 0.03f, 0.24f), mats.Iron);
            CreatePart(PrimitiveType.Cylinder, root.transform, "Chain_Rod",
                new Vector3(0f, -chainDrop * 0.5f, 0f), new Vector3(0.045f, chainDrop * 0.5f, 0.045f), mats.Iron);

            // Central ornamental hub
            CreatePart(PrimitiveType.Cylinder, root.transform, "Center_Hub",
                new Vector3(0f, bodyY, 0f), new Vector3(0.18f, 0.14f, 0.18f), mats.Brass);
            CreatePart(PrimitiveType.Sphere, root.transform, "Bottom_Finial",
                new Vector3(0f, bodyY - 0.18f, 0f), new Vector3(0.14f, 0.16f, 0.14f), mats.Brass);

            // Crossbars and candle arms
            Transform primaryFlame = null;
            for (int i = 0; i < candleCount; i++)
            {
                float angleRad = (i / (float)candleCount) * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad));
                Vector3 tip = new Vector3(dir.x * ringRadius, bodyY + 0.04f, dir.z * ringRadius);

                GameObject arm = CreatePart(PrimitiveType.Cube, root.transform, $"Arm_{i + 1:02}",
                    new Vector3(dir.x * ringRadius * 0.5f, bodyY + 0.01f, dir.z * ringRadius * 0.5f),
                    new Vector3(0.035f, 0.035f, ringRadius), mats.Iron);
                arm.transform.localRotation = Quaternion.LookRotation(dir, Vector3.up);

                CreatePart(PrimitiveType.Cylinder, root.transform, $"Cup_{i + 1:02}",
                    tip + new Vector3(0f, 0.02f, 0f), new Vector3(0.13f, 0.02f, 0.13f), mats.Brass);
                CreatePart(PrimitiveType.Cylinder, root.transform, $"Wax_{i + 1:02}",
                    tip + new Vector3(0f, 0.12f, 0f), new Vector3(0.055f, 0.09f, 0.055f), mats.Wax);
                GameObject flame = CreatePart(PrimitiveType.Sphere, root.transform, $"Flame_{i + 1:02}",
                    tip + new Vector3(0f, 0.24f, 0f), new Vector3(0.045f, 0.085f, 0.045f), mats.Flame);

                if (primaryFlame == null) primaryFlame = flame.transform;
            }

            // Warm point light slightly below the chandelier ring so it illuminates the room evenly
            GameObject lightObj = new GameObject("Chandelier_Light");
            lightObj.transform.SetParent(root.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, bodyY - 0.10f, 0f);

            Light pointLight = lightObj.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(1.0f, 0.80f, 0.50f, 1f);
            pointLight.intensity = lightIntensity;
            pointLight.range = lightRange;
            pointLight.shadows = LightShadows.None;

            var flicker = lightObj.AddComponent<CandlelightFlicker>();
            flicker.Configure(lightIntensity, lightIntensity * 0.08f, 4.8f, primaryFlame);

            return root;
        }

        public static CandlestickInteractable CreateWallCandlestick(
            Transform parent,
            string name,
            Vector3 wallSurfaceWorldPos,
            Vector3 outwardNormal,
            bool isMechanism,
            int sequenceOrder,
            string locationLabel,
            CandlestickPuzzleManager manager,
            float lightIntensity,
            float lightRange,
            CandleMaterials mats)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = wallSurfaceWorldPos;
            root.transform.rotation = Quaternion.LookRotation(outwardNormal.normalized, Vector3.up);

            // Interaction collider covering the sconce for reliable raycast targeting
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.06f, 0.17f);
            col.size = new Vector3(0.32f, 0.56f, 0.38f);

            // Wall backplate (static)
            CreatePart(PrimitiveType.Cube, root.transform, "Backplate",
                new Vector3(0f, 0f, 0.02f), new Vector3(0.14f, 0.34f, 0.04f), mats.Iron);
            CreatePart(PrimitiveType.Cylinder, root.transform, "Hinge_Ring",
                new Vector3(0f, -0.02f, 0.055f), new Vector3(0.08f, 0.03f, 0.08f), mats.Brass)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // Pivoting lever arm
            GameObject pivot = new GameObject("LeverPivot");
            pivot.transform.SetParent(root.transform, false);
            pivot.transform.localPosition = new Vector3(0f, -0.02f, 0.05f);

            GameObject arm = CreatePart(PrimitiveType.Cube, pivot.transform, "Arm_Shaft",
                new Vector3(0f, 0.05f, 0.11f), new Vector3(0.038f, 0.038f, 0.24f), mats.Iron);
            arm.transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);

            CreatePart(PrimitiveType.Cylinder, pivot.transform, "Brass_Dish",
                new Vector3(0f, 0.11f, 0.21f), new Vector3(0.14f, 0.018f, 0.14f), mats.Brass);
            CreatePart(PrimitiveType.Cylinder, pivot.transform, "Candle_Wax",
                new Vector3(0f, 0.21f, 0.21f), new Vector3(0.052f, 0.09f, 0.052f), mats.Wax);
            GameObject flame = CreatePart(PrimitiveType.Sphere, pivot.transform, "Candle_Flame",
                new Vector3(0f, 0.33f, 0.21f), new Vector3(0.042f, 0.082f, 0.042f), mats.Flame);

            GameObject lightObj = new GameObject("Sconce_Light");
            lightObj.transform.SetParent(pivot.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0.36f, 0.26f);

            Light pointLight = lightObj.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(1.0f, 0.74f, 0.42f, 1f);
            pointLight.intensity = lightIntensity;
            pointLight.range = lightRange;
            pointLight.shadows = LightShadows.None;

            var flicker = lightObj.AddComponent<CandlelightFlicker>();
            flicker.Configure(lightIntensity, lightIntensity * 0.12f, 6.0f, flame.transform);

            var interactable = root.AddComponent<CandlestickInteractable>();
            interactable.Configure(isMechanism, sequenceOrder, locationLabel, pivot.transform, manager);
            EditorUtility.SetDirty(interactable);

            return interactable;
        }

        private static GameObject CreatePart(
            PrimitiveType primitive,
            Transform parent,
            string name,
            Vector3 localPos,
            Vector3 localScale,
            Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;

            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);

            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null && mat != null) rend.sharedMaterial = mat;

            return go;
        }

        private static void EnsureMaterialsFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
            {
                AssetDatabase.CreateFolder("Assets", "Materials");
            }
            if (!AssetDatabase.IsValidFolder(MaterialsFolder))
            {
                AssetDatabase.CreateFolder("Assets/Materials", "Lighting");
            }
        }

        private static Material GetOrCreateLitMaterial(string matName, Color color, float metallic, float smoothness)
        {
            string path = $"{MaterialsFolder}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (shader != null)
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateEmissiveMaterial(string matName, Color baseColor, Color emissionColor)
        {
            Material mat = GetOrCreateLitMaterial(matName, baseColor, 0f, 0.2f);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emissionColor);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
