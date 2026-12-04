using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ProjectRac.Player;
using ProjectRac.Weapons;

namespace ProjectRac.Editor.Weapons
{
    public static class WeaponAmmoAndHurtSfxBuilder
    {
        private const string GameScenePath = "Assets/Scenes/Game.unity";
        private const string MeshDir = "Assets/Models/Props";
        private const string MatDir = "Assets/Materials/Props";
        private const string PrefabDir = "Assets/Prefabs/Weapons";
        private const string SfxDir = "Assets/Audios/SFX";

        public const string StoneMeshPath = MeshDir + "/Mesh_SlingshotStone.asset";
        public const string BulletCasingMeshPath = MeshDir + "/Mesh_BulletCasing.asset";
        public const string BulletTipMeshPath = MeshDir + "/Mesh_BulletTip.asset";

        public const string StoneMatPath = MatDir + "/Mat_SlingshotStone.mat";
        public const string BulletBrassMatPath = MatDir + "/Mat_BulletBrass.mat";
        public const string BulletCopperMatPath = MatDir + "/Mat_BulletCopper.mat";
        public const string BulletTrailMatPath = MatDir + "/Mat_BulletTrail.mat";

        public const string StonePrefabPath = PrefabDir + "/SlingshotStone_Projectile.prefab";
        public const string BulletPrefabPath = PrefabDir + "/ShotgunBullet_Projectile.prefab";
        public const string HurtSfxPath = SfxDir + "/sfx_player_hurt.wav";

        [MenuItem("Tools/Build Stone & Bullet Prefabs and Player Hurt SFX")]
        public static void BuildAll()
        {
            EnsureFolder("Assets/Models", "Props");
            EnsureFolder("Assets/Materials", "Props");
            EnsureFolder("Assets/Prefabs", "Weapons");
            EnsureFolder("Assets/Audios", "SFX");

            // 1. Generate procedural low-poly faceted stone mesh & material
            Mesh stoneMesh = SaveOrUpdateMesh(CreateFacetedStoneMesh(), StoneMeshPath);
            Material stoneMat = CreateOrUpdateLitMaterial(StoneMatPath, new Color(0.46f, 0.44f, 0.40f, 1f), 0.0f, 0.14f);

            // 2. Generate bullet casing + copper ogive tip meshes & metallic materials (+Z forward!)
            Mesh casingMesh = SaveOrUpdateMesh(CreateBulletCasingMesh(), BulletCasingMeshPath);
            Mesh tipMesh = SaveOrUpdateMesh(CreateBulletTipMesh(), BulletTipMeshPath);
            Material brassMat = CreateOrUpdateLitMaterial(BulletBrassMatPath, new Color(0.86f, 0.68f, 0.26f, 1f), 0.88f, 0.74f);
            Material copperMat = CreateOrUpdateLitMaterial(BulletCopperMatPath, new Color(0.78f, 0.42f, 0.22f, 1f), 0.85f, 0.68f);
            Material trailMat = CreateOrUpdateTrailMaterial(BulletTrailMatPath);

            // 3. Build SlingshotStone_Projectile.prefab & ShotgunBullet_Projectile.prefab
            GameObject stonePrefab = BuildStoneProjectilePrefab(stoneMesh, stoneMat);
            GameObject bulletPrefab = BuildShotgunBulletPrefab(casingMesh, tipMesh, brassMat, copperMat, trailMat);

            // 4. Generate sfx_player_hurt.wav
            GeneratePlayerHurtWav(HurtSfxPath);
            AssetDatabase.ImportAsset(HurtSfxPath, ImportAssetOptions.ForceUpdate);
            AudioClip hurtClip = AssetDatabase.LoadAssetAtPath<AudioClip>(HurtSfxPath);

            // 5. Wire into Game.unity cleanly in-place
            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

            var slingshotPool = UnityEngine.Object.FindAnyObjectByType<SlingshotProjectilePool>(FindObjectsInactive.Include);
            if (slingshotPool != null)
            {
                var so = new SerializedObject(slingshotPool);
                so.FindProperty("projectilePrefab").objectReferenceValue = stonePrefab;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(slingshotPool);
            }

            var shotgunPool = UnityEngine.Object.FindAnyObjectByType<ShotgunPelletPool>(FindObjectsInactive.Include);
            if (shotgunPool != null)
            {
                var so = new SerializedObject(shotgunPool);
                so.FindProperty("pelletPrefab").objectReferenceValue = bulletPrefab;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(shotgunPool);
            }

            // Update visual meshes of stones inside the 5 drawer SlingshotAmmoPickup objects (100% in-place)
            int updatedPickups = 0;
            foreach (var pickup in UnityEngine.Object.FindObjectsByType<SlingshotAmmoPickup>(FindObjectsInactive.Include))
            {
                if (pickup == null) continue;
                foreach (Transform ch in pickup.transform)
                {
                    if (!ch.name.ToLowerInvariant().Contains("bolinha")) continue;
                    var mf = ch.GetComponent<MeshFilter>();
                    var mr = ch.GetComponent<MeshRenderer>();
                    if (mf != null) mf.sharedMesh = stoneMesh;
                    if (mr != null) mr.sharedMaterial = stoneMat;
                    EditorUtility.SetDirty(ch.gameObject);
                }
                updatedPickups++;
            }

            // Wire hurt SFX into PlayerHealth
            var playerHealth = UnityEngine.Object.FindAnyObjectByType<PlayerHealth>(FindObjectsInactive.Include);
            if (playerHealth != null && hurtClip != null)
            {
                var so = new SerializedObject(playerHealth);
                so.FindProperty("damageSound").objectReferenceValue = hurtClip;
                so.FindProperty("damageSoundVolume").floatValue = 0.9f;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(playerHealth);
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log($"[WeaponAmmoAndHurtSfxBuilder] Prefabs de pedra e bala criados, {updatedPickups} pickups atualizados e sfx_player_hurt vinculado em PlayerHealth.");
        }

        private static GameObject BuildStoneProjectilePrefab(Mesh stoneMesh, Material stoneMat)
        {
            GameObject root = new GameObject("SlingshotStone_Projectile");
            try
            {
                var mf = root.AddComponent<MeshFilter>();
                mf.sharedMesh = stoneMesh;
                var mr = root.AddComponent<MeshRenderer>();
                mr.sharedMaterial = stoneMat;

                var col = root.AddComponent<SphereCollider>();
                col.radius = 0.085f;

                var rb = root.AddComponent<Rigidbody>();
                rb.mass = 0.35f;
                rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
                rb.interpolation = RigidbodyInterpolation.Interpolate;

                root.AddComponent<SlingshotProjectile>();
                root.transform.localScale = new Vector3(0.16f, 0.14f, 0.17f);

                return PrefabUtility.SaveAsPrefabAsset(root, StonePrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildShotgunBulletPrefab(
            Mesh casingMesh, Mesh tipMesh, Material brassMat, Material copperMat, Material trailMat)
        {
            GameObject root = new GameObject("ShotgunBullet_Projectile");
            try
            {
                var col = root.AddComponent<SphereCollider>();
                col.radius = 0.045f;

                var rb = root.AddComponent<Rigidbody>();
                rb.mass = 0.06f;
                rb.useGravity = false;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                rb.interpolation = RigidbodyInterpolation.Interpolate;

                // Visual container scaled cleanly so bullet reads unmistakably as a metallic bullet in flight (+Z forward)
                GameObject visual = new GameObject("BulletVisual");
                visual.transform.SetParent(root.transform, false);

                GameObject casing = new GameObject("Bullet_BrassCasing");
                casing.transform.SetParent(visual.transform, false);
                casing.AddComponent<MeshFilter>().sharedMesh = casingMesh;
                casing.AddComponent<MeshRenderer>().sharedMaterial = brassMat;

                GameObject tip = new GameObject("Bullet_CopperTip");
                tip.transform.SetParent(visual.transform, false);
                tip.AddComponent<MeshFilter>().sharedMesh = tipMesh;
                tip.AddComponent<MeshRenderer>().sharedMaterial = copperMat;

                var trail = root.AddComponent<TrailRenderer>();
                trail.time = 0.055f;
                trail.startWidth = 0.032f;
                trail.endWidth = 0.004f;
                trail.minVertexDistance = 0.05f;
                trail.numCapVertices = 2;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trail.receiveShadows = false;
                trail.sharedMaterial = trailMat;

                var grad = new Gradient();
                grad.SetKeys(
                    new[]
                    {
                        new GradientColorKey(new Color(1.0f, 0.86f, 0.42f), 0f),
                        new GradientColorKey(new Color(0.95f, 0.52f, 0.16f), 1f)
                    },
                    new[]
                    {
                        new GradientAlphaKey(0.85f, 0f),
                        new GradientAlphaKey(0f, 1f)
                    });
                trail.colorGradient = grad;

                root.AddComponent<ShotgunPellet>();

                return PrefabUtility.SaveAsPrefabAsset(root, BulletPrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        /// <summary>
        /// Faceted irregular stone mesh built from a subdivided icosahedron with deterministic rocky vertex offsets.
        /// </summary>
        private static Mesh CreateFacetedStoneMesh()
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var baseVerts = new List<Vector3>
            {
                new Vector3(-1,  t,  0), new Vector3( 1,  t,  0), new Vector3(-1, -t,  0), new Vector3( 1, -t,  0),
                new Vector3( 0, -1,  t), new Vector3( 0,  1,  t), new Vector3( 0, -1, -t), new Vector3( 0,  1, -t),
                new Vector3( t,  0, -1), new Vector3( t,  0,  1), new Vector3(-t,  0, -1), new Vector3(-t,  0,  1)
            };
            for (int i = 0; i < baseVerts.Count; i++) baseVerts[i] = baseVerts[i].normalized;

            int[] baseTris =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };

            // One subdivision pass (80 triangles) -> crisp low-poly rocky silhouette
            var midCache = new Dictionary<long, int>();
            int GetMid(int a, int b)
            {
                long key = ((long)Mathf.Min(a, b) << 32) | (uint)Mathf.Max(a, b);
                if (midCache.TryGetValue(key, out int idx)) return idx;
                Vector3 mid = ((baseVerts[a] + baseVerts[b]) * 0.5f).normalized;
                idx = baseVerts.Count;
                baseVerts.Add(mid);
                midCache[key] = idx;
                return idx;
            }

            var subTris = new List<int>(baseTris.Length * 4);
            for (int i = 0; i < baseTris.Length; i += 3)
            {
                int v0 = baseTris[i], v1 = baseTris[i + 1], v2 = baseTris[i + 2];
                int a = GetMid(v0, v1), b = GetMid(v1, v2), c = GetMid(v2, v0);
                subTris.AddRange(new[] { v0, a, c, v1, b, a, v2, c, b, a, b, c });
            }

            // Deterministic irregular rock displacement
            for (int i = 0; i < baseVerts.Count; i++)
            {
                Vector3 v = baseVerts[i];
                float n1 = Mathf.Sin(v.x * 4.3f + v.y * 3.1f) * Mathf.Cos(v.z * 5.2f);
                float n2 = Mathf.Sin(v.y * 7.1f - v.z * 2.9f) * 0.5f;
                float r = 0.50f * (0.86f + 0.16f * n1 + 0.08f * n2);
                baseVerts[i] = new Vector3(v.x * r * 1.08f, v.y * r * 0.88f, v.z * r * 1.02f);
            }

            // Split vertices per triangle for crisp flat-shaded rocky facets
            var flatVerts = new Vector3[subTris.Count];
            var flatTris = new int[subTris.Count];
            for (int i = 0; i < subTris.Count; i++)
            {
                flatVerts[i] = baseVerts[subTris[i]];
                flatTris[i] = i;
            }

            var mesh = new Mesh { name = "Mesh_SlingshotStone" };
            mesh.vertices = flatVerts;
            mesh.triangles = flatTris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Cylindrical brass bullet casing aligned along +Z (z in [-0.075 .. +0.015], radius 0.022m with extractor rim).
        /// </summary>
        private static Mesh CreateBulletCasingMesh()
        {
            float[] zProfile = { -0.075f, -0.075f, -0.067f, -0.064f, -0.058f, 0.015f, 0.015f };
            float[] rProfile = {  0.000f,  0.025f,  0.025f,  0.019f,  0.022f, 0.022f, 0.000f };
            return BuildLatheMeshZ("Mesh_BulletCasing", zProfile, rProfile, 14);
        }

        /// <summary>
        /// Pointed copper ogive bullet nose aligned along +Z (z in [0.014 .. +0.095]).
        /// </summary>
        private static Mesh CreateBulletTipMesh()
        {
            float[] zProfile = { 0.014f, 0.014f, 0.036f, 0.060f, 0.080f, 0.095f };
            float[] rProfile = { 0.000f, 0.0215f, 0.0205f, 0.016f, 0.0085f, 0.000f };
            return BuildLatheMeshZ("Mesh_BulletTip", zProfile, rProfile, 14);
        }

        private static Mesh BuildLatheMeshZ(string meshName, float[] zs, float[] rs, int segments)
        {
            int rings = zs.Length;
            var verts = new List<Vector3>(rings * (segments + 1));
            var tris = new List<int>();

            for (int ring = 0; ring < rings; ring++)
            {
                float z = zs[ring];
                float r = rs[ring];
                for (int s = 0; s <= segments; s++)
                {
                    float ang = (s / (float)segments) * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r, z));
                }
            }

            int stride = segments + 1;
            for (int ring = 0; ring < rings - 1; ring++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = ring * stride + s;
                    int b = a + 1;
                    int c = (ring + 1) * stride + s;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh SaveOrUpdateMesh(Mesh mesh, string assetPath)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, assetPath);
            return mesh;
        }

        private static Material CreateOrUpdateLitMaterial(string assetPath, Color color, float metallic, float smoothness)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateTrailMaterial(string assetPath)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            mat.color = Color.white;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Synthesizes a clean 16-bit PCM WAV player hurt SFX: low body thud + crisp hit transient + short breathy gasp.
        /// </summary>
        private static void GeneratePlayerHurtWav(string assetPath)
        {
            const int sampleRate = 44100;
            const float duration = 0.28f;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            short[] pcm = new short[sampleCount];

            var rng = new System.Random(1337);
            float lpNoise = 0f;
            float bpState = 0f;

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleRate;
                float rawNoise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpNoise = lpNoise * 0.86f + rawNoise * 0.14f;
                bpState = bpState * 0.65f + (rawNoise - lpNoise) * 0.35f;

                // 1. Low-end visceral body thud (135 Hz -> 48 Hz pitch drop)
                float thudEnv = Mathf.Exp(-t * 17f) * Mathf.Clamp01(t / 0.004f);
                float thudFreq = 48f + 87f * Mathf.Exp(-t * 28f);
                float thud = Mathf.Sin(2f * Mathf.PI * thudFreq * t) * thudEnv * 0.72f;

                // 2. Sharp hit transient slap (first 45 ms)
                float slapEnv = Mathf.Exp(-t * 55f);
                float slap = bpState * slapEnv * 0.55f;

                // 3. Subtle pained breath / vocal formant decay (starts at ~18 ms)
                float voiceT = Mathf.Max(0f, t - 0.018f);
                float voiceEnv = (t >= 0.018f ? Mathf.Clamp01(voiceT / 0.025f) * Mathf.Exp(-voiceT * 11f) : 0f);
                float f0 = 210f - 45f * voiceT;
                float voice = (Mathf.Sin(2f * Mathf.PI * f0 * voiceT) * 0.45f
                             + Mathf.Sin(2f * Mathf.PI * f0 * 2.01f * voiceT) * 0.25f
                             + lpNoise * 0.35f) * voiceEnv * 0.42f;

                float sample = Mathf.Clamp((thud + slap + voice) * 0.92f, -0.98f, 0.98f);
                pcm[i] = (short)Mathf.RoundToInt(sample * 32767f);
            }

            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            WriteMonoWav16(fullPath, pcm, sampleRate);
        }

        private static void WriteMonoWav16(string path, short[] samples, int sampleRate)
        {
            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (var bw = new BinaryWriter(fs))
            {
                int dataBytes = samples.Length * 2;
                bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(36 + dataBytes);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // Mono
                bw.Write(sampleRate);
                bw.Write(sampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                bw.Write(dataBytes);
                for (int i = 0; i < samples.Length; i++) bw.Write(samples[i]);
            }
        }

        private static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{child}"))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
