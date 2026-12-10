#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;


public static class MapMarkerPlacer
{
    [MenuItem("Tools/Dimension Instability/Place Map Markers")]
    private static void PlaceMarkers()
    {
        Terrain terrain = Terrain.activeTerrain;
        if (terrain == null)
        {
            EditorUtility.DisplayDialog("Map markers", "No terrain found in the open scene.", "OK");
            return;
        }

        GameObject old = GameObject.Find("MapMarkers");
        if (old != null) Undo.DestroyObjectImmediate(old);

        GameObject root = new GameObject("MapMarkers");
        Undo.RegisterCreatedObjectUndo(root, "Place map markers");

        Vector3 origin = terrain.transform.position;
        Vector3 size = terrain.terrainData.size;
        float sx = size.x / WorldLayoutData.MapSize, sz = size.z / WorldLayoutData.MapSize;

        foreach (var m in WorldLayoutData.Markers)
        {
            Transform group = root.transform.Find(m.group);
            if (group == null)
            {
                group = new GameObject(m.group).transform;
                group.SetParent(root.transform);
            }

            Vector3 pos = origin + new Vector3(m.pos.x * sx, 0f, m.pos.y * sz);
            pos.y = terrain.SampleHeight(pos) + origin.y;

            var marker = new GameObject(m.name);
            marker.transform.SetParent(group);
            marker.transform.position = pos;
            EditorGUIUtility.SetIconForObject(marker,
                (Texture2D)EditorGUIUtility.IconContent(IconFor(m.group)).image);
        }

        Selection.activeGameObject = root;
        Debug.Log($"Placed {WorldLayoutData.Markers.Length} map markers.");
    }

    private static string IconFor(string group)
    {
        switch (group)
        {
            case "EnergyCores": return "sv_label_1";
            case "EnemySpawns": return "sv_label_6";
            case "Resources":   return "sv_label_4";
            case "Animals":     return "sv_label_3";
            case "Signposts":   return "sv_label_5";
            default:            return "sv_label_2";
        }
    }
}
#endif
