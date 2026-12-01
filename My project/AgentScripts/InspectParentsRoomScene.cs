using System.Text;
using UnityEngine;

public static class InspectParentsRoomScene
{
    public static object Inspect()
    {
        var sb = new StringBuilder();
        var activeScene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().name;
        sb.AppendLine($"ACTIVE_SCENE={activeScene}");

        foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include))
        {
            string n = go.name.ToLowerInvariant();
            if (n.Contains("cama") || n.Contains("bau") || n.Contains("gaveta") ||
                n.Contains("escrivan") || n.Contains("bed") || n.Contains("chest") ||
                n.Contains("desk") || n.Contains("parents") || n.Contains("casajogo"))
            {
                string path = GetPath(go.transform);
                var r = go.GetComponent<Renderer>();
                string bStr = r != null
                    ? $"boundsCenter={r.bounds.center:F2} boundsSize={r.bounds.size:F2}"
                    : "noRenderer";
                var col = go.GetComponent<Collider>();
                string colStr = col != null
                    ? $"{col.GetType().Name}(center={col.bounds.center:F2},size={col.bounds.size:F2},minY={col.bounds.min.y:F2},maxY={col.bounds.max.y:F2})"
                    : "none";
                sb.AppendLine($"{path} | pos={go.transform.position:F2} | col={colStr} | {bStr}");
            }
        }
        return sb.ToString();
    }

    private static string GetPath(Transform t)
    {
        if (t.parent == null) return t.name;
        return GetPath(t.parent) + "/" + t.name;
    }
}
