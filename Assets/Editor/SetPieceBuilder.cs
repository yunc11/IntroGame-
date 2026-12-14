#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

public static class SetPieceBuilder
{
    private const string RootName = "SetPieces";
    private const string MatFolder = "Assets/World/SetPieces";
    private const string NatureFolder = "Assets/ThirdParty/QuaterniusNature/FBX (Unity)";
    private const string MaskPath = "Assets/ThirdParty/WorldMasks/Mask_Ground.png";

    private static Terrain terrain;
    private static Texture2D pathMask;
    private static System.Random rng;
    private static Transform root;
    private static readonly List<Vector2> taken = new List<Vector2>();
    private static List<GameObject> rockModels;

    // Palette
    private static Material wood, darkWood, plaster, roof, roof2, stone, darkStone, mossM, canvas, canvas2, metal,
        ore, gold, darkness, ice, fire, lampGlow, web, bone, eggSac, water, hay, cloth, glass, tunnelStone;

    [MenuItem("Tools/Dimension Instability/Build Set Pieces")]
    public static void Build()
    {
        terrain = Terrain.activeTerrain;
        if (terrain == null) { EditorUtility.DisplayDialog("Set Pieces", "No terrain in the open scene.", "OK"); return; }
        pathMask = AssetDatabase.LoadAssetAtPath<Texture2D>(MaskPath);
        if (pathMask != null && !pathMask.isReadable)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(MaskPath);
            imp.isReadable = true; imp.SaveAndReimport();
        }
        rng = new System.Random(2024);
        taken.Clear();
        rockModels = LoadRocks();
        MakeMaterials();

        var old = GameObject.Find(RootName);
        if (old != null) Undo.DestroyObjectImmediate(old);
        root = new GameObject(RootName).transform;
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Build Set Pieces");

        try
        {
            Step("Settlement", 0.05f, BuildSettlement);
            Step("Spawn camp", 0.15f, BuildSpawnCamp);
            Step("Mining camp", 0.25f, BuildMiningCamp);
            Step("Mine gate", 0.35f, BuildMineGate);
            Step("Caves", 0.45f, BuildCaves);
            Step("Quarry", 0.55f, BuildQuarry);
            Step("Temple", 0.65f, BuildTemple);
            Step("Tomb", 0.72f, BuildTomb);
            Step("Shrine", 0.78f, BuildShrine);
            Step("Lookout", 0.84f, BuildLookout);
            Step("Spider webs", 0.92f, BuildWebs);
        }
        finally { EditorUtility.ClearProgressBar(); }

        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.GetComponentInParent<GateBarrier>() == null && t.GetComponent<ParticleSystem>() == null)
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
        Debug.Log("Set pieces built. Rebake the NavMesh, then Ctrl+S. Debug: G opens/closes the mine gate and tomb seal.");
    }

    private static void Step(string label, float progress, System.Action a)
    {
        EditorUtility.DisplayProgressBar("Set Pieces", label, progress);
        try { a(); }
        catch (System.Exception e) { Debug.LogError($"Set Pieces: {label} failed: {e}"); }
    }

    // ================================================================ settlement
    private static void BuildSettlement()
    {
        Vector2 c = M("Settlement");
        Vector2 core = M("Core1_Settlement");
        var group = Group("Settlement");
        Vector2 mid = NearestFree(c, 1.8f, 6f);
        Well(group, mid);
        taken.Add(mid);

        var huts = FindSlots(c, 9f, 15f, 5, 3.4f, 8.5f, new[] { core, mid }, 6f);
        for (int i = 0; i < huts.Count; i++)
            Hut(group, huts[i], (mid - huts[i]).normalized, i % 4);
        foreach (var p in FindSlots(c, 6f, 13f, 1, 2.2f, 5f, new[] { core, mid }, 4f)) Stall(group, p, (mid - p).normalized);
        foreach (var p in FindSlots(c, 5f, 16f, 6, 1.0f, 3.5f, new[] { core }, 3f)) Clutter(group, p);
        foreach (var p in FindSlots(c, 4f, 12f, 2, 0.5f, 8f, new[] { core }, 3f, allowNearPath: true)) LanternPost(group, p);
        Campfire(group, NearestFree(mid + (c - core).normalized * 4f, 1.6f, 5f), true);
    }

    private static void BuildSpawnCamp()
    {
        Vector2 s = M("Spawn");
        var group = Group("SpawnCamp");
        var spots = FindSlots(s, 6f, 10f, 2, 2.2f, 4f, new[] { s }, 5f);
        if (spots.Count > 0) Tent(group, spots[0], (s - spots[0]).normalized, canvas);
        Vector2 fire = NearestFree(s + (spots.Count > 0 ? (spots[0] - s) * 0.5f : Vector2.right * 4f), 1.6f, 4f);
        Campfire(group, fire, true);
        if (spots.Count > 1) Clutter(group, spots[1]);
    }

    // ================================================================ mining camp
    private static void BuildMiningCamp()
    {
        Vector2 c = M("MineCamp");
        var group = Group("MiningCamp");
        Vector2 fire = NearestFree(c, 1.8f, 6f);
        Campfire(group, fire, true);
        taken.Add(fire);
        foreach (var p in FindSlots(c, 5f, 9f, 3, 2.2f, 5f, new[] { fire }, 4f)) Tent(group, p, (fire - p).normalized, Pick(canvas, canvas2));
        foreach (var p in FindSlots(c, 5f, 11f, 1, 2.6f, 5f, new[] { fire }, 4f)) Wagon(group, p, Perp((fire - p).normalized));
        foreach (var p in FindSlots(c, 4f, 11f, 1, 1.4f, 4f, new[] { fire }, 3f)) PickRack(group, p, (fire - p).normalized);
        foreach (var p in FindSlots(c, 4f, 11f, 1, 1.6f, 4f, new[] { fire }, 3f)) LogPile(group, p, Perp((fire - p).normalized));
        foreach (var p in FindSlots(c, 3f, 11f, 5, 1.0f, 3f, new[] { fire }, 2.5f)) Clutter(group, p);
        foreach (var p in FindSlots(c, 3f, 9f, 2, 0.5f, 7f, new[] { fire }, 3f, allowNearPath: true)) LanternPost(group, p);
    }

    // ================================================================ mine gate
    private static void BuildMineGate()
    {
        Vector2 g = M("MineGate"), camp = M("MineCamp"), inner = M("Miners_A");
        Vector2 fwd = (inner - camp).normalized;                       // direction of travel into the mine
        var gate = Piece("MineGate", g, -fwd, 4f);                      // front (+Z) faces the camp
        float baseY = gate.position.y;

        // Timber frame
        for (int s = -1; s <= 1; s += 2)
        {
            Cube(gate, "Post", new Vector3(s * 3.3f, 3.2f, 0), new Vector3(0.7f, 7.6f, 0.7f), darkWood);
            Cube(gate, "Brace", new Vector3(s * 2.65f, 5.6f, 0.05f), new Vector3(0.3f, 2.2f, 0.3f), wood, new Vector3(0, 0, s * 45f));
            LampOn(gate, new Vector3(s * 3.3f, 5f, 0.55f));
        }
        Cube(gate, "Lintel", new Vector3(0, 6.9f, 0), new Vector3(8.2f, 0.8f, 0.9f), darkWood);
        Cube(gate, "Board", new Vector3(0, 7.9f, 0.1f), new Vector3(3.6f, 0.9f, 0.12f), wood, null, false);
        Label(gate, "OLD MINE", new Vector3(0, 7.9f, 0.18f), 180f, 3.2f, 0.7f, new Color(0.15f, 0.08f, 0.03f));

        // Palisade across the valley, stopping where the slope becomes a cliff.
        Vector2 side = new Vector2(gate.right.x, gate.right.z);
        for (int s = -1; s <= 1; s += 2)
        {
            for (float d = 3.9f; d < 26f; d += 0.52f)
            {
                Vector2 p = g + side * (s * d);
                float y = Ground(p);
                if (y > baseY + 9f) break;
                float h = 4.2f + Rand(-0.4f, 0.6f);
                var post = Cyl(root.Find("MineGate"), "Stake", Vector3.zero, new Vector3(0.48f, h * 0.5f, 0.48f), Pick(wood, darkWood));
                post.transform.position = new Vector3(p.x, y + h * 0.5f - 0.6f, p.y);
                var tip = Cube(gate, "Tip", Vector3.zero, new Vector3(0.34f, 0.34f, 0.34f), darkWood, new Vector3(45f, 0f, 35.26f), false);
                tip.transform.position = new Vector3(p.x, y + h - 0.6f, p.y);
                ClearArea(p, 0.8f);
            }
            // Cross beams so it reads as one wall.
            Vector2 a = g + side * (s * 4f), b = g + side * (s * 12f);
            foreach (float yy in new[] { 1.3f, 3.0f })
                Beam(root.Find("MineGate"), A3(a, yy), A3(b, yy), 0.18f, darkWood);
        }
        ClearArea(g, 6f);
    }

    // ================================================================ caves
    private static void BuildCaves()
    {
        Vector2 q = Vector2.Lerp(M("Miners_A"), M("Miners_C"), 0.5f);   // quarry middle
        foreach (var p in WorldLayoutData.Markers.Where(k => k.group == "MineFeatures"))
        {
            Vector2 c = ToWorld(p.pos);
            Vector2 face = (q - c).normalized;
            Vector2 at = c - face * 2.5f;                               // push back into the rock face
            bool crystal = p.name == "Cave_Crystal";
            var cave = Piece(p.name, at, face, 3.5f);
            // Frame
            for (int s = -1; s <= 1; s += 2)
                Cube(cave, "Post", new Vector3(s * 1.9f, 1.7f, 0), new Vector3(0.45f, 4.2f, 0.45f), darkWood);
            Cube(cave, "Lintel", new Vector3(0, 3.7f, 0), new Vector3(4.6f, 0.5f, 0.55f), darkWood);
            Cube(cave, "Brace", new Vector3(0, 3.7f, -1.4f), new Vector3(4.2f, 0.4f, 0.4f), wood, null, false);
            Tunnel(cave, -0.15f, 3.3f, 3.4f, 3.6f, true);
            // Rock surround hides the back of the box.
            for (int i = 0; i < 7; i++)
            {
                float a = Mathf.Lerp(-80f, 80f, i / 6f) * Mathf.Deg2Rad;
                Vector3 local = new Vector3(Mathf.Sin(a) * 3.9f, 1.7f + Mathf.Cos(a) * 3.6f, -1.6f + Rand(-0.4f, 0.3f));
                Rock(cave, local, Rand(2.6f, 3.6f));
            }
            Rock(cave, new Vector3(0, 4.5f, -3f), 4.5f);
            Rails(cave, new Vector3(0, 0.02f, 1.5f), 0f, 7f);
            LampOn(cave, new Vector3(1.9f, 2.6f, 0.4f));
            if (crystal)
            {
                for (int i = 0; i < 9; i++)
                {
                    float x = Rand(-2.4f, 2.4f), z = Rand(-1.5f, 1.5f);
                    if (Mathf.Abs(x) < 1.3f && z > -0.5f) x = Mathf.Sign(x + 0.01f) * Rand(1.4f, 2.6f);
                    var cr = Cube(cave, "IceCrystal", new Vector3(x, 0.5f, z), new Vector3(0.35f, Rand(1f, 2.2f), 0.35f), ice,
                        new Vector3(Rand(-25f, 25f), Rand(0f, 90f), Rand(-25f, 25f)), false);
                    cr.transform.localPosition += Vector3.up * cr.transform.localScale.y * 0.3f;
                }
                PointLight(cave, new Vector3(0, 1.5f, 0.5f), new Color(0.55f, 0.85f, 1f), 9f, 2.2f, false);
            }
        }
    }

    // ================================================================ quarry
    private static void BuildQuarry()
    {
        var group = Group("Quarry");
        Vector2 gate = M("MineGate"), cave = M("Cave_Crystal");
        Vector2 dir = (cave - gate).normalized, side = Perp(dir);
        float len = Vector2.Distance(gate, cave);
        int n = 0;
        for (float d = 10f; d < len - 6f; d += 13f, n++)
        {
            Vector2 p = gate + dir * d + side * ((n % 2 == 0 ? 1f : -1f) * 6.5f);
            if (OnPath(p, 0.5f)) p += side * ((n % 2 == 0 ? 1f : -1f) * 2f);
            LanternPost(group, p);
        }
        foreach (var name in new[] { "Metal_1", "Metal_2", "Metal_3", "Metal_4" })
        {
            Vector2 m = M(name);
            var spot = FindSlots(m, 3.5f, 6f, 1, 1.4f, 3f, new[] { m }, 2.5f, allowNearPath: true);
            if (spot.Count == 0) continue;
            var t = Piece("CartAt_" + name, spot[0], (m - spot[0]).normalized, 2f);
            Rails(t, new Vector3(0, 0.02f, 0), 0f, 6f);
            MineCart(t, new Vector3(0, 0, 0.8f), 0f);
            Clutter(group, spot[0] + Perp((m - spot[0]).normalized) * 2.2f);
        }
        foreach (var p in FindSlots(Vector2.Lerp(gate, cave, 0.45f), 6f, 18f, 4, 1.0f, 5f, new Vector2[0], 3f)) Clutter(group, p);
    }

    // ================================================================ temple ruins
    private static void BuildTemple()
    {
        Vector2 c = M("Temple"), front = M("IceCrossing");
        var t = Piece("TempleRuins", c, (front - c).normalized, 8f);
        Foundation(t, new Vector3(13f, 0.8f, 13f), 0f, stone);
        for (int k = 0; k < 2; k++)                                    // front steps, 0.27 m rise
        {
            float top = 0.27f * (k + 1);
            Cube(t, "Step" + k, new Vector3(0, (top - 0.5f) * 0.5f, 7.75f - k * 0.75f), new Vector3(5f, top + 0.5f, 0.75f), stone);
        }
        for (int i = 0; i < 6; i++)                                     // floor tiles, some cracked
            Cube(t, "Tile" + i, new Vector3(Rand(-5f, 5f), 0.82f, Rand(-5f, 5f)), new Vector3(Rand(1f, 2f), 0.06f, Rand(1f, 2f)), darkStone, new Vector3(0, Rand(0f, 90f), 0), false);

        for (int i = 0; i < 12; i++)                                    // ring of columns
        {
            float a = i / 12f * Mathf.PI * 2f;
            Vector3 p = new Vector3(Mathf.Cos(a) * 5.2f, 0.8f, Mathf.Sin(a) * 5.2f);
            if (p.z > 4.2f && Mathf.Abs(p.x) < 2.8f) continue;          // leave the entrance open
            bool whole = i % 4 == 1;
            float h = whole ? 4.6f : Rand(0.8f, 3.2f);
            Column(t, p, h, whole);
            if (!whole && rng.NextDouble() < 0.5)                       // fallen piece next to the stump
            {
                Vector3 fp = p * 0.8f + new Vector3(Rand(-1f, 1f), 0.8f + 0.42f, Rand(-1f, 1f));
                fp.y = 0.8f + 0.42f;
                var piece = Cyl(t, "Fallen", fp, new Vector3(0.85f, Rand(0.6f, 1.1f), 0.85f), stone);
                piece.transform.localRotation = Quaternion.Euler(90f, Rand(0f, 180f), 0f);
            }
        }
        // A lintel still resting on two neighbouring whole columns is too regular; add one tilted slab instead.
        Cube(t, "FallenLintel", new Vector3(-3.5f, 1.4f, -4.2f), new Vector3(3.8f, 0.6f, 0.9f), stone, new Vector3(0, 30f, 14f));
        // Back wall remains
        for (int i = -2; i <= 2; i++)
        {
            float h = Mathf.Max(0.8f, 3.4f - Mathf.Abs(i) * 0.9f + Rand(-0.5f, 0.5f));
            Cube(t, "Wall", new Vector3(i * 1.6f, 0.8f + h * 0.5f, -6.0f), new Vector3(1.55f, h, 0.8f), stone);
        }
        // Altar for the Sun Relic
        Cube(t, "AltarBase", new Vector3(0, 1.3f, -1f), new Vector3(2.2f, 1f, 1.4f), darkStone);
        Cube(t, "AltarTop", new Vector3(0, 1.9f, -1f), new Vector3(2.6f, 0.22f, 1.8f), stone);
        var sun = Cyl(t, "SunEmblem", new Vector3(0, 1.3f, -0.29f), new Vector3(0.9f, 0.02f, 0.9f), gold, false);
        sun.transform.localRotation = Quaternion.Euler(90f, 0, 0);
        for (int i = 0; i < 8; i++)
        {
            var ray = Cube(t, "SunRay", Vector3.zero, new Vector3(0.12f, 0.36f, 0.04f), gold, null, false);
            float a = i * 45f;
            ray.transform.localPosition = new Vector3(0, 1.3f, -0.28f) + Quaternion.Euler(0, 0, a) * new Vector3(0, 0.62f, 0);
            ray.transform.localRotation = Quaternion.Euler(0, 0, a);
        }
        var marker = new GameObject("SunRelicSpot");                    // for the objectives stage
        marker.transform.SetParent(t, false); marker.transform.localPosition = new Vector3(0, 2.1f, -1f);
        Overgrow(t, 7f, 26);
        ClearArea(c, 10f);
    }

    private static void Column(Transform parent, Vector3 p, float h, bool whole)
    {
        Cube(parent, "ColBase", p + new Vector3(0, 0.2f, 0), new Vector3(1.2f, 0.4f, 1.2f), darkStone);
        var col = Cyl(parent, "Column", p + new Vector3(0, 0.4f + h * 0.5f, 0), new Vector3(0.85f, h * 0.5f, 0.85f), stone);
        if (whole) Cube(parent, "Capital", p + new Vector3(0, 0.4f + h + 0.2f, 0), new Vector3(1.3f, 0.4f, 1.3f), darkStone);
        else
        {
            var top = Cube(parent, "Broken", p + new Vector3(0, 0.4f + h, 0), new Vector3(0.7f, 0.35f, 0.7f), stone,
                new Vector3(Rand(-25f, 25f), Rand(0f, 90f), Rand(-25f, 25f)), false);
        }
        if (rng.NextDouble() < 0.6)                                    // vines hanging down
            Cube(parent, "Vine", p + new Vector3(0.43f, 0.4f + h * 0.55f, 0), new Vector3(0.06f, h * 0.7f, 0.25f), mossM, null, false);
    }

    // ================================================================ tomb
    private static void BuildTomb()
    {
        Vector2 c = M("Tomb"), temple = M("Temple");
        var t = Piece("SealedTomb", c, (temple - c).normalized, 5f);
        // Earth mound with the doorway set into its front
        Sph(t, "Mound", new Vector3(0, 0.2f, -4.6f), new Vector3(9f, 5.2f, 8f), mossM);
        for (int s = -1; s <= 1; s += 2)
            Cube(t, "Pillar", new Vector3(s * 1.7f, 1.6f, 0), new Vector3(0.8f, 3.4f, 0.8f), stone);
        Cube(t, "Lintel", new Vector3(0, 3.5f, 0), new Vector3(4.6f, 0.7f, 1f), stone);
        Cube(t, "Pediment", new Vector3(0, 4.9f, -0.1f), new Vector3(2.4f, 2.4f, 0.8f), stone, new Vector3(0, 0, 45f), false);
        Tunnel(t, -0.4f, 2.5f, 3.0f, 2.6f, false);
        for (int i = 0; i < 4; i++)                                     // flagstones up to the door
            Cube(t, "Flagstone", new Vector3(Rand(-0.3f, 0.3f), 0.03f, 1.0f + i * 0.9f), new Vector3(Rand(1.2f, 1.8f), 0.12f, 0.75f),
                darkStone, new Vector3(0, Rand(-10f, 10f), 0), false);

        var seal = new GameObject("TombSeal").transform;               // sinks when the tomb is opened
        seal.SetParent(t, false);
        Cube(seal, "Slab", new Vector3(0, 1.5f, -0.15f), new Vector3(2.7f, 3f, 0.35f), darkStone, null, false);
        var sun = Cyl(seal, "SealEmblem", new Vector3(0, 1.8f, 0.04f), new Vector3(1.1f, 0.02f, 1.1f), gold, false);
        sun.transform.localRotation = Quaternion.Euler(90f, 0, 0);
        var box = seal.gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(0, 1.5f, -0.15f); box.size = new Vector3(2.7f, 3f, 0.4f);
        var gb = seal.gameObject.AddComponent<GateBarrier>();
        gb.gateId = "TombSeal"; gb.openDepth = 3.2f;
        seal.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        var so = seal.gameObject.AddComponent<NavMeshObstacle>();
        so.carving = true; so.shape = NavMeshObstacleShape.Box; so.center = box.center; so.size = box.size;
        for (int s = -1; s <= 1; s += 2) Brazier(t, new Vector3(s * 3f, 0, 1.2f));
        Overgrow(t, 4.5f, 10);
        ClearArea(c, 7f);
    }

    // ================================================================ shrine
    private static void BuildShrine()
    {
        Vector2 s = M("Shrine"), core = M("Core2_Shrine");
        Vector2 c = s + (s - core).normalized * 2.5f;
        var t = Piece("ForestShrine", c, (core - c).normalized, 3f);
        Foundation(t, new Vector3(4.6f, 0.45f, 4.6f), 0f, stone);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Cyl(t, "Pillar", new Vector3(x * 1.7f, 1.7f, z * 1.7f), new Vector3(0.4f, 1.25f, 0.4f), stone);
        Cube(t, "Roof", new Vector3(0, 3.1f, 0), new Vector3(4.6f, 0.35f, 4.6f), darkStone);
        Cube(t, "RoofTop", new Vector3(0, 3.5f, 0), new Vector3(3f, 0.5f, 3f), darkStone, new Vector3(0, 45f, 0));
        Cube(t, "Plinth", new Vector3(0, 0.85f, -0.6f), new Vector3(1f, 0.8f, 1f), darkStone);
        var orb = Sph(t, "SpiritOrb", new Vector3(0, 1.55f, -0.6f), Vector3.one * 0.45f, lampGlow, false);
        PointLight(t, new Vector3(0, 1.6f, -0.6f), new Color(0.6f, 1f, 0.75f), 6f, 1.3f, true);
        for (int sd = -1; sd <= 1; sd += 2) StoneLantern(t, new Vector3(sd * 2.8f, 0, 2.6f));
        Overgrow(t, 2.6f, 8);
        ClearArea(c, 4f);
    }

    // ================================================================ lookout
    private static void BuildLookout()
    {
        Vector2 c = M("Lookout");
        var t = Piece("LookoutTower", c, Vector2.down, 3f);
        const float H = 6.5f;
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                var leg = Cube(t, "Leg", new Vector3(x * 1.5f, H * 0.5f - 0.5f, z * 1.5f), new Vector3(0.35f, H + 1f, 0.35f), darkWood);
                Beam(t, t.TransformPoint(new Vector3(x * 1.5f, 0.6f, z * 1.5f)), t.TransformPoint(new Vector3(-x * 1.5f, H * 0.55f, z * 1.5f)), 0.15f, wood, true);
            }
        Cube(t, "Deck", new Vector3(0, H, 0), new Vector3(3.8f, 0.25f, 3.8f), wood);
        for (int i = 0; i < 4; i++)
        {
            var rail = Cube(t, "Rail", Vector3.zero, new Vector3(3.8f, 0.12f, 0.12f), darkWood, null, false);
            rail.transform.localRotation = Quaternion.Euler(0, i * 90f, 0);
            rail.transform.localPosition = Quaternion.Euler(0, i * 90f, 0) * new Vector3(0, H + 1f, 1.85f);
        }
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Cube(t, "RoofPost", new Vector3(x * 1.75f, H + 1.3f, z * 1.75f), new Vector3(0.15f, 2.4f, 0.15f), darkWood, null, false);
        for (int i = 0; i < 4; i++)                                     // hip roof from four tilted panels
        {
            var panel = Cube(t, "Roof", Vector3.zero, new Vector3(4.2f, 0.12f, 2.4f), roof, null, false);
            panel.transform.localRotation = Quaternion.Euler(0, i * 90f, 0) * Quaternion.Euler(30f, 0, 0);
            panel.transform.localPosition = Quaternion.Euler(0, i * 90f, 0) * new Vector3(0, H + 2.9f, 1.0f);
        }
        // Ladder
        for (float y = 0.4f; y < H; y += 0.45f)
            Cube(t, "Rung", new Vector3(0, y, 2.05f), new Vector3(0.8f, 0.07f, 0.07f), wood, null, false);
        for (int s = -1; s <= 1; s += 2)
            Cube(t, "LadderSide", new Vector3(s * 0.42f, H * 0.5f, 2.05f), new Vector3(0.08f, H, 0.08f), darkWood, null, false);
        ClearArea(c, 4f);
    }

    // ================================================================ spider webs
    private static void BuildWebs()
    {
        var group = Group("SpiderWebs");
        foreach (var m in WorldLayoutData.Markers.Where(k => k.group == "EnemySpawns" && k.name.StartsWith("Spiders")))
        {
            Vector2 c = ToWorld(m.pos);
            bool nest = m.name == "Spiders_A";
            int webs = nest ? 7 : 3;
            foreach (var p in FindSlots(c, 3f, nest ? 12f : 8f, webs, 1.2f, 3.5f, new[] { M("Core3_SpiderNest") }, 2f, allowNearPath: true))
                Web(group, p, Rand(2.2f, nest ? 4.5f : 3.2f));
            foreach (var p in FindSlots(c, 2f, nest ? 10f : 7f, nest ? 6 : 2, 0.8f, 2.5f, new[] { M("Core3_SpiderNest") }, 2f, allowNearPath: true))
                EggCluster(group, p);
            if (nest)
                foreach (var p in FindSlots(c, 4f, 12f, 4, 0.8f, 3f, new[] { M("Core3_SpiderNest") }, 2f, allowNearPath: true))
                    Cocoon(group, p);
        }
    }

    // ============================================================ building blocks
    private static void Hut(Transform parent, Vector2 p, Vector2 face, int variant)
    {
        var t = Piece("Hut", p, face, 3.6f, parent);
        float w = 4.2f, d = 5f, wallH = 2.6f, baseY = 0.3f, top = baseY + wallH;
        Foundation(t, new Vector3(w + 0.4f, 0.3f, d + 0.4f), 0f, darkStone);
        Cube(t, "Walls", new Vector3(0, baseY + wallH * 0.5f, 0), new Vector3(w, wallH, d), plaster);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Cube(t, "Corner", new Vector3(x * w * 0.5f, baseY + wallH * 0.5f, z * d * 0.5f), new Vector3(0.28f, wallH, 0.28f), darkWood, null, false);
        foreach (float y in new[] { baseY + 1.2f, top - 0.1f })
        {
            Cube(t, "BandF", new Vector3(0, y, d * 0.5f + 0.02f), new Vector3(w, 0.18f, 0.08f), darkWood, null, false);
            Cube(t, "BandB", new Vector3(0, y, -d * 0.5f - 0.02f), new Vector3(w, 0.18f, 0.08f), darkWood, null, false);
            Cube(t, "BandL", new Vector3(-w * 0.5f - 0.02f, y, 0), new Vector3(0.08f, 0.18f, d), darkWood, null, false);
            Cube(t, "BandR", new Vector3(w * 0.5f + 0.02f, y, 0), new Vector3(0.08f, 0.18f, d), darkWood, null, false);
        }
        Cube(t, "Door", new Vector3(0, baseY + 0.95f, d * 0.5f + 0.04f), new Vector3(1.05f, 1.9f, 0.08f), darkWood, null, false);
        Cube(t, "DoorStep", new Vector3(0, 0.12f, d * 0.5f + 0.45f), new Vector3(1.4f, 0.25f, 0.6f), darkStone, null, false);
        for (int s = -1; s <= 1; s += 2)
        {
            Cube(t, "Window", new Vector3(s * (w * 0.5f + 0.04f), baseY + 1.6f, 0), new Vector3(0.08f, 0.6f, 0.75f), glass, null, false);
            Cube(t, "Shutter", new Vector3(s * (w * 0.5f + 0.08f), baseY + 1.6f, 0.6f), new Vector3(0.05f, 0.65f, 0.38f), wood, new Vector3(0, s * 20f, 0), false);
        }
        // Gable roof along Z
        float pitch = 35f, half = w * 0.5f + 0.45f, slant = half / Mathf.Cos(pitch * Mathf.Deg2Rad);
        float rise = Mathf.Tan(pitch * Mathf.Deg2Rad) * half;
        var gable = new GameObject("Gable").transform;
        gable.SetParent(t, false);
        gable.localPosition = new Vector3(0, top, 0);
        gable.localScale = new Vector3(1f, rise / (w * 0.5f), 1f);
        Cube(gable, "GableFill", Vector3.zero, new Vector3(w * 0.707f, w * 0.707f, d - 0.05f), plaster, new Vector3(0, 0, 45f), false);
        Material rm = variant % 2 == 0 ? roof : roof2;
        bool damaged = variant == 3;
        for (int s = -1; s <= 1; s += 2)
        {
            if (damaged && s == 1)
            {
                // Half-collapsed: a few loose planks instead of a full roof side.
                for (int i = 0; i < 3; i++)
                    Cube(t, "LoosePlank", new Vector3(s * half * 0.5f, top + rise * 0.5f + 0.1f, -d * 0.35f + i * 0.9f),
                        new Vector3(slant, 0.12f, 0.45f), wood, new Vector3(0, Rand(-6f, 6f), -s * pitch + Rand(-8f, 8f)), false);
                Rubble(t, new Vector3(w * 0.5f + 1.2f, 0, 0.8f), 5);
                continue;
            }
            Cube(t, "Roof", new Vector3(s * half * 0.5f, top + rise * 0.5f + 0.1f, 0), new Vector3(slant + 0.1f, 0.2f, d + 0.8f), rm,
                new Vector3(0, 0, -s * pitch));
        }
        Cube(t, "Ridge", new Vector3(0, top + rise + 0.15f, 0), new Vector3(0.25f, 0.25f, d + 0.9f), darkWood, null, false);
        if (variant == 1)
            Cube(t, "Chimney", new Vector3(-w * 0.25f, top + rise * 0.6f, -d * 0.3f), new Vector3(0.6f, rise * 1.4f + 0.6f, 0.6f), darkStone, null, false);
        if (variant != 3) LampOn(t, new Vector3(0.85f, baseY + 2.1f, d * 0.5f + 0.15f));
        ClearArea(p, 4.2f);
    }

    private static void Stall(Transform parent, Vector2 p, Vector2 face)
    {
        var t = Piece("MarketStall", p, face, 2f, parent);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Cube(t, "Post", new Vector3(x * 1.3f, 1.1f + (z < 0 ? 0.3f : 0f), z * 0.9f), new Vector3(0.14f, 2.2f + (z < 0 ? 0.6f : 0f), 0.14f), darkWood);
        Cube(t, "Counter", new Vector3(0, 0.85f, 0.7f), new Vector3(2.7f, 0.12f, 0.7f), wood);
        Cube(t, "CounterFront", new Vector3(0, 0.45f, 1.0f), new Vector3(2.7f, 0.8f, 0.08f), wood);
        Cube(t, "Awning", new Vector3(0, 2.35f, 0), new Vector3(2.9f, 0.06f, 2.3f), cloth, new Vector3(-12f, 0, 0), false);
        for (int i = 0; i < 4; i++)
            Sph(t, "Goods", new Vector3(-0.9f + i * 0.6f, 1.0f, 0.7f), Vector3.one * 0.25f, Pick(hay, ore, gold, wood), false);
        Barrel(t, new Vector3(1.7f, 0, -0.6f));
        ClearArea(p, 2.5f);
    }

    private static void Well(Transform parent, Vector2 p)
    {
        var t = Piece("Well", p, Vector2.up, 1.8f, parent);
        Cyl(t, "Ring", new Vector3(0, 0.45f, 0), new Vector3(1.9f, 0.45f, 1.9f), stone);
        Cyl(t, "Water", new Vector3(0, 0.82f, 0), new Vector3(1.55f, 0.02f, 1.55f), water, false);
        for (int s = -1; s <= 1; s += 2) Cube(t, "Post", new Vector3(s * 0.95f, 1.5f, 0), new Vector3(0.15f, 2.1f, 0.15f), darkWood);
        Cube(t, "Axle", new Vector3(0, 2.2f, 0), new Vector3(2.0f, 0.1f, 0.1f), wood, null, false);
        for (int s = -1; s <= 1; s += 2)
            Cube(t, "Roof", new Vector3(0, 2.75f, s * 0.45f), new Vector3(2.4f, 0.08f, 1.1f), roof, new Vector3(s * 35f, 0, 0), false);
        Cyl(t, "Bucket", new Vector3(0.3f, 1.45f, 0), new Vector3(0.3f, 0.17f, 0.3f), wood, false);
        ClearArea(p, 2.2f);
    }

    private static void Tent(Transform parent, Vector2 p, Vector2 face, Material mat)
    {
        var t = Piece("Tent", p, face, 2f, parent);
        float half = 1.25f, h = 1.8f, len = 3f;
        float pitch = Mathf.Atan2(h, half) * Mathf.Rad2Deg, slant = Mathf.Sqrt(half * half + h * h);
        for (int s = -1; s <= 1; s += 2)
            Cube(t, "Canvas", new Vector3(s * half * 0.5f, h * 0.5f, 0), new Vector3(slant, 0.06f, len), mat, new Vector3(0, 0, -s * pitch));
        var back = new GameObject("Back").transform;
        back.SetParent(t, false); back.localPosition = new Vector3(0, 0, -len * 0.5f + 0.03f);
        back.localScale = new Vector3(1f, h / half, 1f);
        Cube(back, "BackFill", Vector3.zero, new Vector3(half * 1.414f, half * 1.414f, 0.05f), mat, new Vector3(0, 0, 45f), false);
        Cube(t, "GroundSheet", new Vector3(0, 0.02f, 0), new Vector3(half * 1.8f, 0.04f, len - 0.1f), mat, null, false);
        Cube(t, "RidgePole", new Vector3(0, h, 0), new Vector3(0.08f, 0.08f, len + 0.4f), darkWood, null, false);
        Cube(t, "Bedroll", new Vector3(0, 0.08f, 0.2f), new Vector3(0.8f, 0.14f, 1.9f), cloth, null, false);
        ClearArea(p, 2.4f);
    }

    private static void Campfire(Transform parent, Vector2 p, bool seats)
    {
        var t = Piece("Campfire", p, Vector2.up, 1.2f, parent);
        for (int i = 0; i < 8; i++)
        {
            float a = i / 8f * Mathf.PI * 2f;
            Sph(t, "Stone", new Vector3(Mathf.Cos(a) * 0.75f, 0.08f, Mathf.Sin(a) * 0.75f), new Vector3(0.35f, 0.25f, 0.35f), darkStone, false);
        }
        for (int i = 0; i < 4; i++)
        {
            var log = Cyl(t, "Log", new Vector3(0, 0.25f, 0), new Vector3(0.16f, 0.45f, 0.16f), darkWood, false);
            log.transform.localRotation = Quaternion.Euler(60f, i * 90f + 20f, 0);
        }
        Fire(t, new Vector3(0, 0.25f, 0), 1f);
        if (!seats) return;
        for (int i = 0; i < 3; i++)
        {
            float a = (i * 120f + 30f) * Mathf.Deg2Rad;
            var seat = Cyl(t, "SeatLog", new Vector3(Mathf.Cos(a) * 2.1f, 0.22f, Mathf.Sin(a) * 2.1f), new Vector3(0.42f, 0.7f, 0.42f), wood);
            seat.transform.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 90f);
        }
        ClearArea(p, 3f);
    }

    private static void Fire(Transform t, Vector3 local, float size)
    {
        var go = new GameObject("Flames");
        go.transform.SetParent(t, false);
        go.transform.localPosition = local;
        go.transform.localRotation = Quaternion.Euler(-90f, 0, 0);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.35f * size, 0.7f * size);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.1f), new Color(1f, 0.85f, 0.3f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.rateOverTime = 28f * size;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 8f; sh.radius = 0.25f * size;
        var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.1f));
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.8f, 0.3f), 0), new GradientColorKey(new Color(0.9f, 0.25f, 0.05f), 1) },
            new[] { new GradientAlphaKey(0.9f, 0), new GradientAlphaKey(0f, 1) });
        col.color = g;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = fire;
        PointLight(t, local + Vector3.up * 0.6f, new Color(1f, 0.6f, 0.25f), 9f * size, 2f, true);
    }

    private static void LanternPost(Transform parent, Vector2 p)
    {
        var t = Piece("LanternPost", p, Vector2.up, 0.4f, parent);
        Cube(t, "Post", new Vector3(0, 1.2f, 0), new Vector3(0.16f, 2.6f, 0.16f), darkWood);
        Cube(t, "Arm", new Vector3(0.3f, 2.4f, 0), new Vector3(0.7f, 0.1f, 0.1f), darkWood, null, false);
        LampOn(t, new Vector3(0.55f, 2.1f, 0), true);
    }

    private static void LampOn(Transform t, Vector3 local, bool hanging = false)
    {
        Cube(t, "LampCap", local + Vector3.up * 0.2f, new Vector3(0.28f, 0.06f, 0.28f), metal, null, false);
        Cube(t, "Lamp", local, new Vector3(0.2f, 0.3f, 0.2f), lampGlow, null, false);
        PointLight(t, local, new Color(1f, 0.75f, 0.4f), 6f, 1.2f, true);
    }

    private static void StoneLantern(Transform t, Vector3 local)
    {
        Cube(t, "Base", local + new Vector3(0, 0.3f, 0), new Vector3(0.5f, 0.6f, 0.5f), stone);
        Cube(t, "Light", local + new Vector3(0, 0.8f, 0), new Vector3(0.36f, 0.4f, 0.36f), lampGlow, null, false);
        Cube(t, "Cap", local + new Vector3(0, 1.1f, 0), new Vector3(0.7f, 0.2f, 0.7f), darkStone, new Vector3(0, 45f, 0), false);
        PointLight(t, local + Vector3.up * 0.8f, new Color(0.7f, 1f, 0.8f), 4f, 0.8f, true);
    }

    private static void Brazier(Transform t, Vector3 local)
    {
        Cyl(t, "BrazierStand", local + new Vector3(0, 0.55f, 0), new Vector3(0.22f, 0.55f, 0.22f), darkStone);
        Cyl(t, "Bowl", local + new Vector3(0, 1.15f, 0), new Vector3(0.7f, 0.12f, 0.7f), metal, false);
        Fire(t, local + new Vector3(0, 1.25f, 0), 0.6f);
    }

    private static void Clutter(Transform parent, Vector2 p)
    {
        var t = Piece("Clutter", p, Rand2(), 1f, parent);
        int kind = rng.Next(3);
        if (kind == 0) { Crate(t, new Vector3(0, 0, 0), 0.8f); Crate(t, new Vector3(0.85f, 0, 0.1f), 0.7f); Crate(t, new Vector3(0.4f, 0.8f, 0.05f), 0.6f); }
        else if (kind == 1) { Barrel(t, Vector3.zero); Barrel(t, new Vector3(0.75f, 0, 0.2f)); Crate(t, new Vector3(-0.2f, 0, 0.85f), 0.7f); }
        else { Barrel(t, Vector3.zero); Sph(t, "Sack", new Vector3(0.7f, 0.25f, 0), new Vector3(0.6f, 0.5f, 0.5f), hay, false); }
        ClearArea(p, 1.4f);
    }

    private static void Crate(Transform t, Vector3 local, float s)
    {
        var yaw = new Vector3(0, Rand(-15f, 15f), 0);
        Cube(t, "Crate", local + Vector3.up * s * 0.5f, Vector3.one * s, wood, yaw);
        Cube(t, "Slat", local + Vector3.up * s * 0.5f, new Vector3(s * 1.02f, s * 0.15f, s * 1.02f), darkWood, yaw, false);
    }

    private static void Barrel(Transform t, Vector3 local)
    {
        Cyl(t, "Barrel", local + Vector3.up * 0.48f, new Vector3(0.62f, 0.48f, 0.62f), wood);
        foreach (float y in new[] { 0.18f, 0.78f })
            Cyl(t, "Hoop", local + Vector3.up * y, new Vector3(0.65f, 0.035f, 0.65f), metal, false);
    }

    private static void Wagon(Transform parent, Vector2 p, Vector2 face)
    {
        var t = Piece("SupplyWagon", p, face, 2.3f, parent);
        Cube(t, "Bed", new Vector3(0, 0.95f, 0), new Vector3(1.7f, 0.15f, 3.2f), wood);
        for (int s = -1; s <= 1; s += 2)
            Cube(t, "Side", new Vector3(s * 0.82f, 1.25f, 0), new Vector3(0.08f, 0.5f, 3.2f), darkWood, null, false);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                var wheel = Cyl(t, "Wheel", new Vector3(x * 0.98f, 0.55f, z * 1.05f), new Vector3(1.1f, 0.05f, 1.1f), darkWood, false);
                wheel.transform.localRotation = Quaternion.Euler(0, 0, 90f);
            }
        Cube(t, "Shaft", new Vector3(0, 0.8f, 2.4f), new Vector3(0.1f, 0.1f, 1.8f), darkWood, new Vector3(12f, 0, 0), false);
        Crate(t, new Vector3(-0.3f, 1.02f, -0.6f), 0.7f);
        Barrel(t, new Vector3(0.35f, 1.02f, 0.6f));
        ClearArea(p, 3f);
    }

    private static void PickRack(Transform parent, Vector2 p, Vector2 face)
    {
        var t = Piece("ToolRack", p, face, 1f, parent);
        for (int s = -1; s <= 1; s += 2) Cube(t, "Post", new Vector3(s * 0.8f, 0.6f, 0), new Vector3(0.12f, 1.3f, 0.12f), darkWood);
        Cube(t, "Bar", new Vector3(0, 1.15f, 0), new Vector3(1.8f, 0.08f, 0.08f), darkWood, null, false);
        for (int i = 0; i < 3; i++)
        {
            var handle = Cube(t, "Handle", new Vector3(-0.5f + i * 0.5f, 0.6f, 0.25f), new Vector3(0.06f, 1.2f, 0.06f), wood, new Vector3(-15f, 0, 0), false);
            Cube(handle.transform, "Head", new Vector3(0, 0.45f, 0), new Vector3(7f, 0.06f, 1.2f), metal, null, false);
        }
    }

    private static void LogPile(Transform parent, Vector2 p, Vector2 face)
    {
        var t = Piece("LogPile", p, face, 1.5f, parent);
        int[] rows = { 4, 3, 2 };
        for (int r = 0; r < rows.Length; r++)
            for (int i = 0; i < rows[r]; i++)
            {
                var log = Cyl(t, "Log", new Vector3((i - (rows[r] - 1) * 0.5f) * 0.42f, 0.2f + r * 0.36f, 0), new Vector3(0.4f, 1.1f, 0.4f), Pick(wood, darkWood), r == 0);
                log.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            }
    }

    private static void MineCart(Transform t, Vector3 local, float yaw)
    {
        var cart = new GameObject("MineCart").transform;
        cart.SetParent(t, false); cart.localPosition = local; cart.localRotation = Quaternion.Euler(0, yaw, 0);
        Cube(cart, "Body", new Vector3(0, 0.75f, 0), new Vector3(1.1f, 0.65f, 1.5f), metal);
        Cube(cart, "Rim", new Vector3(0, 1.1f, 0), new Vector3(1.2f, 0.08f, 1.6f), darkWood, null, false);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                var w = Cyl(cart, "Wheel", new Vector3(x * 0.5f, 0.28f, z * 0.5f), new Vector3(0.5f, 0.05f, 0.5f), darkStone, false);
                w.transform.localRotation = Quaternion.Euler(0, 0, 90f);
            }
        for (int i = 0; i < 5; i++)
            Sph(cart, "OreLump", new Vector3(Rand(-0.35f, 0.35f), 1.15f, Rand(-0.5f, 0.5f)), Vector3.one * Rand(0.3f, 0.45f), Pick(ore, darkStone), false);
    }

    private static void Rails(Transform t, Vector3 local, float yaw, float length)
    {
        var r = new GameObject("Rails").transform;
        r.SetParent(t, false); r.localPosition = local; r.localRotation = Quaternion.Euler(0, yaw, 0);
        for (int s = -1; s <= 1; s += 2)
            Cube(r, "Rail", new Vector3(s * 0.5f, 0.12f, 0), new Vector3(0.08f, 0.08f, length), metal, null, false);
        for (float z = -length * 0.5f + 0.3f; z < length * 0.5f; z += 0.6f)
            Cube(r, "Sleeper", new Vector3(0, 0.05f, z), new Vector3(1.4f, 0.08f, 0.22f), darkWood, null, false);
    }

    private static void Web(Transform parent, Vector2 p, float size)
    {
        var t = Piece("Web", p, Rand2(), 0.5f, parent);
        var w = new GameObject("WebStrands").transform;
        w.SetParent(t, false);
        w.localPosition = new Vector3(0, size * 0.55f, 0);
        w.localRotation = Quaternion.Euler(Rand(-20f, 10f), 0, Rand(-15f, 15f));
        const int spokes = 10;
        for (int i = 0; i < spokes; i++)
        {
            float a = i / (float)spokes * Mathf.PI * 2f;
            Vector3 end = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * size * Rand(0.8f, 1f);
            Line(w, "Spoke", new[] { Vector3.zero, end }, 0.025f);
        }
        var spiral = new List<Vector3>();
        for (float k = 0; k < 6f * Mathf.PI * 2f; k += 0.35f)
        {
            float r = size * 0.08f + size * 0.85f * k / (6f * Mathf.PI * 2f);
            spiral.Add(new Vector3(Mathf.Cos(k) * r, Mathf.Sin(k) * r, 0));
        }
        Line(w, "Spiral", spiral.ToArray(), 0.018f);
        // Anchor threads to the ground
        for (int s = -1; s <= 1; s += 2)
            Line(w, "Anchor", new[] { new Vector3(s * size * 0.6f, -size * 0.6f, 0), w.InverseTransformPoint(t.TransformPoint(new Vector3(s * size * 0.9f, 0f, Rand(-0.5f, 0.5f)))) }, 0.025f);
    }

    private static void EggCluster(Transform parent, Vector2 p)
    {
        var t = Piece("EggSacs", p, Rand2(), 0.8f, parent);
        Sph(t, "WebBed", new Vector3(0, 0.05f, 0), new Vector3(1.8f, 0.15f, 1.6f), web, false);
        for (int i = 0; i < rng.Next(4, 8); i++)
            Sph(t, "Egg", new Vector3(Rand(-0.6f, 0.6f), Rand(0.15f, 0.35f), Rand(-0.5f, 0.5f)), Vector3.one * Rand(0.3f, 0.5f), eggSac, false);
        if (rng.NextDouble() < 0.5)
            for (int i = 0; i < 3; i++)
            {
                var b = Cyl(t, "Bone", new Vector3(Rand(-0.9f, 0.9f), 0.05f, Rand(-0.9f, 0.9f)), new Vector3(0.07f, Rand(0.2f, 0.35f), 0.07f), bone, false);
                b.transform.localRotation = Quaternion.Euler(90f, Rand(0f, 180f), 0);
            }
    }

    private static void Cocoon(Transform parent, Vector2 p)
    {
        var t = Piece("Cocoon", p, Rand2(), 0.6f, parent);
        var c = Sph(t, "Cocoon", new Vector3(0, 0.9f, 0), new Vector3(0.7f, 1.8f, 0.7f), eggSac);
        c.transform.localRotation = Quaternion.Euler(Rand(-20f, 20f), 0, Rand(-20f, 20f));
        Line(t, "Thread", new[] { new Vector3(0, 1.7f, 0), new Vector3(Rand(-1f, 1f), 4.5f, Rand(-1f, 1f)) }, 0.03f);
    }

    /// <summary>
    /// A short recessed passage behind a doorway: floor, walls and ceiling in dark stone, optional timber frames,
    /// a black back wall far enough in to read as depth, and an invisible blocker at the mouth.
    /// </summary>
    private static void Tunnel(Transform t, float mouthZ, float w, float h, float depth, bool beams)
    {
        var tun = new GameObject("Tunnel").transform;
        tun.SetParent(t, false);
        float zc = mouthZ - depth * 0.5f;
        Cube(tun, "Floor", new Vector3(0, -0.05f, zc), new Vector3(w + 0.6f, 0.1f, depth), tunnelStone, null, false);
        Cube(tun, "Ceiling", new Vector3(0, h + 0.15f, zc), new Vector3(w + 0.6f, 0.3f, depth), tunnelStone, null, false);
        for (int s = -1; s <= 1; s += 2)
            Cube(tun, "Wall", new Vector3(s * (w * 0.5f + 0.15f), h * 0.5f, zc), new Vector3(0.3f, h + 0.2f, depth), tunnelStone, null, false);
        Cube(tun, "Back", new Vector3(0, h * 0.5f, mouthZ - depth), new Vector3(w + 0.1f, h + 0.1f, 0.1f), darkness, null, false);
        if (beams)
            for (float z = mouthZ - 1.1f; z > mouthZ - depth + 0.4f; z -= 1.1f)
            {
                for (int s = -1; s <= 1; s += 2)
                    Cube(tun, "Prop", new Vector3(s * (w * 0.5f - 0.15f), h * 0.5f, z), new Vector3(0.22f, h, 0.22f), darkWood, null, false);
                Cube(tun, "Cap", new Vector3(0, h - 0.1f, z), new Vector3(w, 0.22f, 0.25f), darkWood, null, false);
            }
        var block = new GameObject("Blocker");
        block.transform.SetParent(tun, false);
        block.transform.localPosition = new Vector3(0, h * 0.5f, mouthZ - 0.3f);
        block.AddComponent<BoxCollider>().size = new Vector3(w, h, 0.4f);
    }

    private static void Overgrow(Transform t, float radius, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float a = Rand(0f, Mathf.PI * 2f), r = Mathf.Sqrt(Rand(0f, 1f)) * radius;
            Vector3 local = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
            Vector3 world = t.TransformPoint(local);
            float y = Mathf.Max(Ground(new Vector2(world.x, world.z)), t.position.y + 0.8f * (r < radius ? 1f : 0f));
            var m = Sph(t, "Moss", Vector3.zero, new Vector3(Rand(0.6f, 1.3f), Rand(0.2f, 0.45f), Rand(0.6f, 1.3f)), mossM, false);
            m.transform.position = new Vector3(world.x, y, world.z);
        }
    }

    private static void Rubble(Transform t, Vector3 local, int n)
    {
        for (int i = 0; i < n; i++)
            Cube(t, "Rubble", local + new Vector3(Rand(-0.8f, 0.8f), 0.15f, Rand(-0.8f, 0.8f)), Vector3.one * Rand(0.25f, 0.5f),
                Pick(stone, darkStone, wood), new Vector3(Rand(0f, 40f), Rand(0f, 90f), Rand(0f, 40f)), false);
    }

    private static void Foundation(Transform t, Vector3 size, float lift, Material m)
    {
        // Extends 1.5 m down so the piece never floats on a slope.
        Cube(t, "Foundation", new Vector3(0, lift + size.y * 0.5f - 0.75f, 0), new Vector3(size.x, size.y + 1.5f, size.z), m);
    }

    private static void Rock(Transform t, Vector3 local, float size)
    {
        if (rockModels.Count == 0)
        {
            Sph(t, "Rock", local, new Vector3(size, size * 0.8f, size), darkStone);
            return;
        }
        var model = rockModels[rng.Next(rockModels.Count)];
        var go = (GameObject)PrefabUtility.InstantiatePrefab(model, t);
        go.name = "Rock";
        go.transform.localPosition = local;
        go.transform.localRotation = Quaternion.Euler(Rand(0f, 30f), Rand(0f, 360f), Rand(0f, 30f));
        Bounds b = GetBounds(go);
        float big = Mathf.Max(b.size.x, b.size.y, b.size.z);
        go.transform.localScale = Vector3.one * (big > 0.01f ? size / big : 1f);
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            if (mf.GetComponent<Collider>() == null) mf.gameObject.AddComponent<MeshCollider>();
    }

    // ============================================================ primitives
    private static GameObject Cube(Transform parent, string name, Vector3 pos, Vector3 scale, Material m, Vector3? euler = null, bool collider = true)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Setup(g, parent, name, pos, scale, m, euler, collider);
        return g;
    }

    private static GameObject Sph(Transform parent, string name, Vector3 pos, Vector3 scale, Material m, bool collider = true)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Setup(g, parent, name, pos, scale, m, null, collider);
        if (collider) { Object.DestroyImmediate(g.GetComponent<Collider>()); g.AddComponent<MeshCollider>(); }
        return g;
    }

    private static GameObject Cyl(Transform parent, string name, Vector3 pos, Vector3 scale, Material m, bool collider = true)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Setup(g, parent, name, pos, scale, m, null, collider);
        // Unity's cylinder collider is a capsule; for flat or wide cylinders that becomes an invisible dome.
        if (collider) { Object.DestroyImmediate(g.GetComponent<Collider>()); g.AddComponent<MeshCollider>(); }
        return g;
    }

    private static void Setup(GameObject g, Transform parent, string name, Vector3 pos, Vector3 scale, Material m, Vector3? euler, bool collider)
    {
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        if (euler.HasValue) g.transform.localRotation = Quaternion.Euler(euler.Value);
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
    }

    private static void Beam(Transform parent, Vector3 worldA, Vector3 worldB, float thick, Material m, bool collider = false)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = "Beam";
        g.transform.SetParent(parent, true);
        g.transform.position = (worldA + worldB) * 0.5f;
        g.transform.rotation = Quaternion.LookRotation(worldB - worldA);
        Vector3 ls = parent.lossyScale;
        g.transform.localScale = new Vector3(thick / ls.x, thick / ls.y, Vector3.Distance(worldA, worldB) / ls.z);
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
    }

    private static void Line(Transform parent, string name, Vector3[] pts, float width)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.positionCount = pts.Length;
        lr.SetPositions(pts);
        lr.widthMultiplier = width;
        lr.sharedMaterial = web;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.numCapVertices = 2;
    }

    private static void PointLight(Transform t, Vector3 local, Color c, float range, float intensity, bool flicker)
    {
        var go = new GameObject("Light");
        go.transform.SetParent(t, false);
        go.transform.localPosition = local;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity;
        l.shadows = LightShadows.None;
        if (flicker) go.AddComponent<LightFlicker>();
    }

    private static void Label(Transform t, string text, Vector3 local, float yaw, float width, float height, Color color)
    {
        var go = new GameObject("Label");
        go.transform.SetParent(t, false);
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text; tmp.color = color; tmp.fontStyle = FontStyles.Bold;
        tmp.enableAutoSizing = true; tmp.fontSizeMin = 0.5f; tmp.fontSizeMax = 6f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.rectTransform.sizeDelta = new Vector2(width, height);
        go.transform.localPosition = local;
        go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
    }

    // ============================================================ placement helpers
    private static Transform Group(string name)
    {
        var g = new GameObject(name).transform;
        g.SetParent(root, false);
        return g;
    }

    /// <summary>Piece root on the ground at p (lowest point of its footprint), +Z facing 'face'.</summary>
    private static Transform Piece(string name, Vector2 p, Vector2 face, float footprint, Transform parent = null)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent != null ? parent : root, false);
        float y = Ground(p);
        for (int i = 0; i < 8; i++)
        {
            float a = i / 8f * Mathf.PI * 2f;
            y = Mathf.Min(y, Ground(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * footprint * 0.7f));
        }
        t.position = new Vector3(p.x, y, p.y);
        if (face.sqrMagnitude > 0.001f) t.rotation = Quaternion.LookRotation(new Vector3(face.x, 0, face.y));
        return t;
    }

    private static List<Vector2> FindSlots(Vector2 centre, float rMin, float rMax, int count, float footprint, float spacing,
        IEnumerable<Vector2> avoid, float avoidDist, bool allowNearPath = false)
    {
        var result = new List<Vector2>();
        var avoidList = avoid.ToList();
        float start = Rand(0f, 360f);
        for (float r = rMin; r <= rMax && result.Count < count; r += 1.5f)
        {
            for (float a = 0; a < 360f && result.Count < count; a += 17f)
            {
                float ang = (start + a + r * 13f) * Mathf.Deg2Rad;
                Vector2 p = centre + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
                if (OnPath(p, allowNearPath ? footprint * 0.5f : footprint + 1f)) continue;
                if (Slope(p, footprint) > Mathf.Max(1.2f, footprint * 0.45f)) continue;
                if (taken.Any(q => Vector2.Distance(q, p) < spacing * 0.8f)) continue;
                if (result.Any(q => Vector2.Distance(q, p) < spacing)) continue;
                if (avoidList.Any(q => Vector2.Distance(q, p) < avoidDist)) continue;
                result.Add(p);
            }
        }
        taken.AddRange(result);
        return result;
    }

    private static Vector2 NearestFree(Vector2 c, float footprint, float maxR)
    {
        for (float r = 0f; r <= maxR; r += 0.75f)
            for (float a = 0; a < 360f; a += 30f)
            {
                Vector2 p = c + new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * r;
                if (!OnPath(p, footprint) && !taken.Any(q => Vector2.Distance(q, p) < footprint * 2f)) return p;
                if (r == 0f) break;
            }
        return c;
    }

    private static bool OnPath(Vector2 p, float radius)
    {
        if (pathMask == null) return false;
        if (PathAt(p) > 0.25f) return true;
        for (int i = 0; i < 8; i++)
        {
            float a = i / 8f * Mathf.PI * 2f;
            if (PathAt(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius) > 0.25f) return true;
        }
        return false;
    }

    private static float PathAt(Vector2 p)
    {
        Vector3 o = terrain.transform.position, s = terrain.terrainData.size;
        Color c = pathMask.GetPixelBilinear((p.x - o.x) / s.x, (p.y - o.z) / s.z);
        return Mathf.Max(c.r, c.b * 2f);   // paths and river
    }

    private static float Slope(Vector2 p, float r)
    {
        float lo = float.MaxValue, hi = float.MinValue;
        for (int i = 0; i <= 8; i++)
        {
            Vector2 q = i == 8 ? p : p + new Vector2(Mathf.Cos(i * 0.785f), Mathf.Sin(i * 0.785f)) * r;
            float h = Ground(q); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h);
        }
        return hi - lo;
    }

    /// <summary>Removes terrain trees, grass and dresser props under a set piece.</summary>
    private static void ClearArea(Vector2 p, float radius)
    {
        TerrainData d = terrain.terrainData;
        Vector3 o = terrain.transform.position, s = d.size;
        var trees = d.treeInstances;
        var kept = trees.Where(t => Vector2.Distance(new Vector2(o.x + t.position.x * s.x, o.z + t.position.z * s.z), p) > radius + 1.5f).ToArray();
        if (kept.Length != trees.Length) d.SetTreeInstances(kept, true);

        int res = d.detailResolution;
        if (res > 0 && d.detailPrototypes.Length > 0)
        {
            int cx = Mathf.RoundToInt((p.x - o.x) / s.x * res), cz = Mathf.RoundToInt((p.y - o.z) / s.z * res);
            int r = Mathf.CeilToInt(radius / s.x * res) + 1;
            int x0 = Mathf.Clamp(cx - r, 0, res - 1), z0 = Mathf.Clamp(cz - r, 0, res - 1);
            int w = Mathf.Clamp(cx + r, 0, res - 1) - x0 + 1, h = Mathf.Clamp(cz + r, 0, res - 1) - z0 + 1;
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

        var dressing = GameObject.Find("WorldDressing");
        if (dressing == null) return;
        foreach (string g in new[] { "ChoppableTrees", "Rocks", "Plants" })
        {
            var group = dressing.transform.Find(g);
            if (group == null) continue;
            for (int i = group.childCount - 1; i >= 0; i--)
            {
                var c = group.GetChild(i);
                if (Vector2.Distance(new Vector2(c.position.x, c.position.z), p) < radius + 0.5f)
                    Undo.DestroyObjectImmediate(c.gameObject);
            }
        }
    }

    private static Vector2 M(string name)
    {
        foreach (var m in WorldLayoutData.Markers) if (m.name == name) return ToWorld(m.pos);
        Debug.LogWarning("Set Pieces: marker not found: " + name);
        return Vector2.zero;
    }

    private static Vector2 ToWorld(Vector2 plan)
    {
        Vector3 o = terrain.transform.position, s = terrain.terrainData.size;
        return new Vector2(o.x + plan.x * s.x / WorldLayoutData.MapSize, o.z + plan.y * s.z / WorldLayoutData.MapSize);
    }

    private static float Ground(Vector2 p) => terrain.SampleHeight(new Vector3(p.x, 0, p.y)) + terrain.transform.position.y;
    private static Vector3 A3(Vector2 p, float above) => new Vector3(p.x, Ground(p) + above, p.y);
    private static Vector2 Perp(Vector2 v) => new Vector2(-v.y, v.x);
    private static Vector2 Rand2() { float a = Rand(0f, Mathf.PI * 2f); return new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }
    private static float Rand(float a, float b) => a + (b - a) * (float)rng.NextDouble();
    private static Material Pick(params Material[] ms) => ms[rng.Next(ms.Length)];

    private static Bounds GetBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    private static List<GameObject> LoadRocks()
    {
        var list = new List<GameObject>();
        if (!AssetDatabase.IsValidFolder(NatureFolder)) return list;
        foreach (string guid in AssetDatabase.FindAssets("t:GameObject", new[] { NatureFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string file = System.IO.Path.GetFileNameWithoutExtension(path);
            if (file.StartsWith("Rock_M", System.StringComparison.OrdinalIgnoreCase) || file.StartsWith("Rock_B", System.StringComparison.OrdinalIgnoreCase))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go != null) list.Add(go);
            }
        }
        return list;
    }

    // ============================================================ materials
    private static void MakeMaterials()
    {
        wood = Mat("SP_Wood", new Color(0.55f, 0.38f, 0.22f));
        darkWood = Mat("SP_DarkWood", new Color(0.3f, 0.2f, 0.12f));
        plaster = Mat("SP_Plaster", new Color(0.86f, 0.8f, 0.66f));
        roof = Mat("SP_RoofRed", new Color(0.55f, 0.24f, 0.18f));
        roof2 = Mat("SP_RoofThatch", new Color(0.66f, 0.55f, 0.3f));
        stone = Mat("SP_Stone", new Color(0.62f, 0.6f, 0.55f));
        darkStone = Mat("SP_DarkStone", new Color(0.38f, 0.37f, 0.36f));
        mossM = Mat("SP_Moss", new Color(0.3f, 0.48f, 0.2f));
        canvas = Mat("SP_Canvas", new Color(0.82f, 0.76f, 0.6f));
        canvas2 = Mat("SP_CanvasGreen", new Color(0.42f, 0.5f, 0.32f));
        cloth = Mat("SP_Cloth", new Color(0.6f, 0.2f, 0.18f));
        hay = Mat("SP_Sack", new Color(0.72f, 0.62f, 0.42f));
        metal = Mat("SP_Metal", new Color(0.32f, 0.33f, 0.36f), gloss: 0.5f, metallic: 0.6f);
        ore = Mat("SP_Ore", new Color(0.55f, 0.6f, 0.68f), gloss: 0.6f, metallic: 0.7f);
        gold = Mat("SP_Gold", new Color(0.95f, 0.72f, 0.25f), emission: new Color(0.6f, 0.4f, 0.05f), gloss: 0.7f, metallic: 0.8f);
        bone = Mat("SP_Bone", new Color(0.9f, 0.88f, 0.8f));
        eggSac = Mat("SP_EggSac", new Color(0.92f, 0.93f, 0.88f), emission: new Color(0.05f, 0.08f, 0.03f));
        water = Mat("SP_WellWater", new Color(0.12f, 0.25f, 0.3f), gloss: 0.9f);
        ice = Mat("SP_IceCrystal", new Color(0.6f, 0.88f, 1f), emission: new Color(0.25f, 0.6f, 0.9f), gloss: 0.9f);
        lampGlow = Mat("SP_LampGlow", new Color(1f, 0.85f, 0.5f), emission: new Color(1f, 0.7f, 0.3f) * 1.5f);

        glass = Mat("SP_WindowGlass", new Color(0.12f, 0.16f, 0.2f), gloss: 0.85f);
        tunnelStone = Mat("SP_TunnelStone", new Color(0.16f, 0.14f, 0.13f), gloss: 0.05f);
        darkness = Load("SP_Darkness") ?? Create("SP_Darkness", Shader.Find("Unlit/Color"));
        darkness.color = Color.black;
        web = Load("SP_Web") ?? Create("SP_Web", Shader.Find("Sprites/Default"));
        web.color = new Color(0.95f, 0.95f, 0.95f, 0.55f);
        fire = AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat");
        AssetDatabase.SaveAssets();
    }

    private static Material Mat(string name, Color c, Color? emission = null, float gloss = 0.1f, float metallic = 0f)
    {
        var m = Load(name) ?? Create(name, Shader.Find("Standard"));
        m.color = c;
        m.SetFloat("_Glossiness", gloss);
        m.SetFloat("_Metallic", metallic);
        if (emission.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value); }
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Material Load(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{MatFolder}/{name}.mat");

    private static Material Create(string name, Shader shader)
    {
        if (!AssetDatabase.IsValidFolder("Assets/World")) AssetDatabase.CreateFolder("Assets", "World");
        if (!AssetDatabase.IsValidFolder(MatFolder)) AssetDatabase.CreateFolder("Assets/World", "SetPieces");
        var m = new Material(shader);
        AssetDatabase.CreateAsset(m, $"{MatFolder}/{name}.mat");
        return m;
    }
}
#endif
