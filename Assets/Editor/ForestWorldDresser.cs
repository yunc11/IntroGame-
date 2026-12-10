#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;


public class ForestWorldDresser : EditorWindow
{
    // ------------------------------------------------------------ settings
    private string modelFolder = "Assets/ThirdParty/QuaterniusNature/FBX (Unity)";
    private string textureFolder = "Assets/ThirdParty/GroundTextures";
    private string maskFolder = "Assets/ThirdParty/WorldMasks";
    private string generatedFolder = "Assets/ThirdParty/Generated";

    private string broadleafPrefixes = "CommonTree";
    private string pinePrefixes = "Pine";
    private string deadPrefixes = "DeadTree";
    private string accentPrefixes = "TwistedTree";
    private string rockPrefixes = "Rock_M";
    private string pebblePrefixes = "Pebble";
    private string bushPrefixes = "Bush";
    private string fernPrefixes = "Fern";
    private string flowerPrefixes = "Flower,Clover,Plant";
    private string mushroomPrefixes = "Mushroom";
    private string grassPrefixes = "Grass";

    private int seed = 12345;
    private float targetTreeHeight = 9f;
    private float denseSpacing = 3.2f;          // metres between scenery trees in dense forest
    private float openTreeChance = 0.10f;       // choppable trees per 4 m cell in open woodland
    private float grassAmount = 0.6f;
    private float propAmount = 1f;
    private float fogDensity = 0.006f;
    private bool makeHarvestable = true;

    private const string RootName = "WorldDressing";
    private Terrain terrain;
    private Texture2D maskGround, maskExtra, maskZones;
    private System.Random rng;
    private float modelScale = 1f;
    private Vector2 scroll;
    private bool showPrefixes;

    [MenuItem("Tools/Dimension Instability/World Dresser")]
    private static void Open() => GetWindow<ForestWorldDresser>("World Dresser");

    private void OnGUI()
    {
        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.LabelField("Folders", EditorStyles.boldLabel);
        modelFolder = EditorGUILayout.TextField("Nature models", modelFolder);
        textureFolder = EditorGUILayout.TextField("Ground textures", textureFolder);
        maskFolder = EditorGUILayout.TextField("World masks", maskFolder);

        showPrefixes = EditorGUILayout.Foldout(showPrefixes, "Model name prefixes (comma separated)");
        if (showPrefixes)
        {
            broadleafPrefixes = EditorGUILayout.TextField("Broadleaf trees", broadleafPrefixes);
            pinePrefixes = EditorGUILayout.TextField("Pine trees", pinePrefixes);
            deadPrefixes = EditorGUILayout.TextField("Dead trees", deadPrefixes);
            accentPrefixes = EditorGUILayout.TextField("Accent trees (ruins)", accentPrefixes);
            rockPrefixes = EditorGUILayout.TextField("Rocks", rockPrefixes);
            pebblePrefixes = EditorGUILayout.TextField("Pebbles", pebblePrefixes);
            bushPrefixes = EditorGUILayout.TextField("Bushes", bushPrefixes);
            fernPrefixes = EditorGUILayout.TextField("Ferns", fernPrefixes);
            flowerPrefixes = EditorGUILayout.TextField("Flowers", flowerPrefixes);
            mushroomPrefixes = EditorGUILayout.TextField("Mushrooms", mushroomPrefixes);
            grassPrefixes = EditorGUILayout.TextField("Grass meshes", grassPrefixes);
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Settings", EditorStyles.boldLabel);
        seed = EditorGUILayout.IntField("Random seed", seed);
        targetTreeHeight = EditorGUILayout.Slider("Tree height (m)", targetTreeHeight, 4f, 18f);
        denseSpacing = EditorGUILayout.Slider("Dense forest spacing (m)", denseSpacing, 2f, 8f);
        openTreeChance = EditorGUILayout.Slider("Open woodland trees", openTreeChance, 0f, 0.5f);
        grassAmount = EditorGUILayout.Slider("Grass amount", grassAmount, 0f, 1f);
        propAmount = EditorGUILayout.Slider("Rocks / plants amount", propAmount, 0f, 2f);
        fogDensity = EditorGUILayout.Slider("Fog density", fogDensity, 0f, 0.02f);
        makeHarvestable = EditorGUILayout.Toggle("Choppable / minable", makeHarvestable);

        EditorGUILayout.Space();
        if (GUILayout.Button("DRESS EVERYTHING", GUILayout.Height(36))) Run(DressAll);
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Individual steps", EditorStyles.boldLabel);
        if (GUILayout.Button("1. Paint ground")) Run(PaintGround);
        if (GUILayout.Button("2. Scenery forest (terrain trees)")) Run(PlaceSceneryForest);
        if (GUILayout.Button("3. Choppable trees")) Run(PlaceChoppableTrees);
        if (GUILayout.Button("4. Grass")) Run(PlaceGrass);
        if (GUILayout.Button("5. Rocks and plants")) Run(PlaceProps);
        if (GUILayout.Button("6. River, pond and bridge")) Run(PlaceWater);
        if (GUILayout.Button("7. Ore nodes")) Run(PlaceOreNodes);
        if (GUILayout.Button("8. Signposts")) Run(PlaceSignposts);
        if (GUILayout.Button("9. Boundary walls")) Run(PlaceBoundary);
        if (GUILayout.Button("10. Fog and lighting")) Run(SetupAtmosphere);
        EditorGUILayout.Space();
        if (GUILayout.Button("Clear all dressing")) Run(ClearAll);
        EditorGUILayout.EndScrollView();
    }

    private void Run(System.Action step)
    {
        terrain = Terrain.activeTerrain;
        if (terrain == null)
        {
            EditorUtility.DisplayDialog("World Dresser", "No terrain found in the open scene.", "OK");
            return;
        }
        if (!LoadMasks()) return;
        rng = new System.Random(seed);
        modelScale = MeasureModelScale();
        try { step(); }
        finally { EditorUtility.ClearProgressBar(); }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
    }

    private void DressAll()
    {
        ClearAll();
        PaintGround();
        PlaceSceneryForest();
        PlaceChoppableTrees();
        PlaceGrass();
        PlaceProps();
        PlaceWater();
        PlaceOreNodes();
        PlaceSignposts();
        PlaceBoundary();
        SetupAtmosphere();
        Debug.Log("World Dresser: done. Press Ctrl+S to save the scene.");
    }

    // =================================================== 1. ground painting
    private void PaintGround()
    {
        string[] names = { "Ground_Grass", "Ground_ForestFloor", "Ground_Dirt", "Ground_Rock", "Ground_RiverBed" };
        var layers = new TerrainLayer[names.Length];
        EnsureFolder(textureFolder + "/Layers");
        for (int i = 0; i < names.Length; i++)
        {
            Texture2D tex = FindTexture(textureFolder, names[i]);
            if (tex == null) { Debug.LogError($"World Dresser: missing {names[i]} in {textureFolder}"); return; }
            string path = $"{textureFolder}/Layers/{names[i]}.terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer == null) { layer = new TerrainLayer(); AssetDatabase.CreateAsset(layer, path); }
            layer.diffuseTexture = tex;
            layer.tileSize = new Vector2(6f, 6f);
            EditorUtility.SetDirty(layer);
            layers[i] = layer;
        }
        AssetDatabase.SaveAssets();

        TerrainData data = terrain.terrainData;
        Undo.RegisterCompleteObjectUndo(data, "Paint ground");
        data.terrainLayers = layers;
        data.alphamapResolution = 512;
        int res = data.alphamapResolution;
        var maps = new float[res, res, layers.Length];
        for (int y = 0; y < res; y++)
        {
            if (y % 32 == 0) EditorUtility.DisplayProgressBar("World Dresser", "Painting ground", y / (float)res);
            for (int x = 0; x < res; x++)
            {
                float u = x / (float)(res - 1), v = y / (float)(res - 1);
                Color g = maskGround.GetPixelBilinear(u, v);
                float steep = data.GetSteepness(u, v);
                float hN = data.GetInterpolatedHeight(u, v) / data.size.y;
                float[] w = { 1f, 0f, 0f, 0f, 0f };
                Blend(w, 1, g.g * 0.85f);
                Blend(w, 2, g.r);
                Blend(w, 3, Mathf.Max(Smooth(26f, 38f, steep), Smooth(0.36f, 0.46f, hN)));
                Blend(w, 4, g.b);
                for (int l = 0; l < w.Length; l++) maps[y, x, l] = w[l];
            }
        }
        data.SetAlphamaps(0, 0, maps);
    }

    private static void Blend(float[] w, int layer, float a)
    {
        a = Mathf.Clamp01(a);
        for (int i = 0; i < w.Length; i++) w[i] *= 1f - a;
        w[layer] += a;
    }

    // ============================================ 2. scenery forest (terrain)
    private void PlaceSceneryForest()
    {
        var broad = TreePrefabs(broadleafPrefixes);
        var pine = TreePrefabs(pinePrefixes);
        var dead = TreePrefabs(deadPrefixes);
        var accent = TreePrefabs(accentPrefixes);
        var all = broad.Concat(pine).Concat(dead).Concat(accent).ToList();
        if (all.Count == 0) { Debug.LogError("World Dresser: no tree models found."); return; }

        TerrainData data = terrain.terrainData;
        Undo.RegisterCompleteObjectUndo(data, "Scenery forest");
        data.treePrototypes = all.Select(p => new TreePrototype { prefab = p }).ToArray();
        data.RefreshPrototypes();
        int Index(GameObject p) => all.IndexOf(p);

        Vector3 size = data.size;
        var trees = new List<TreeInstance>();
        float cell = denseSpacing;
        for (float z = cell * 0.5f; z < size.z; z += cell)
        {
            EditorUtility.DisplayProgressBar("World Dresser", "Planting forest", z / size.z);
            for (float x = cell * 0.5f; x < size.x; x += cell)
            {
                float px = x + Rand(-0.45f, 0.45f) * cell, pz = z + Rand(-0.45f, 0.45f) * cell;
                float u = px / size.x, v = pz / size.z;
                if (u < 0f || u > 1f || v < 0f || v > 1f) continue;
                Color g = maskGround.GetPixelBilinear(u, v);
                Color e = maskExtra.GetPixelBilinear(u, v);
                Color zn = maskZones.GetPixelBilinear(u, v);
                float steep = data.GetSteepness(u, v);
                float hN = data.GetInterpolatedHeight(u, v) / size.y;
                if (e.r > 0.35f || steep > 36f || hN > 0.6f) continue;

                bool mountain = hN > 0.34f || zn.r > 0.5f;
                float chance = mountain ? 0.18f : g.g * 0.95f;
                if (Random01() > chance) continue;

                List<GameObject> pool;
                if (zn.b > 0.5f) pool = Pick((dead, 0.5f), (pine, 0.3f), (accent, 0.2f));
                else if (mountain) pool = Pick((pine, 0.8f), (dead, 0.2f));
                else if (zn.g > 0.5f) pool = Pick((broad, 0.5f), (accent, 0.3f), (pine, 0.2f));
                else pool = Pick((pine, 0.55f), (broad, 0.45f));
                if (pool.Count == 0) pool = all;

                float s = Rand(0.8f, 1.35f) * modelScale;
                trees.Add(new TreeInstance
                {
                    prototypeIndex = Index(pool[rng.Next(pool.Count)]),
                    position = new Vector3(u, data.GetInterpolatedHeight(u, v) / size.y - 0.001f, v),
                    widthScale = s, heightScale = s * Rand(0.9f, 1.15f),
                    rotation = Rand(0f, Mathf.PI * 2f),
                    color = Color.Lerp(Color.white, new Color(0.85f, 0.95f, 0.8f), Random01()),
                    lightmapColor = Color.white,
                });
            }
        }
        data.SetTreeInstances(trees.ToArray(), true);
        terrain.treeDistance = 180f;
        terrain.treeBillboardDistance = 120f;
        GetOrAddTerrainCollider();
        Debug.Log($"World Dresser: planted {trees.Count} scenery trees.");
    }

    // Wraps each model in a prefab with an LODGroup + trunk collider so it works as a terrain tree.
    private List<GameObject> TreePrefabs(string prefixes)
    {
        var result = new List<GameObject>();
        string folder = generatedFolder + "/TreePrefabs";
        EnsureFolder(folder);
        foreach (var model in Models(prefixes))
        {
            string path = $"{folder}/{model.name}_Tree.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) { result.Add(existing); continue; }

            var root = new GameObject(model.name + "_Tree");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            inst.transform.SetParent(root.transform, false);
            var renderers = root.GetComponentsInChildren<Renderer>();
            var lod = root.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.015f, renderers) });
            lod.RecalculateBounds();
            Bounds b = WorldBounds(root);
            var col = root.AddComponent<CapsuleCollider>();
            col.radius = Mathf.Clamp(b.size.x * 0.06f, 0.15f, 0.6f);
            col.height = b.size.y * 0.6f;
            col.center = new Vector3(0f, col.height * 0.5f, 0f);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            DestroyImmediate(root);
            result.Add(prefab);
        }
        return result;
    }

    // ================================================== 3. choppable trees
    private void PlaceChoppableTrees()
    {
        var broad = Models(broadleafPrefixes);
        var pine = Models(pinePrefixes);
        var dead = Models(deadPrefixes);
        Transform parent = Group("ChoppableTrees");
        Vector3 size = terrain.terrainData.size;
        const float cell = 4f;
        int count = 0;
        for (float z = cell * 0.5f; z < size.z; z += cell)
        {
            for (float x = cell * 0.5f; x < size.x; x += cell)
            {
                float px = x + Rand(-1.5f, 1.5f), pz = z + Rand(-1.5f, 1.5f);
                float u = px / size.x, v = pz / size.z;
                Color g = maskGround.GetPixelBilinear(u, v);
                Color e = maskExtra.GetPixelBilinear(u, v);
                Color zn = maskZones.GetPixelBilinear(u, v);
                float hN = terrain.terrainData.GetInterpolatedHeight(u, v) / size.y;
                // Open woodland only: inside the map, not dense, not on paths/clearings/river.
                if (e.g < 0.5f || e.r > 0.3f || g.g > 0.3f || hN > 0.34f) continue;
                if (terrain.terrainData.GetSteepness(u, v) > 30f) continue;
                if (Random01() > openTreeChance) continue;

                var pool = zn.b > 0.5f ? Pick((dead, 0.6f), (pine, 0.4f)) : Pick((broad, 0.6f), (pine, 0.4f));
                if (pool.Count == 0) continue;
                GameObject tree = Spawn(pool, parent, px, pz, Rand(0.85f, 1.25f));
                AddTrunkCollider(tree);
                MakeHarvestable(tree, "Wood", 2, 4, 90f);
                count++;
            }
        }
        Debug.Log($"World Dresser: placed {count} choppable trees.");
    }

    private static void AddTrunkCollider(GameObject tree)
    {
        Bounds b = WorldBounds(tree);
        var col = tree.AddComponent<CapsuleCollider>();
        float sx = Mathf.Max(0.01f, tree.transform.lossyScale.x), sy = Mathf.Max(0.01f, tree.transform.lossyScale.y);
        col.radius = 0.35f / sx;
        col.height = b.size.y * 0.6f / sy;
        col.center = new Vector3(0f, col.height * 0.5f, 0f);
    }

    // ============================================================ 4. grass
    private void PlaceGrass()
    {
        TerrainData data = terrain.terrainData;
        Undo.RegisterCompleteObjectUndo(data, "Grass");
        data.SetDetailResolution(512, 16);
        data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);

        var protos = new List<DetailPrototype>();
        foreach (var m in Models(grassPrefixes).Where(m => m.GetComponent<MeshFilter>() != null).Take(4))
        {
            protos.Add(new DetailPrototype
            {
                prototype = m, usePrototypeMesh = true, renderMode = DetailRenderMode.VertexLit,
                useInstancing = false, healthyColor = Color.white, dryColor = new Color(0.85f, 0.9f, 0.7f),
                minWidth = 0.8f * modelScale, maxWidth = 1.3f * modelScale,
                minHeight = 0.7f * modelScale, maxHeight = 1.2f * modelScale, noiseSpread = 0.3f,
            });
        }
        if (protos.Count == 0)
        {
            Texture2D grassTex = FindTexture(textureFolder, "Detail_Grass");
            if (grassTex == null) { Debug.LogError("World Dresser: no grass meshes or Detail_Grass.png."); return; }
            SetTextureImport(grassTex, false, true, false);
            protos.Add(new DetailPrototype
            {
                prototypeTexture = grassTex, renderMode = DetailRenderMode.GrassBillboard, usePrototypeMesh = false,
                healthyColor = new Color(0.55f, 0.85f, 0.4f), dryColor = new Color(0.75f, 0.8f, 0.4f),
                minWidth = 0.5f, maxWidth = 0.9f, minHeight = 0.35f, maxHeight = 0.7f, noiseSpread = 0.4f,
            });
        }
        data.detailPrototypes = protos.ToArray();

        int res = data.detailResolution;
        var layers = new int[protos.Count][,];
        for (int i = 0; i < protos.Count; i++) layers[i] = new int[res, res];
        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float u = x / (float)(res - 1), v = y / (float)(res - 1);
                Color g = maskGround.GetPixelBilinear(u, v);
                Color e = maskExtra.GetPixelBilinear(u, v);
                float hN = data.GetInterpolatedHeight(u, v) / data.size.y;
                if (e.g < 0.5f || g.r > 0.2f || g.b > 0.05f || hN > 0.34f || data.GetSteepness(u, v) > 30f) continue;
                float clump = Mathf.PerlinNoise(u * 40f + seed % 1000, v * 40f);
                float amount = grassAmount * 0.4f * Smooth(0.35f, 0.65f, clump) * (1f - 0.6f * g.g);
                if (Random01() < amount) layers[rng.Next(protos.Count)][y, x] = 1;
            }
        }
        for (int i = 0; i < protos.Count; i++) data.SetDetailLayer(0, 0, i, layers[i]);
        terrain.detailObjectDistance = 55f;
    }

    // ============================================================ 5. props
    private delegate float Rule(Color ground, Color extra, Color zones, float steep, float hN);

    private void PlaceProps()
    {
        Transform rocks = Group("Rocks");
        Transform plants = Group("Plants");

        Scatter(Models(rockPrefixes), rocks, (int)(160 * propAmount), 0.9f, 2.4f, true, "Stone",
            (g, e, z, steep, hN) => e.r < 0.4f && steep < 38f ? (hN > 0.3f ? 0.7f : 0.15f + 0.3f * z.g) : 0f);
        Scatter(Models(pebblePrefixes), rocks, (int)(160 * propAmount), 0.6f, 1.4f, false, null,
            (g, e, z, steep, hN) => e.g > 0.5f && g.r < 0.4f && steep < 30f ? Mathf.Max(e.r * 0.5f, 0.05f) : 0f);
        Scatter(Models(bushPrefixes), plants, (int)(220 * propAmount), 0.7f, 1.2f, false, null,
            (g, e, z, steep, hN) => e.r < 0.6f && g.b < 0.05f && g.r < 0.2f && steep < 30f && hN < 0.34f
                ? 0.1f + 0.5f * g.g : 0f);
        Scatter(Models(fernPrefixes), plants, (int)(260 * propAmount), 0.6f, 1.0f, false, null,
            (g, e, z, steep, hN) => e.r < 0.3f && hN < 0.34f ? g.g * 0.9f : 0f);
        Scatter(Models(mushroomPrefixes), plants, (int)(100 * propAmount), 0.7f, 1.3f, false, null,
            (g, e, z, steep, hN) => e.r < 0.3f && hN < 0.34f ? Mathf.Max(g.g * 0.4f, z.b * 0.8f) : 0f);
        var flowers = Models(flowerPrefixes).Where(m => !m.name.ToLower().Contains("big")).ToList();
        Scatter(flowers, plants, (int)(320 * propAmount), 0.5f, 0.9f, false, null,
            (g, e, z, steep, hN) => e.g > 0.5f && g.r < 0.2f && g.b < 0.05f && hN < 0.34f && steep < 25f
                ? 0.1f + 0.7f * e.b * (1f - g.g) : 0f);
    }

    private void Scatter(List<GameObject> models, Transform parent, int target, float minS, float maxS,
        bool collider, string harvest, Rule rule)
    {
        if (models.Count == 0 || target <= 0) return;
        Vector3 size = terrain.terrainData.size;
        int placed = 0, attempts = 0;
        while (placed < target && attempts < target * 80)
        {
            attempts++;
            float u = Random01(), v = Random01();
            float steep = terrain.terrainData.GetSteepness(u, v);
            float hN = terrain.terrainData.GetInterpolatedHeight(u, v) / size.y;
            if (maskExtra.GetPixelBilinear(u, v).g < 0.5f && hN < 0.3f) continue;   // keep props inside the map
            float p = rule(maskGround.GetPixelBilinear(u, v), maskExtra.GetPixelBilinear(u, v),
                maskZones.GetPixelBilinear(u, v), steep, hN);
            if (Random01() > p) continue;
            GameObject go = Spawn(models, parent, u * size.x, v * size.z, Rand(minS, maxS));
            if (collider)
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) mf.gameObject.AddComponent<MeshCollider>();
            if (harvest != null) MakeHarvestable(go, harvest, 1, 3, 120f);
            placed++;
        }
    }

    // ========================================== 6. river, pond and bridge
    private void PlaceWater()
    {
        Transform parent = Group("Water");
        TerrainData data = terrain.terrainData;
        Vector3 origin = terrain.transform.position;
        Vector2[] pts = WorldLayoutData.River.Select(ToWorld2).ToArray();
        float half = WorldLayoutData.RiverHalfWidth * Scale + 1.8f;

        // Water height at each point: a little below the lower bank, never rising downstream.
        var ys = new float[pts.Length];
        for (int i = 0; i < pts.Length; i++)
        {
            Vector2 dir = (pts[Mathf.Min(i + 1, pts.Length - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
            Vector2 n = new Vector2(-dir.y, dir.x);
            float l = HeightAt(pts[i] + n * (half + 1.5f)), r = HeightAt(pts[i] - n * (half + 1.5f));
            float bed = HeightAt(pts[i]);
            ys[i] = Mathf.Max(bed + 1.0f, Mathf.Min(l, r) - 0.4f);
            if (i > 0) ys[i] = Mathf.Min(ys[i], ys[i - 1]);
        }

        var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
        float along = 0f;
        for (int i = 0; i < pts.Length; i++)
        {
            Vector2 dir = (pts[Mathf.Min(i + 1, pts.Length - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
            Vector2 n = new Vector2(-dir.y, dir.x);
            if (i > 0) along += Vector2.Distance(pts[i], pts[i - 1]);
            Vector2 a = pts[i] + n * half, b = pts[i] - n * half;
            verts.Add(new Vector3(a.x, ys[i], a.y)); verts.Add(new Vector3(b.x, ys[i], b.y));
            uvs.Add(new Vector2(0f, along / 8f)); uvs.Add(new Vector2(1f, along / 8f));
            if (i > 0)
            {
                int k = verts.Count - 4;
                tris.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 });
            }
        }
        var river = new GameObject("RiverWater");
        river.transform.SetParent(parent);
        river.transform.position = new Vector3(0f, origin.y, 0f);
        SaveMeshAndAttach(river, verts, uvs, tris, "RiverMesh", WaterMaterial());

        // Plunge pool under the waterfall.
        Vector3 pond = WorldLayoutData.Pond;
        Vector2 pc = ToWorld2(new Vector2(pond.x, pond.y));
        float pr = pond.z * Scale + 2f;
        int nearest = 0;
        for (int i = 1; i < pts.Length; i++)
            if (Vector2.Distance(pts[i], pc) < Vector2.Distance(pts[nearest], pc)) nearest = i;
        float py = ys[nearest];
        var pv = new List<Vector3> { new Vector3(pc.x, py, pc.y) }; var puv = new List<Vector2> { Vector2.one * 0.5f };
        var pt = new List<int>();
        for (int i = 0; i <= 32; i++)
        {
            float ang = i / 32f * Mathf.PI * 2f;
            pv.Add(new Vector3(pc.x + Mathf.Cos(ang) * pr, py, pc.y + Mathf.Sin(ang) * pr));
            puv.Add(new Vector2(0.5f + Mathf.Cos(ang) * 0.5f, 0.5f + Mathf.Sin(ang) * 0.5f));
            if (i > 0) pt.AddRange(new[] { 0, i + 1, i });
        }
        var pool = new GameObject("PlungePool");
        pool.transform.SetParent(parent);
        pool.transform.position = new Vector3(0f, origin.y, 0f);
        SaveMeshAndAttach(pool, pv, puv, pt, "PondMesh", WaterMaterial());

        // Bridge across the river, oriented from the layout data.
        Vector2 bp = ToWorld2(WorldLayoutData.BridgePos);
        float deckY = 0f;
        Vector2 across = new Vector2(Mathf.Sin(WorldLayoutData.BridgeYaw * Mathf.Deg2Rad),
            Mathf.Cos(WorldLayoutData.BridgeYaw * Mathf.Deg2Rad));
        deckY = Mathf.Max(HeightAt(bp + across * 11f), HeightAt(bp - across * 11f)) + 0.15f;
        var bridge = new GameObject("OldBridge");
        bridge.transform.SetParent(parent);
        bridge.transform.position = new Vector3(bp.x, origin.y + deckY, bp.y);
        bridge.transform.rotation = Quaternion.Euler(0f, WorldLayoutData.BridgeYaw, 0f);
        Material wood = SimpleMaterial("Wood_Bridge", new Color(0.45f, 0.3f, 0.18f));
        Box(bridge.transform, "Deck", Vector3.zero, new Vector3(3.4f, 0.25f, 24f), wood);
        Box(bridge.transform, "RailL", new Vector3(-1.6f, 0.65f, 0), new Vector3(0.15f, 0.15f, 24f), wood);
        Box(bridge.transform, "RailR", new Vector3(1.6f, 0.65f, 0), new Vector3(0.15f, 0.15f, 24f), wood);
        for (int i = -5; i <= 5; i++)
        {
            Box(bridge.transform, "PostL" + i, new Vector3(-1.6f, 0.3f, i * 2.3f), new Vector3(0.18f, 0.75f, 0.18f), wood);
            Box(bridge.transform, "PostR" + i, new Vector3(1.6f, 0.3f, i * 2.3f), new Vector3(0.18f, 0.75f, 0.18f), wood);
        }
    }

    private void SaveMeshAndAttach(GameObject go, List<Vector3> v, List<Vector2> uv, List<int> t, string name, Material mat)
    {
        var mesh = new Mesh { name = name };
        mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        EnsureFolder(generatedFolder);
        string path = $"{generatedFolder}/{name}.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
    }

    // ======================================================= 7. ore nodes
    private void PlaceOreNodes()
    {
        var rocks = Models(rockPrefixes);
        if (rocks.Count == 0) return;
        Transform parent = Group("OreNodes");
        Material metal = SimpleMaterial("Ore_Metal", new Color(0.55f, 0.6f, 0.68f));
        metal.SetFloat("_Metallic", 0.8f); metal.SetFloat("_Glossiness", 0.6f);
        Material diamond = SimpleMaterial("Ore_Diamond", new Color(0.45f, 0.9f, 1f));
        diamond.EnableKeyword("_EMISSION");
        diamond.SetColor("_EmissionColor", new Color(0.2f, 0.7f, 0.9f) * 1.5f);
        diamond.SetFloat("_Glossiness", 0.9f);

        foreach (var ore in WorldLayoutData.Ores)
        {
            for (int i = 0; i < 2; i++)
            {
                Vector2 p = ToWorld2(ore.pos) + new Vector2(Rand(-2.5f, 2.5f), Rand(-2.5f, 2.5f));
                GameObject rock = Spawn(rocks, parent, p.x - terrain.transform.position.x,
                    p.y - terrain.transform.position.z, Rand(0.9f, 1.3f));
                rock.name = $"{ore.name}_{i + 1}";
                foreach (var mf in rock.GetComponentsInChildren<MeshFilter>()) mf.gameObject.AddComponent<MeshCollider>();
                Bounds b = WorldBounds(rock);
                for (int c = 0; c < 4; c++)
                {
                    var chunk = GameObject.CreatePrimitive(ore.diamond ? PrimitiveType.Cube : PrimitiveType.Sphere);
                    DestroyImmediate(chunk.GetComponent<Collider>());
                    chunk.name = ore.diamond ? "Crystal" : "Ore";
                    chunk.transform.SetParent(rock.transform, true);
                    chunk.transform.position = b.center + new Vector3(Rand(-0.4f, 0.4f) * b.extents.x,
                        Rand(0.2f, 0.7f) * b.extents.y, Rand(-0.4f, 0.4f) * b.extents.z);
                    chunk.transform.rotation = Quaternion.Euler(Rand(0f, 45f), Rand(0f, 360f), Rand(0f, 45f));
                    float sz = Rand(0.25f, 0.45f);
                    chunk.transform.localScale = new Vector3(sz, ore.diamond ? sz * 2.2f : sz, sz) /
                                                 Mathf.Max(0.01f, rock.transform.lossyScale.x);
                    chunk.GetComponent<MeshRenderer>().sharedMaterial = ore.diamond ? diamond : metal;
                }
                MakeHarvestable(rock, ore.diamond ? "Diamond" : "Metal", 1, ore.diamond ? 6 : 4, 120f);
            }
        }
    }

    // ======================================================== 8. signposts
    private void PlaceSignposts()
    {
        Transform parent = Group("Signposts");
        Material post = SimpleMaterial("Wood_SignPost", new Color(0.35f, 0.24f, 0.15f));
        Material board = SimpleMaterial("Wood_SignBoard", new Color(0.72f, 0.56f, 0.36f));
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        foreach (var s in WorldLayoutData.Signs)
        {
            Vector2 p2 = ToWorld2(s.pos);
            var sign = new GameObject(s.name);
            sign.transform.SetParent(parent);
            sign.transform.position = new Vector3(p2.x, terrain.transform.position.y + HeightAt(p2), p2.y);
            Box(sign.transform, "Post", new Vector3(0, 1.2f, 0), new Vector3(0.15f, 2.4f, 0.15f), post);
            for (int i = 0; i < s.lines.Length; i++)
            {
                float y = 2.1f - i * 0.45f;
                Box(sign.transform, "Board" + i, new Vector3(0, y, -0.1f), new Vector3(2.1f, 0.35f, 0.06f), board);
                var t = new GameObject("Text" + i);
                t.transform.SetParent(sign.transform, false);
                t.transform.localPosition = new Vector3(0, y, -0.14f);
                var tm = t.AddComponent<TextMesh>();
                tm.text = s.lines[i]; tm.font = font; tm.fontSize = 48; tm.characterSize = 0.035f;
                tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
                tm.color = new Color(0.2f, 0.12f, 0.05f);
                t.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            }
        }
    }

    // =================================================== 9. boundary walls
    private void PlaceBoundary()
    {
        Transform parent = Group("BoundaryWalls");
        Vector2[] b = WorldLayoutData.Boundary.Select(ToWorld2).ToArray();
        for (int i = 0; i < b.Length; i++)
        {
            Vector2 a = b[i], c = b[(i + 1) % b.Length];
            Vector2 mid = (a + c) * 0.5f;
            float len = Vector2.Distance(a, c);
            if (len < 0.1f) continue;
            var wall = new GameObject("Wall_" + i);
            wall.transform.SetParent(parent);
            wall.transform.position = new Vector3(mid.x, terrain.transform.position.y + HeightAt(mid) + 5f, mid.y);
            wall.transform.rotation = Quaternion.LookRotation(new Vector3(c.x - a.x, 0f, c.y - a.y));
            var box = wall.AddComponent<BoxCollider>();
            box.size = new Vector3(1f, 14f, len + 1f);
        }
    }

    // =================================================== 10. atmosphere
    private void SetupAtmosphere()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.66f, 0.78f, 0.82f);
        RenderSettings.fogDensity = fogDensity;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.6f, 0.72f, 0.85f);
        RenderSettings.ambientEquatorColor = new Color(0.45f, 0.55f, 0.45f);
        RenderSettings.ambientGroundColor = new Color(0.22f, 0.25f, 0.2f);
        Light sun = FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional);
        if (sun == null)
        {
            var go = new GameObject("Sun");
            Undo.RegisterCreatedObjectUndo(go, "Sun");
            sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
        }
        Undo.RecordObject(sun, "Sun");
        sun.color = new Color(1f, 0.93f, 0.8f);
        sun.intensity = 1.15f;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
    }

    // ============================================================ clear
    private void ClearAll()
    {
        GameObject root = GameObject.Find(RootName);
        if (root != null) Undo.DestroyObjectImmediate(root);
        TerrainData data = terrain.terrainData;
        Undo.RegisterCompleteObjectUndo(data, "Clear");
        data.SetTreeInstances(new TreeInstance[0], true);
        data.detailPrototypes = new DetailPrototype[0];
    }

    // ========================================================== helpers
    private float Scale => terrain.terrainData.size.x / WorldLayoutData.MapSize;

    private Vector2 ToWorld2(Vector2 plan)
    {
        Vector3 o = terrain.transform.position;
        Vector3 s = terrain.terrainData.size;
        return new Vector2(o.x + plan.x * s.x / WorldLayoutData.MapSize, o.z + plan.y * s.z / WorldLayoutData.MapSize);
    }

    private float HeightAt(Vector2 world) =>
        terrain.SampleHeight(new Vector3(world.x, 0f, world.y));

    private TerrainCollider GetOrAddTerrainCollider()
    {
        var c = terrain.GetComponent<TerrainCollider>();
        if (c == null) { c = terrain.gameObject.AddComponent<TerrainCollider>(); c.terrainData = terrain.terrainData; }
        return c;
    }

    private void MakeHarvestable(GameObject go, string resource, int amount, int hits, float respawn)
    {
        if (!makeHarvestable) return;
        var h = go.AddComponent<HarvestableResource>();
        h.resourceName = resource; h.amountPerHarvest = amount; h.hitsToHarvest = hits; h.respawnSeconds = respawn;
    }

    private bool LoadMasks()
    {
        foreach (var n in new[] { "Mask_Ground", "Mask_Extra", "Mask_Zones" })
        {
            var t = FindTexture(maskFolder, n);
            if (t == null)
            {
                EditorUtility.DisplayDialog("World Dresser", $"{n}.png not found in {maskFolder}.", "OK");
                return false;
            }
            SetTextureImport(t, true, false, true);
        }
        maskGround = FindTexture(maskFolder, "Mask_Ground");
        maskExtra = FindTexture(maskFolder, "Mask_Extra");
        maskZones = FindTexture(maskFolder, "Mask_Zones");
        return true;
    }

    private static void SetTextureImport(Texture2D tex, bool readable, bool alpha, bool linear)
    {
        var imp = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex)) as TextureImporter;
        if (imp == null) return;
        bool changed = false;
        if (imp.isReadable != readable) { imp.isReadable = readable; changed = true; }
        if (imp.alphaIsTransparency != alpha) { imp.alphaIsTransparency = alpha; changed = true; }
        if (imp.sRGBTexture == linear) { imp.sRGBTexture = !linear; changed = true; }
        if (linear && imp.textureCompression != TextureImporterCompression.Uncompressed)
        { imp.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
        if (linear && imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
        if (alpha && imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; changed = true; }
        if (changed) imp.SaveAndReimport();
    }

    private static Texture2D FindTexture(string folder, string name)
    {
        if (!AssetDatabase.IsValidFolder(folder)) return null;
        foreach (string guid in AssetDatabase.FindAssets(name + " t:Texture2D", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == name) return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        return null;
    }

    private List<GameObject> Models(string prefixesCsv)
    {
        var prefixes = prefixesCsv.Split(',').Select(p => p.Trim()).Where(p => p.Length > 0).ToArray();
        var list = new List<GameObject>();
        if (!AssetDatabase.IsValidFolder(modelFolder) || prefixes.Length == 0) return list;
        foreach (string guid in AssetDatabase.FindAssets("t:GameObject", new[] { modelFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string file = Path.GetFileNameWithoutExtension(path);
            if (prefixes.Any(p => file.StartsWith(p, System.StringComparison.OrdinalIgnoreCase)))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go != null) list.Add(go);
            }
        }
        return list;
    }

    private float MeasureModelScale()
    {
        var trees = Models(broadleafPrefixes);
        if (trees.Count == 0) trees = Models(pinePrefixes);
        if (trees.Count == 0) return 1f;
        float total = 0f;
        foreach (var t in trees)
        {
            var tmp = (GameObject)PrefabUtility.InstantiatePrefab(t);
            total += WorldBounds(tmp).size.y;
            DestroyImmediate(tmp);
        }
        float avg = total / trees.Count;
        return avg > 0.01f ? targetTreeHeight / avg : 1f;
    }

    private GameObject Spawn(List<GameObject> models, Transform parent, float worldX, float worldZ, float scale)
    {
        GameObject model = models[rng.Next(models.Count)];
        var go = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
        Vector3 o = terrain.transform.position;
        Vector3 pos = new Vector3(o.x + worldX, 0f, o.z + worldZ);
        pos.y = terrain.SampleHeight(pos) + o.y - 0.05f;
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, Rand(0f, 360f), 0f);
        go.transform.localScale = Vector3.one * scale * modelScale;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        return go;
    }

    private Transform Group(string name)
    {
        GameObject root = GameObject.Find(RootName);
        if (root == null) { root = new GameObject(RootName); Undo.RegisterCreatedObjectUndo(root, "World dressing"); }
        Transform existing = root.transform.Find(name);
        if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);
        var g = new GameObject(name);
        g.transform.SetParent(root.transform);
        return g.transform;
    }

    private static GameObject Box(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
    {
        GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        b.name = name;
        b.transform.SetParent(parent, false);
        b.transform.localPosition = localPos;
        b.transform.localScale = scale;
        b.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return b;
    }

    private Material SimpleMaterial(string name, Color color)
    {
        string folder = generatedFolder + "/Materials";
        EnsureFolder(folder);
        string path = $"{folder}/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(mat, path); }
        mat.color = color;
        mat.SetFloat("_Glossiness", 0.1f);
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private Material WaterMaterial()
    {
        Material m = SimpleMaterial("Water_River", new Color(0.25f, 0.55f, 0.72f, 0.75f));
        m.SetFloat("_Mode", 3f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.DisableKeyword("_ALPHATEST_ON"); m.DisableKeyword("_ALPHABLEND_ON");
        m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = 3000;
        m.SetFloat("_Glossiness", 0.9f);
        EditorUtility.SetDirty(m);
        return m;
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }

    private static Bounds WorldBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    private List<GameObject> Pick(params (List<GameObject> list, float weight)[] options)
    {
        float total = options.Where(o => o.list.Count > 0).Sum(o => o.weight);
        if (total <= 0f) return new List<GameObject>();
        float roll = Random01() * total;
        foreach (var o in options)
        {
            if (o.list.Count == 0) continue;
            if ((roll -= o.weight) <= 0f) return o.list;
        }
        return options.First(o => o.list.Count > 0).list;
    }

    private float Random01() => (float)rng.NextDouble();
    private float Rand(float a, float b) => a + (b - a) * Random01();
    private static float Smooth(float e0, float e1, float x)
    {
        float t = Mathf.Clamp01((x - e0) / (e1 - e0));
        return t * t * (3f - 2f * t);
    }
}
#endif
