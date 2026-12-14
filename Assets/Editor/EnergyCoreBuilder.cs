#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;


public static class EnergyCoreBuilder
{
    private const string Root = "Assets/World/Quest";
    private static readonly Color Cyan = new Color(0.3f, 0.85f, 1f);
    private static readonly string[] Markers = { "Core1_Settlement", "Core2_Shrine", "Core3_SpiderNest" };
    private static readonly string[] Names = { "EnergyCore_Settlement", "EnergyCore_Shrine", "EnergyCore_SpiderNest" };

    [MenuItem("Tools/Dimension Instability/Build Energy Cores")]
    public static void Build()
    {
        var terrain = Terrain.activeTerrain;
        if (terrain == null) { EditorUtility.DisplayDialog("Energy Cores", "No terrain in the open scene.", "OK"); return; }
        foreach (var f in new[] { Root, Root + "/Audio", Root + "/Icons", Root + "/Textures", Root + "/Meshes", Root + "/Materials", Root + "/Items" })
            EnsureFolder(f);

        // ---- assets
        // Found by file name anywhere in the project.
        var hum = AssetDatabase.LoadAssetAtPath<AudioClip>(FindFile("EnergyCore_Hum", "AudioClip"));
        var collect = AssetDatabase.LoadAssetAtPath<AudioClip>(FindFile("EnergyCore_Collect", "AudioClip"));
        Sprite icon = ImportSprite(FindFile("EnergyCore_Icon", "Texture2D"));
        Texture2D glowTex = ImportGlow(FindFile("Glow_Soft", "Texture2D"));
        if (hum == null) Debug.LogWarning("Energy Cores: EnergyCore_Hum.wav not found in the project.");
        if (collect == null) Debug.LogWarning("Energy Cores: EnergyCore_Collect.wav not found in the project.");
        if (icon == null) Debug.LogWarning("Energy Cores: EnergyCore_Icon.png not found in the project.");
        if (glowTex == null) Debug.LogWarning("Energy Cores: Glow_Soft.png not found in the project.");

        Mesh torus = SaveMesh(Torus(0.5f, 0.03f, 40, 10), "QI_Torus");
        Mesh shard = SaveMesh(Octahedron(), "QI_Shard");

        var coreMat = Mat("QI_CoreInner", new Color(0.75f, 0.97f, 1f), Cyan * 2.6f, 0.9f, 0f);
        var shellMat = Additive("QI_CoreShell", null, new Color(0.25f, 0.7f, 0.9f, 0.22f));
        var ringMat = Mat("QI_Ring", new Color(0.62f, 0.48f, 0.26f), Cyan * 0.25f, 0.65f, 0.75f);
        var shardMat = Mat("QI_Shard", new Color(0.55f, 0.92f, 1f), Cyan * 1.4f, 0.9f, 0f);
        var runeMat = Mat("QI_Rune", new Color(0.12f, 0.2f, 0.22f), Cyan * 2.0f, 0.2f, 0f);
        var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/World/SetPieces/SP_Stone.mat") ?? Mat("QI_Stone", new Color(0.6f, 0.58f, 0.54f), null, 0.1f, 0f);
        var darkStone = AssetDatabase.LoadAssetAtPath<Material>("Assets/World/SetPieces/SP_DarkStone.mat") ?? Mat("QI_DarkStone", new Color(0.38f, 0.37f, 0.36f), null, 0.1f, 0f);
        var moss = AssetDatabase.LoadAssetAtPath<Material>("Assets/World/SetPieces/SP_Moss.mat") ?? Mat("QI_Moss", new Color(0.3f, 0.48f, 0.2f), null, 0.1f, 0f);
        var particleMat = Additive("QI_Particle", glowTex, new Color(0.5f, 0.5f, 0.5f, 0.5f));
        var beaconMat = Additive("QI_Beacon", null, new Color(0.5f, 0.5f, 0.5f, 0.5f));

        ItemDefinition item = ItemAsset("EnergyCore", "energy_core", "Energy Core",
            "A crackling core of rift energy. Three are needed to restore the Rift Portal.", icon, 3);

        // ---- build
        var group = GameObject.Find("QuestItems");
        if (group == null) { group = new GameObject("QuestItems"); Undo.RegisterCreatedObjectUndo(group, "Energy Cores"); }
        var cores = group.transform.Find("EnergyCores");
        if (cores != null) Undo.DestroyObjectImmediate(cores.gameObject);
        cores = new GameObject("EnergyCores").transform;
        cores.SetParent(group.transform);
        Undo.RegisterCreatedObjectUndo(cores.gameObject, "Energy Cores");

        for (int k = 0; k < Markers.Length; k++)
        {
            string marker = Markers[k], name = Names[k];
            Vector2 w = MarkerWorld(terrain, marker);
            var root = new GameObject(name);
            root.transform.SetParent(cores);
            root.transform.position = new Vector3(w.x, LowestGround(terrain, w, 0.8f), w.y);
            root.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            var qi = root.AddComponent<QuestItem>();
            qi.type = QuestItemType.EnergyCore; qi.displayName = "Energy Core"; qi.inventoryItem = item; qi.totalInLevel = 3;

            // Plinth
            var ped = Child(root.transform, "Plinth", Vector3.zero);
            Box(ped, "Base", new Vector3(0, 0.1f, 0), new Vector3(1.5f, 0.4f, 1.5f), darkStone, true);
            var col = Box(ped, "Column", new Vector3(0, 0.7f, 0), new Vector3(0.75f, 0.8f, 0.75f), stone, true);
            col.transform.localRotation = Quaternion.Euler(0, 45f, 0);
            Box(ped, "Top", new Vector3(0, 1.15f, 0), new Vector3(1.05f, 0.16f, 1.05f), stone, true);
            var runes = new List<Renderer>();
            for (int i = 0; i < 4; i++)
            {
                var r = Box(ped, "Rune", Quaternion.Euler(0, i * 90f, 0) * new Vector3(0, 1.24f, 0.4f), new Vector3(0.32f, 0.04f, 0.1f), runeMat, false);
                r.transform.localRotation = Quaternion.Euler(0, i * 90f, 0);
                runes.Add(r.GetComponent<Renderer>());
                var side = Box(ped, "SideRune", Quaternion.Euler(0, i * 90f + 45f, 0) * new Vector3(0, 0.7f, 0.531f), new Vector3(0.1f, 0.4f, 0.03f), runeMat, false);
                side.transform.localRotation = Quaternion.Euler(0, i * 90f + 45f, 0);
                runes.Add(side.GetComponent<Renderer>());
            }
            for (int i = 0; i < 4; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                var m = Prim(PrimitiveType.Sphere, ped, "Moss", new Vector3(Mathf.Cos(a) * 0.62f, Random.Range(0.25f, 0.4f), Mathf.Sin(a) * 0.62f),
                    new Vector3(Random.Range(0.3f, 0.5f), 0.18f, Random.Range(0.3f, 0.5f)), moss, false);
            }

            // Floating core
            var floater = Child(root.transform, "Floater", new Vector3(0, 1.95f, 0));
            var spinner = Child(floater, "Spinner", Vector3.zero);
            var inner = Prim(PrimitiveType.Sphere, spinner, "Core", Vector3.zero, Vector3.one * 0.42f, coreMat, false);
            Prim(PrimitiveType.Sphere, spinner, "Shell", Vector3.zero, Vector3.one * 0.72f, shellMat, false);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                var s = MeshObj(spinner, "Shard", shard, shardMat, new Vector3(Mathf.Cos(a) * 0.68f, (i - 1) * 0.12f, Mathf.Sin(a) * 0.68f), new Vector3(0.08f, 0.2f, 0.08f));
                s.transform.localRotation = Quaternion.Euler(Random.Range(-20f, 20f), 0, Random.Range(-20f, 20f));
            }
            var ringA = MeshObj(floater, "RingA", torus, ringMat, Vector3.zero, Vector3.one * 1.1f);
            ringA.transform.localRotation = Quaternion.Euler(70f, 0, 0);
            var ringB = MeshObj(floater, "RingB", torus, ringMat, Vector3.zero, Vector3.one * 0.92f);
            ringB.transform.localRotation = Quaternion.Euler(0, 0, 70f);

            var lightGo = Child(floater, "Light", Vector3.zero);
            var light = lightGo.gameObject.AddComponent<Light>();
            light.type = LightType.Point; light.color = Cyan; light.range = 7f; light.intensity = 1.8f; light.shadows = LightShadows.None;

            // Particles
            var sparks = Sparks(Child(root.transform, "Sparks", new Vector3(0, 1.95f, 0)), particleMat);
            Halo(Child(sparks.transform, "Halo", Vector3.zero), particleMat);
            var burst = Burst(Child(root.transform, "CollectBurst", new Vector3(0, 1.95f, 0)), particleMat);

            // Floating [E] marker
            // Created with a RectTransform up front: TextMeshPro needs one.
            var marker3d = new GameObject("KeyMarker", typeof(RectTransform));
            marker3d.transform.SetParent(root.transform, false);
            marker3d.transform.localPosition = new Vector3(0, 2.95f, 0);
            var tmp = marker3d.AddComponent<TextMeshPro>();
            tmp.text = "[E]"; tmp.fontSize = 3.5f; tmp.fontStyle = FontStyles.Bold; tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.rectTransform.sizeDelta = new Vector2(2f, 0.8f);

            // Faint light beam so it can be spotted from a distance
            var beamGo = Child(root.transform, "Beacon", Vector3.zero);
            var beam = beamGo.gameObject.AddComponent<LineRenderer>();
            beam.useWorldSpace = false; beam.positionCount = 2;
            beam.SetPositions(new[] { new Vector3(0, 2.3f, 0), new Vector3(0, 26f, 0) });
            beam.widthCurve = AnimationCurve.Linear(0, 0.28f, 1, 0.04f);
            beam.sharedMaterial = beaconMat;
            var bg = new Gradient();
            bg.SetKeys(new[] { new GradientColorKey(Cyan, 0), new GradientColorKey(Cyan, 1) },
                       new[] { new GradientAlphaKey(0.22f, 0), new GradientAlphaKey(0f, 1) });
            beam.colorGradient = bg;
            beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Quiet 3D hum
            var src = root.AddComponent<AudioSource>();
            src.clip = hum; src.loop = true; src.playOnAwake = true;
            src.spatialBlend = 1f; src.rolloffMode = AudioRolloffMode.Linear; src.minDistance = 1.5f; src.maxDistance = 10f;
            src.volume = 0.25f; src.dopplerLevel = 0f;

            qi.floater = floater; qi.spinner = spinner; qi.rings = new[] { ringA.transform, ringB.transform };
            qi.glowRenderers = new[] { inner.GetComponent<Renderer>() };
            qi.glowLight = light; qi.idleParticles = sparks; qi.collectBurst = burst;
            qi.keyMarker = marker3d; qi.beacon = beam; qi.pedestalRunes = runes.ToArray();
            qi.hum = src; qi.collectClip = collect;

            ClearAround(terrain, w, 2.2f);
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = cores.gameObject;
        Debug.Log("Energy Cores built: settlement, shrine and spider nest. Ctrl+S, then Play.");
    }

    // ------------------------------------------------------------ particles
    private static ParticleSystem Sparks(Transform t, Material m)
    {
        var ps = t.gameObject.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
        main.startColor = new ParticleSystem.MinMaxGradient(Cyan, new Color(0.85f, 1f, 1f));
        main.gravityModifier = -0.06f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 150;
        var em = ps.emission; em.rateOverTime = 12f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.45f;
        var col = ps.colorOverLifetime; col.enabled = true; col.color = FadeInOut();
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.3f; noise.frequency = 0.8f;
        t.GetComponent<ParticleSystemRenderer>().sharedMaterial = m;
        return ps;
    }

    private static void Halo(Transform t, Material m)
    {
        var ps = t.gameObject.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.startLifetime = 2f; main.startSpeed = 0f; main.startSize = 2.3f;
        main.startColor = new Color(Cyan.r, Cyan.g, Cyan.b, 0.35f);
        main.simulationSpace = ParticleSystemSimulationSpace.Local; main.maxParticles = 3;
        var em = ps.emission; em.rateOverTime = 1f;
        var sh = ps.shape; sh.enabled = false;
        var col = ps.colorOverLifetime; col.enabled = true; col.color = FadeInOut();
        var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.85f, 1, 1.1f));
        var r = t.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.sortingFudge = 10f;
    }

    private static ParticleSystem Burst(Transform t, Material m)
    {
        var ps = t.gameObject.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 1f; main.loop = false; main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
        main.startColor = new ParticleSystem.MinMaxGradient(Cyan, Color.white);
        main.gravityModifier = 0.2f;
        main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 120;
        var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)70) });
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.3f;
        var col = ps.colorOverLifetime; col.enabled = true; col.color = FadeInOut();
        var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1f, 1, 0f));
        t.GetComponent<ParticleSystemRenderer>().sharedMaterial = m;
        return ps;
    }

    private static ParticleSystem.MinMaxGradient FadeInOut()
    {
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                  new[] { new GradientAlphaKey(0f, 0), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1) });
        return new ParticleSystem.MinMaxGradient(g);
    }

    // ------------------------------------------------------------ meshes
    private static Mesh Torus(float R, float r, int seg, int sides)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        for (int i = 0; i <= seg; i++)
        {
            float u = i / (float)seg * Mathf.PI * 2f;
            Vector3 c = new Vector3(Mathf.Cos(u), 0, Mathf.Sin(u));
            for (int j = 0; j <= sides; j++)
            {
                float w = j / (float)sides * Mathf.PI * 2f;
                Vector3 nn = c * Mathf.Cos(w) + Vector3.up * Mathf.Sin(w);
                v.Add(c * R + nn * r); n.Add(nn); uv.Add(new Vector2(i / (float)seg, j / (float)sides));
            }
        }
        for (int i = 0; i < seg; i++)
            for (int j = 0; j < sides; j++)
            {
                int a = i * (sides + 1) + j, b = a + sides + 1;
                tri.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
            }
        var m = new Mesh { name = "QI_Torus" };
        m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateBounds();
        return m;
    }

    private static Mesh Octahedron()
    {
        Vector3[] p = { Vector3.up, Vector3.down, Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
        int[,] f = { { 0, 4, 2 }, { 0, 2, 5 }, { 0, 5, 3 }, { 0, 3, 4 }, { 1, 2, 4 }, { 1, 5, 2 }, { 1, 3, 5 }, { 1, 4, 3 } };
        var v = new List<Vector3>(); var tri = new List<int>();
        for (int i = 0; i < 8; i++)
            for (int k = 0; k < 3; k++) { tri.Add(v.Count); v.Add(p[f[i, k]]); }
        var m = new Mesh { name = "QI_Shard" };
        m.SetVertices(v); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    private static Mesh SaveMesh(Mesh m, string name)
    {
        string path = $"{Root}/Meshes/{name}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) return existing;
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // ------------------------------------------------------------ assets
    private static ItemDefinition ItemAsset(string file, string id, string display, string desc, Sprite icon, int stack)
    {
        string path = $"{Root}/Items/{file}.asset";
        var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
        if (item == null) { item = ScriptableObject.CreateInstance<ItemDefinition>(); AssetDatabase.CreateAsset(item, path); }
        var so = new SerializedObject(item);
        so.FindProperty("itemId").stringValue = id;
        so.FindProperty("displayName").stringValue = display;
        so.FindProperty("description").stringValue = desc;
        so.FindProperty("icon").objectReferenceValue = icon;
        so.FindProperty("category").enumValueIndex = (int)ItemCategory.Quest;
        so.FindProperty("maxStackSize").intValue = stack;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(item);
        return item;
    }

    private static string FindFile(string fileName, string type)
    {
        foreach (string guid in AssetDatabase.FindAssets($"{fileName} t:{type}"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == fileName) return path;
        }
        return null;
    }

    private static Sprite ImportSprite(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return null;
        if (imp.textureType != TextureImporterType.Sprite)
        {
            imp.textureType = TextureImporterType.Sprite; imp.alphaIsTransparency = true; imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Texture2D ImportGlow(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return null;
        if (!imp.alphaIsTransparency || imp.wrapMode != TextureWrapMode.Clamp)
        {
            imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Clamp; imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Material Mat(string name, Color c, Color? emission, float gloss, float metallic)
    {
        string path = $"{Root}/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, path); }
        m.color = c;
        m.SetFloat("_Glossiness", gloss); m.SetFloat("_Metallic", metallic);
        if (emission.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value); }
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Material Additive(string name, Texture tex, Color tint)
    {
        string path = $"{Root}/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            var sh = Shader.Find("Legacy Shaders/Particles/Additive") ?? Shader.Find("Particles/Standard Unlit");
            m = new Material(sh); AssetDatabase.CreateAsset(m, path);
        }
        if (tex != null) m.mainTexture = tex;
        if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", tint);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ------------------------------------------------------------ scene helpers
    private static Transform Child(Transform parent, string name, Vector3 local)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false); t.localPosition = local;
        return t;
    }

    private static GameObject Prim(PrimitiveType type, Transform parent, string name, Vector3 local, Vector3 scale, Material m, bool collider)
    {
        var g = GameObject.CreatePrimitive(type);
        g.name = name; g.transform.SetParent(parent, false);
        g.transform.localPosition = local; g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m;
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    private static GameObject Box(Transform parent, string name, Vector3 local, Vector3 scale, Material m, bool collider) =>
        Prim(PrimitiveType.Cube, parent, name, local, scale, m, collider);

    private static GameObject MeshObj(Transform parent, string name, Mesh mesh, Material m, Vector3 local, Vector3 scale)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false); g.transform.localPosition = local; g.transform.localScale = scale;
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        g.AddComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    private static Vector2 MarkerWorld(Terrain t, string name)
    {
        Vector2 p = new Vector2(WorldLayoutData.MapSize / 2f, WorldLayoutData.MapSize / 2f);
        bool found = false;
        foreach (var m in WorldLayoutData.Markers) if (m.name == name) { p = m.pos; found = true; break; }
        if (!found) Debug.LogWarning("Energy Cores: marker not found: " + name);
        Vector3 o = t.transform.position, s = t.terrainData.size;
        return new Vector2(o.x + p.x * s.x / WorldLayoutData.MapSize, o.z + p.y * s.z / WorldLayoutData.MapSize);
    }

    private static float LowestGround(Terrain t, Vector2 p, float r)
    {
        float y = float.MaxValue;
        for (int i = 0; i <= 8; i++)
        {
            Vector2 q = i == 8 ? p : p + new Vector2(Mathf.Cos(i * 0.785f), Mathf.Sin(i * 0.785f)) * r;
            y = Mathf.Min(y, t.SampleHeight(new Vector3(q.x, 0, q.y)));
        }
        return y + t.transform.position.y;
    }

    /// <summary>Removes terrain trees and grass right around the plinth.</summary>
    private static void ClearAround(Terrain t, Vector2 p, float radius)
    {
        var d = t.terrainData; Vector3 o = t.transform.position, s = d.size;
        Undo.RegisterCompleteObjectUndo(d, "Clear around core");
        var kept = new List<TreeInstance>();
        foreach (var tr in d.treeInstances)
            if (Vector2.Distance(new Vector2(o.x + tr.position.x * s.x, o.z + tr.position.z * s.z), p) > radius + 1.5f) kept.Add(tr);
        if (kept.Count != d.treeInstances.Length) d.SetTreeInstances(kept.ToArray(), true);
        int res = d.detailResolution;
        if (res <= 0) return;
        int cx = Mathf.RoundToInt((p.x - o.x) / s.x * res), cz = Mathf.RoundToInt((p.y - o.z) / s.z * res);
        int rr = Mathf.CeilToInt(radius / s.x * res) + 1;
        int x0 = Mathf.Clamp(cx - rr, 0, res - 1), z0 = Mathf.Clamp(cz - rr, 0, res - 1);
        int w = Mathf.Clamp(cx + rr, 0, res - 1) - x0 + 1, h = Mathf.Clamp(cz + rr, 0, res - 1) - z0 + 1;
        for (int layer = 0; layer < d.detailPrototypes.Length; layer++)
        {
            var map = d.GetDetailLayer(x0, z0, w, h, layer);
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x0 + x - cx) * s.x / res, dz = (z0 + z - cz) * s.z / res;
                    if (dx * dx + dz * dz < radius * radius) map[z, x] = 0;
                }
            d.SetDetailLayer(x0, z0, layer, map);
        }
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
