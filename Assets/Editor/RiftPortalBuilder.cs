#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;


public static class RiftPortalBuilder
{
    private const string Folder = "Assets/World/Portal";
    private const float Radius = 4.2f;
    private const int Blocks = 18;                  // 20 degrees each
    // Blocks missing until a core is placed: block index -> core index.
    private static readonly Dictionary<int, int> Missing = new Dictionary<int, int>
        { { 7, 0 }, { 1, 1 }, { 2, 1 }, { 11, 2 }, { 12, 2 } };
    // Socket angles on the ring (degrees, 0 = right, 90 = top) for Core1, Core2, Core3, Sun Relic, Frost Crystal.
    private static readonly float[] SocketAngles = { 110f, 90f, 70f, 180f, 0f };

    [MenuItem("Tools/Dimension Instability/Build Rift Portal")]
    private static void Build()
    {
        Terrain terrain = Terrain.activeTerrain;
        if (terrain == null) { EditorUtility.DisplayDialog("Rift Portal", "No terrain in the open scene.", "OK"); return; }
        EnsureFolder(Folder);

        var old = GameObject.Find("RiftPortal");
        if (old != null) Undo.DestroyObjectImmediate(old);

        // Materials
        var stone = Mat("Portal_Stone", new Color(0.56f, 0.54f, 0.49f));
        var darkStone = Mat("Portal_DarkStone", new Color(0.36f, 0.35f, 0.33f));
        var moss = Mat("Portal_Moss", new Color(0.3f, 0.48f, 0.18f));
        var rune = Mat("Portal_Rune", new Color(0.15f, 0.25f, 0.27f));
        rune.EnableKeyword("_EMISSION"); rune.SetColor("_EmissionColor", Color.black);
        var core = Glow("Portal_Core", new Color(0.3f, 0.75f, 1f));
        var sun = Glow("Portal_SunRelic", new Color(1f, 0.75f, 0.2f));
        var ice = Glow("Portal_FrostCrystal", new Color(0.75f, 0.9f, 1f));
        var surface = SurfaceMaterial();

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

        var runes = new List<Renderer>();

        // Stepped platform
        var platform = Child(root.transform, "Platform");
        Prim(platform, PrimitiveType.Cylinder, "Step1", new Vector3(0, 0.2f, 0), new Vector3(14f, 0.2f, 14f), darkStone);
        Prim(platform, PrimitiveType.Cylinder, "Step2", new Vector3(0, 0.5f, 0), new Vector3(11f, 0.2f, 11f), stone);
        Prim(platform, PrimitiveType.Cylinder, "Step3", new Vector3(0, 0.8f, 0), new Vector3(8f, 0.2f, 8f), stone);
        for (int i = 0; i < 12; i++)   // engraved symbols on the top step
        {
            float a = i * 30f * Mathf.Deg2Rad;
            var r = Prim(platform, PrimitiveType.Cube, "Engraving" + i,
                new Vector3(Mathf.Cos(a) * 3.1f, 1.005f, Mathf.Sin(a) * 3.1f), new Vector3(0.5f, 0.02f, 0.14f), rune);
            r.transform.localRotation = Quaternion.Euler(0f, -i * 30f, 0f);
            Object.DestroyImmediate(r.GetComponent<Collider>());
            runes.Add(r.GetComponent<Renderer>());
        }

        // Stone ring
        var ring = Child(root.transform, "Ring");
        float centreY = 1.0f + Radius + 0.6f;   // steps rise 0.3 m so the player can walk up
        var fragments = new List<PortalFragment>();
        var rng = new System.Random(7);
        for (int i = 0; i < Blocks; i++)
        {
            float deg = i * 360f / Blocks;
            float a = deg * Mathf.Deg2Rad;
            Vector3 p = new Vector3(Mathf.Cos(a) * Radius, centreY + Mathf.Sin(a) * Radius, 0f);
            Quaternion rot = Quaternion.Euler(0f, 0f, deg);
            var block = Prim(ring, PrimitiveType.Cube, "Block" + i, p, new Vector3(1.15f, 1.5f, 1.3f), stone);
            block.transform.localRotation = rot;

            // Rune strip on the front of every block.
            var strip = Prim(block.transform, PrimitiveType.Cube, "Rune", new Vector3(0f, 0f, 0.52f), new Vector3(0.25f, 0.55f, 0.04f), rune);
            Object.DestroyImmediate(strip.GetComponent<Collider>());
            runes.Add(strip.GetComponent<Renderer>());

            // Moss on the upper blocks.
            if (deg >= 40f && deg <= 160f && rng.NextDouble() < 0.7)
            {
                var m = Prim(block.transform, PrimitiveType.Sphere, "Moss", new Vector3(0.45f, 0f, 0f), new Vector3(0.35f, 1.1f, 1.1f), moss);
                Object.DestroyImmediate(m.GetComponent<Collider>());
            }

            if (Missing.TryGetValue(i, out int coreIndex))
            {
                var frag = block.AddComponent<PortalFragment>();
                frag.restoredByCore = coreIndex;
                frag.restoredLocalPos = p;
                frag.restoredLocalRot = rot;
                float ra = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float rr = 5.2f + (float)rng.NextDouble() * 1.5f;
                frag.brokenLocalPos = new Vector3(Mathf.Cos(ra) * rr, 0.55f, Mathf.Sin(ra) * rr * 0.6f + 1.5f);
                frag.brokenLocalRot = Quaternion.Euler(rng.Next(-30, 30), rng.Next(0, 360), 80f + rng.Next(-20, 20));
                frag.Break();
                fragments.Add(frag);
            }
        }

        // Sockets + items
        var portal = root.AddComponent<RiftPortal>();
        var sockets = Child(root.transform, "Sockets");
        var lines = new List<LineRenderer>();
        Vector3 centre = new Vector3(0f, centreY, 0f);
        for (int i = 0; i < 5; i++)
        {
            float a = SocketAngles[i] * Mathf.Deg2Rad;
            Vector3 p = new Vector3(Mathf.Cos(a) * Radius, centreY + Mathf.Sin(a) * Radius, 0.85f);
            var socket = Prim(sockets, PrimitiveType.Cylinder, "Socket" + i, p, new Vector3(0.9f, 0.15f, 0.9f), darkStone);
            socket.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Object.DestroyImmediate(socket.GetComponent<Collider>());
            var rim = Prim(socket.transform, PrimitiveType.Cylinder, "Rim", new Vector3(0, -0.3f, 0), new Vector3(1.15f, 0.4f, 1.15f), Glow("Portal_SocketRim", new Color(0.25f, 0.95f, 1f)));
            Object.DestroyImmediate(rim.GetComponent<Collider>());
            portal.slotGlows[i] = rim.GetComponent<Renderer>();

            GameObject item;
            Vector3 ip = p + new Vector3(0f, 0f, 0.35f);
            if (i <= 2) item = Prim(sockets, PrimitiveType.Sphere, "Item_Core" + (i + 1), ip, Vector3.one * 0.6f, core);
            else if (i == 3)
            {
                item = Prim(sockets, PrimitiveType.Cylinder, "Item_SunRelic", ip, new Vector3(0.75f, 0.06f, 0.75f), sun);
                item.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            else
            {
                item = Prim(sockets, PrimitiveType.Cube, "Item_FrostCrystal", ip, new Vector3(0.35f, 0.75f, 0.35f), ice);
                item.transform.localRotation = Quaternion.Euler(0f, 0f, 45f) * Quaternion.Euler(0f, 45f, 0f);
            }
            Object.DestroyImmediate(item.GetComponent<Collider>());
            portal.slotItems[i] = item;

            var lineGo = Child(sockets, "Energy" + i);
            var lr = lineGo.gameObject.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.positionCount = 2;
            lr.SetPosition(0, p);
            lr.SetPosition(1, centre + new Vector3(0, 0, 0.3f));
            lr.widthMultiplier = 0.08f;
            lr.material = surface;
            lr.startColor = lr.endColor = new Color(0.4f, 0.95f, 1f, 0.8f);
            lr.enabled = false;
            lines.Add(lr);
        }

        // Swirling gateway surface (disc facing forward)
        var surf = Prim(root.transform, PrimitiveType.Cylinder, "Gateway", centre, new Vector3(2f * Radius - 1.4f, 0.01f, 2f * Radius - 1.4f), surface);
        surf.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Object.DestroyImmediate(surf.GetComponent<Collider>());
        var holder = Child(root.transform, "GatewayHolder");
        holder.localPosition = centre;
        holder.localRotation = Quaternion.Euler(90f, 0f, 0f);
        surf.transform.SetParent(holder, true);

        // Light + sparks
        var lightGo = Child(root.transform, "PortalLight");
        lightGo.localPosition = centre + new Vector3(0, 0, 2f);
        var light = lightGo.gameObject.AddComponent<Light>();
        light.type = LightType.Point; light.range = 16f; light.color = new Color(0.35f, 0.85f, 1f); light.intensity = 0f;

        var sparkGo = Child(root.transform, "Sparks");
        sparkGo.localPosition = centre;
        var ps = sparkGo.gameObject.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startColor = new Color(0.5f, 0.95f, 1f);
        main.startSize = 0.12f; main.startLifetime = 1.6f; main.startSpeed = 0.6f; main.maxParticles = 300;
        main.playOnAwake = false;
        var em = ps.emission; em.rateOverTime = 40f;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = Radius - 0.6f;
        shape.rotation = new Vector3(0f, 0f, 0f);
        sparkGo.GetComponent<ParticleSystemRenderer>().material = surface;

        // Wire up
        portal.runes = runes.ToArray();
        portal.fragments = fragments.ToArray();
        portal.portalSurface = surf.transform;
        portal.portalLight = light;
        portal.energyLines = lines.ToArray();
        portal.sparks = ps;

        // Safe sanctuary around the portal (enemies won't follow).
        var sanctuary = Child(root.transform, "Sanctuary");
        var sphere = sanctuary.gameObject.AddComponent<SphereCollider>();
        sphere.radius = 12f; sphere.isTrigger = true;
        var zone = sanctuary.gameObject.AddComponent<SafeZone>();
        var so = new SerializedObject(zone);
        so.FindProperty("zoneName").stringValue = "Rift Sanctuary";
        so.ApplyModifiedPropertiesWithoutUndo();

        foreach (var t in root.GetComponentsInChildren<Transform>())
            if (t.GetComponent<PortalFragment>() == null && t.GetComponentInParent<PortalFragment>() == null)
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
        GameObjectUtility.SetStaticEditorFlags(holder.gameObject, 0);
        GameObjectUtility.SetStaticEditorFlags(surf, 0);
        foreach (var it in portal.slotItems) GameObjectUtility.SetStaticEditorFlags(it, 0);

        Selection.activeGameObject = root;
        AssetDatabase.SaveAssets();
        Debug.Log("Rift Portal built. Press Play, then P to place items one by one, O to reset.");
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

    private static Material Glow(string name, Color c)
    {
        var m = Mat(name, c);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", c * 1.6f);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        return m;
    }

    private static Material SurfaceMaterial()
    {
        string texPath = $"{Folder}/Portal_Swirl.png";
        var imp = AssetImporter.GetAtPath(texPath) as TextureImporter;
        if (imp != null && (!imp.alphaIsTransparency || imp.wrapMode != TextureWrapMode.Clamp))
        {
            imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Clamp; imp.SaveAndReimport();
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if (tex == null) Debug.LogWarning($"Rift Portal: put Portal_Swirl.png in {Folder} for the gateway swirl.");

        string path = $"{Folder}/Portal_Gateway.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            var shader = Shader.Find("Legacy Shaders/Particles/Additive") ?? Shader.Find("Particles/Standard Unlit")
                         ?? Shader.Find("Sprites/Default");
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        m.mainTexture = tex;
        if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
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
