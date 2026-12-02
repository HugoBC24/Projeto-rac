using UnityEngine;

namespace ProjectRac.Map
{
    /// <summary>
    /// Scales a Unity primitive Cube's UVs to match its real-world dimensions so wall/floor
    /// textures tile cleanly without stretching across different wall lengths or floor slabs.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter))]
    public class WorldBoxUVScaler : MonoBehaviour
    {
        [SerializeField] private float tileWidthMeters = 3.0f;
        [SerializeField] private float tileHeightMeters = 3.6f;

        private Mesh _instanceMesh;
        private Vector3 _lastScale;

        private void OnEnable()
        {
            ApplyWorldUVs();
        }

        private void OnDestroy()
        {
            if (_instanceMesh != null)
            {
                if (Application.isPlaying) Destroy(_instanceMesh);
                else DestroyImmediate(_instanceMesh);
            }
        }

        public void Configure(float tileWidth, float tileHeight)
        {
            tileWidthMeters = Mathf.Max(0.25f, tileWidth);
            tileHeightMeters = Mathf.Max(0.25f, tileHeight);
            _lastScale = Vector3.zero;
            ApplyWorldUVs();
        }

        public void ApplyWorldUVs()
        {
            Vector3 scale = transform.lossyScale;
            if ((scale - _lastScale).sqrMagnitude < 0.0001f && _instanceMesh != null) return;

            var mf = GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return;

            Mesh src = _instanceMesh != null ? _instanceMesh : mf.sharedMesh;
            if (src.vertexCount != 24) return;

            if (_instanceMesh == null)
            {
                _instanceMesh = Instantiate(src);
                _instanceMesh.name = $"{gameObject.name}_WorldUV";
                mf.sharedMesh = _instanceMesh;
            }

            Vector3[] verts = _instanceMesh.vertices;
            Vector3[] norms = _instanceMesh.normals;
            Vector2[] uvs = new Vector2[verts.Length];

            float sx = Mathf.Abs(scale.x);
            float sy = Mathf.Abs(scale.y);
            float sz = Mathf.Abs(scale.z);
            float invW = 1f / Mathf.Max(0.25f, tileWidthMeters);
            float invH = 1f / Mathf.Max(0.25f, tileHeightMeters);

            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 v = verts[i];
                Vector3 n = norms[i];
                if (Mathf.Abs(n.y) > 0.5f)
                {
                    // Floor / Ceiling (XZ plane)
                    uvs[i] = new Vector2((v.x + 0.5f) * sx * invW, (v.z + 0.5f) * sz * invH);
                }
                else if (Mathf.Abs(n.x) > 0.5f)
                {
                    // East / West wall face (ZY plane)
                    uvs[i] = new Vector2((v.z + 0.5f) * sz * invW, (v.y + 0.5f) * sy * invH);
                }
                else
                {
                    // North / South wall face (XY plane)
                    uvs[i] = new Vector2((v.x + 0.5f) * sx * invW, (v.y + 0.5f) * sy * invH);
                }
            }

            _instanceMesh.uv = uvs;
            _lastScale = scale;
        }
    }
}
