#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;


public static class GrassOptimiser
{
    private const float Keep = 0.6f;          // share of grass clumps kept
    private const float DrawDistance = 40f;   // metres
    private const float Density = 0.7f;       // terrain "Detail Density"

    [MenuItem("Tools/Dimension Instability/Optimise Grass")]
    public static void Run()
    {
        var terrain = Terrain.activeTerrain;
        if (terrain == null) { EditorUtility.DisplayDialog("Optimise Grass", "No terrain in the open scene.", "OK"); return; }
        var data = terrain.terrainData;
        Undo.RegisterCompleteObjectUndo(new Object[] { data, terrain }, "Optimise Grass");

        // 1. Instancing
        var protos = data.detailPrototypes;
        int instanced = 0;
        for (int i = 0; i < protos.Length; i++)
        {
            if (!protos[i].usePrototypeMesh || protos[i].prototype == null) continue;
            protos[i].useInstancing = true;
            protos[i].renderMode = DetailRenderMode.VertexLit;
            foreach (var r in protos[i].prototype.GetComponentsInChildren<MeshRenderer>())
                if (r.sharedMaterial != null) { r.sharedMaterial.enableInstancing = true; EditorUtility.SetDirty(r.sharedMaterial); }
            instanced++;
        }
        data.detailPrototypes = protos;

        // 2. Thin out the clumps
        int res = data.detailResolution, before = 0, after = 0;
        var rng = new System.Random(11);
        for (int layer = 0; layer < protos.Length; layer++)
        {
            var map = data.GetDetailLayer(0, 0, res, res, layer);
            for (int y = 0; y < res; y++)
                for (int x = 0; x < res; x++)
                {
                    if (map[y, x] <= 0) continue;
                    before += map[y, x];
                    if (rng.NextDouble() > Keep) map[y, x] = 0;
                    after += map[y, x];
                }
            data.SetDetailLayer(0, 0, layer, map);
        }

        // 3. Draw distance and density
        terrain.detailObjectDistance = DrawDistance;
        terrain.detailObjectDensity = Density;

        EditorUtility.SetDirty(data); EditorUtility.SetDirty(terrain);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
        Debug.Log($"Grass optimised: {instanced} grass types instanced, clumps {before} -> {after}, draw distance {DrawDistance} m.");
    }
}
#endif
