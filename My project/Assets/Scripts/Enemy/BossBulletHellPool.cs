using System.Collections.Generic;
using UnityEngine;
using ProjectRac.Player;

namespace ProjectRac.Enemy
{
    /// <summary>
    /// Object pool for Touhou-style glowing red-rimmed white danmaku orbs during Boss Phase 2.
    /// </summary>
    public class BossBulletHellPool : MonoBehaviour
    {
        [SerializeField] private int initialCapacity = 160;
        [SerializeField] private float playerHitInvulnSeconds = 0.55f;

        private readonly Queue<BossBulletHellOrb> _available = new Queue<BossBulletHellOrb>();
        private readonly List<BossBulletHellOrb> _activeOrbs = new List<BossBulletHellOrb>();
        private Material _coreMat;
        private Material _rimMat;
        private float _nextDamageAllowedTime;

        public int ActiveCount => _activeOrbs.Count;

        private void Awake()
        {
            EnsureMaterials();
            for (int i = 0; i < initialCapacity; i++)
            {
                _available.Enqueue(CreateOrb());
            }
        }

        public bool CanDamagePlayer() => Time.time >= _nextDamageAllowedTime;
        public void NotifyPlayerDamaged() => _nextDamageAllowedTime = Time.time + playerHitInvulnSeconds;

        public void SpawnOrb(
            Vector3 origin,
            Vector3 directionXZ,
            float speed,
            float damage,
            float hitRadius,
            Transform playerTransform,
            PlayerHealth playerHealth,
            float minX, float maxX, float minZ, float maxZ)
        {
            EnsureMaterials();
            BossBulletHellOrb orb = _available.Count > 0 ? _available.Dequeue() : CreateOrb();
            _activeOrbs.Add(orb);
            orb.Launch(this, origin, directionXZ, speed, damage, hitRadius, playerTransform, playerHealth, minX, maxX, minZ, maxZ);
        }

        public void ReturnOrb(BossBulletHellOrb orb)
        {
            if (orb == null) return;
            _activeOrbs.Remove(orb);
            _available.Enqueue(orb);
        }

        public void RecycleAll()
        {
            for (int i = _activeOrbs.Count - 1; i >= 0; i--)
            {
                if (_activeOrbs[i] != null) _activeOrbs[i].Recycle();
            }
            _activeOrbs.Clear();
        }

        private BossBulletHellOrb CreateOrb()
        {
            // Glowing crimson outer aura + bright white Touhou bullet core (visible clearly from top-down!)
            GameObject root = new GameObject("TouhouOrb");
            root.transform.SetParent(transform, false);

            GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rim.name = "OuterRim";
            rim.transform.SetParent(root.transform, false);
            rim.transform.localScale = new Vector3(0.62f, 0.28f, 0.62f);
            Destroy(rim.GetComponent<Collider>());
            rim.GetComponent<Renderer>().sharedMaterial = _rimMat;

            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "WhiteCore";
            core.transform.SetParent(root.transform, false);
            core.transform.localPosition = new Vector3(0f, 0.14f, 0f);
            core.transform.localScale = new Vector3(0.42f, 0.24f, 0.42f);
            Destroy(core.GetComponent<Collider>());
            core.GetComponent<Renderer>().sharedMaterial = _coreMat;

            var orb = root.AddComponent<BossBulletHellOrb>();
            root.SetActive(false);
            return orb;
        }

        private void EnsureMaterials()
        {
            if (_coreMat != null && _rimMat != null) return;
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");

            _coreMat = new Material(unlit);
            SetMatColor(_coreMat, new Color(1.0f, 0.98f, 0.92f, 1f));

            _rimMat = new Material(unlit);
            SetMatColor(_rimMat, new Color(0.95f, 0.14f, 0.18f, 1f));
        }

        private static void SetMatColor(Material mat, Color c)
        {
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            else mat.color = c;
        }
    }
}
