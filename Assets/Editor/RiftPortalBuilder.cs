#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;


public static class RiftPortalBuilder
{
    private const string Folder = "Assets/World/Portal";
    private const float Radius = 4.2f;
    private const int Blocks = 18;                  // 20 degrees each
    // Socket angles on the ring (degrees, 0 = right, 90 = top) for Core1, Core2, Core3, Sun Relic, Frost Crystal.
    private static readonly float[] SocketAngles = { 110f, 90f, 70f, 180f, 0f };
    private static readonly string[] SocketNames = { "Socket_Core1", "Socket_Core2", "Socket_Core3", "Socket_SunRelic", "Socket_FrostCrystal" };

    [MenuItem("Tools/Dimension Instability/Build Rift Portal")]
    private static void Build()
    {
        Terrain terrain = Terrain.activeTerrain;
        if (terrain == null) { EditorUtility.DisplayDialog("Rift Portal", "No terrain in the open scene.", "OK"); return; }
        EnsureFolder(Folder);

        var old = GameObject.Find("RiftPortal");
        if (old != null) Undo.DestroyObjectImmediate(old);

        var stone = Mat("Portal_Stone", new Color(0.56f, 0.54f, 0.49f));
        var darkStone = Mat("Portal_DarkStone", new Color(0.36f, 0.35f, 0.33f));
        var moss = Mat("Portal_Moss", new Color(0.3f, 0.48f, 0.18f));
        var carved = Mat("Portal_Carving", new Color(0.22f, 0.22f, 0.21f));

        // Position: Rift Site marker, facing the spawn.
        Vector2 site = Find("RiftSite"), spawn = Find("Spawn");
        Vector3 o = terrain.transform.position, s = terrain.terrainData.size;
        Vector3 pos = new Vector3(o.x + site.x * s.x / WorldLayoutData.MapSize, 0f, o.z + site.y * s.z / WorldLayoutData.MapSize);
        Vector3 spawnPos = new Vector3(o.x + spawn.x * s.x / WorldLayoutData.MapSize, 0f, o.z + spawn.y * s.z / WorldLayoutData.MapSize);
        pos.y = terrain.SampleHeight(pos) + o.y - 0.3f;

        var root = new GameObject("RiftPortal");
        Undo.RegisterCreatedObjectUndo(root, "Build Rift Portal");
        root.transform.position = pos;
        Vector3 face = spawnPos - pos; face.y = 0f;
        root.transform.rotation = Quaternion.LookRotation(face.normalized);

        // Stepped platform (0.3 m steps so the player can walk up)
        var platform = Child(root.transform, "Platform");
        Prim(platform, PrimitiveType.Cylinder, "Step1", new Vector3(0, 0.2f, 0), new Vector3(14f, 0.2f, 14f), darkStone);
        Prim(platform, PrimitiveType.Cylinder, "Step2", new Vector3(0, 0.5f, 0), new Vector3(11f, 0.2f, 11f), stone);
        Prim(platform, PrimitiveType.Cylinder, "Step3", new Vector3(0, 0.8f, 0), new Vector3(8f, 0.2f, 8f), stone);
        for (int i = 0; i < 12; i++)   // carved symbols on the top step
        {
            float a = i * 30f * Mathf.Deg2Rad;
            var r = Prim(platform, PrimitiveType.Cube, "Engraving" + i,
                new Vector3(Mathf.Cos(a) * 3.1f, 1.005f, Mathf.Sin(a) * 3.1f), new Vector3(0.5f, 0.02f, 0.14f), carved);
            r.transform.localRotation = Quaternion.Euler(0f, -i * 30f, 0f);
            Object.DestroyImmediate(r.GetComponent<Collider>());
        }

        // Complete stone ring
        var ring = Child(root.transform, "Ring");
        float centreY = 1.0f + Radius + 0.6f;
        var rng = new System.Random(7);
        for (int i = 0; i < Blocks; i++)
        {
            float deg = i * 360f / Blocks;
            float a = deg * Mathf.Deg2Rad;
            var block = Prim(ring, PrimitiveType.Cube, "Block" + i,
                new Vector3(Mathf.Cos(a) * Radius, centreY + Mathf.Sin(a) * Radius, 0f), new Vector3(1.15f, 1.5f, 1.3f), stone);
            block.transform.localRotation = Quaternion.Euler(0f, 0f, deg);
            var strip = Prim(block.transform, PrimitiveType.Cube, "Carving", new Vector3(0f, 0f, 0.52f), new Vector3(0.25f, 0.55f, 0.04f), carved);
            Object.DestroyImmediate(strip.GetComponent<Collider>());
            if (deg >= 40f && deg <= 160f && rng.NextDouble() < 0.7)
            {
                var m = Prim(block.transform, PrimitiveType.Sphere, "Moss", new Vector3(0.45f, 0f, 0f), new Vector3(0.35f, 1.1f, 1.1f), moss);
                Object.DestroyImmediate(m.GetComponent<Collider>());
            }
        }

        // Five empty sockets on the front of the ring
        var sockets = Child(root.transform, "Sockets");
        for (int i = 0; i < 5; i++)
        {
            float a = SocketAngles[i] * Mathf.Deg2Rad;
            Vector3 p = new Vector3(Mathf.Cos(a) * Radius, centreY + Mathf.Sin(a) * Radius, 0.85f);
            var socket = Prim(sockets, PrimitiveType.Cylinder, SocketNames[i], p, new Vector3(1.15f, 0.12f, 1.15f), stone);
            socket.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Object.DestroyImmediate(socket.GetComponent<Collider>());
            var hollow = Prim(socket.transform, PrimitiveType.Cylinder, "Hollow", new Vector3(0, 0.55f, 0), new Vector3(0.75f, 0.2f, 0.75f), darkStone);
            Object.DestroyImmediate(hollow.GetComponent<Collider>());
        }

        // Safe sanctuary around the portal (enemies won't follow).
        var sanctuary = Child(root.transform, "Sanctuary");
        var sphere = sanctuary.gameObject.AddComponent<SphereCollider>();
        sphere.radius = 12f; sphere.isTrigger = true;
        var zone = sanctuary.gameObject.AddComponent<SafeZone>();
        var so = new SerializedObject(zone);
        so.FindProperty("zoneName").stringValue = "Rift Sanctuary";
        so.ApplyModifiedPropertiesWithoutUndo();

        foreach (var t in root.GetComponentsInChildren<Transform>())
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);

        Selection.activeGameObject = root;
        AssetDatabase.SaveAssets();
        Debug.Log("Rift Portal built (plain stone version).");
    }

    // ---------------------------------------------------------------- helpers
    private static Vector2 Find(string name)
    {
        foreach (var m in WorldLayoutData.Markers) if (m.name == name) return m.pos;
        return new Vector2(WorldLayoutData.MapSize / 2f, WorldLayoutData.MapSize / 2f);
    }

    private static Transform Child(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static GameObject Prim(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 scale, Material mat)
    {
        var p = GameObject.CreatePrimitive(type);
        p.name = name;
        p.transform.SetParent(parent, false);
        p.transform.localPosition = localPos;
        p.transform.localScale = scale;
        p.GetComponent<Renderer>().sharedMaterial = mat;
        if (type == PrimitiveType.Cylinder)
        {
            // Unity's cylinder uses a capsule collider; flattened it becomes a big invisible dome.
            Object.DestroyImmediate(p.GetComponent<Collider>());
            p.AddComponent<MeshCollider>();
        }
        return p;
    }

    private static Material Mat(string name, Color c)
    {
        string path = $"{Folder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, path); }
        m.color = c;
        m.SetFloat("_Glossiness", 0.12f);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        int i = folder.LastIndexOf('/');
        EnsureFolder(folder.Substring(0, i));
        AssetDatabase.CreateFolder(folder.Substring(0, i), folder.Substring(i + 1));
    }
}
#endif
