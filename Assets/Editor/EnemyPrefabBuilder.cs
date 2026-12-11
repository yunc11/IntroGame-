#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;


public static class EnemyPrefabBuilder
{
    private const string Folder = "Assets/Enemies";

    [MenuItem("Tools/Dimension Instability/Create Placeholder Enemies")]
    private static void Build()
    {
        EnsureFolder(Folder);
        EnsureFolder(Folder + "/Stats");
        EnsureFolder(Folder + "/Materials");

        var spider = Stats("SpiderStats", s =>
        {
            s.displayName = "Spider"; s.glowColor = new Color(0.3f, 1f, 0.55f);
            s.maxHealth = 40; s.knockbackResistance = 0f;
            s.patrolSpeed = 2.4f; s.chaseSpeed = 5.8f; s.patrolRadius = 10f;
            s.detectionRange = 9f; s.alertTime = 0.35f;
            s.attackRange = 1.8f; s.attackDamage = 6; s.attackCooldown = 0.9f; s.attackWindup = 0.25f;
        });
        var miner = Stats("MinerStats", s =>
        {
            s.displayName = "Corrupted Miner"; s.glowColor = new Color(1f, 0.45f, 0.1f);
            s.maxHealth = 90; s.knockbackResistance = 0.3f;
            s.patrolSpeed = 1.8f; s.chaseSpeed = 4.3f; s.patrolRadius = 8f;
            s.detectionRange = 11f; s.alertTime = 0.45f;
            s.attackRange = 2.2f; s.attackDamage = 14; s.attackCooldown = 1.6f; s.attackWindup = 0.5f;
        });
        var guardian = Stats("GuardianStats", s =>
        {
            s.displayName = "Ancient Guardian"; s.glowColor = new Color(0.7f, 0.3f, 1f);
            s.maxHealth = 160; s.knockbackResistance = 0.7f;
            s.patrolSpeed = 1.6f; s.chaseSpeed = 3.9f; s.patrolRadius = 7f;
            s.detectionRange = 13f; s.alertTime = 0.5f;
            s.attackRange = 2.6f; s.attackDamage = 22; s.attackCooldown = 2f; s.attackWindup = 0.8f;
        });

        MakePrefab("Spider", spider, BuildSpiderModel, radius: 0.8f, height: 1f, head: 1.1f);
        MakePrefab("CorruptedMiner", miner, BuildMinerModel, radius: 0.45f, height: 1.9f, head: 1.9f);
        MakePrefab("AncientGuardian", guardian, BuildGuardianModel, radius: 0.6f, height: 2.4f, head: 2.5f);

        AssetDatabase.SaveAssets();
        Debug.Log("Placeholder enemies created in Assets/Enemies.");
    }

    // ------------------------------------------------------------- prefabs
    private static void MakePrefab(string name, EnemyStats stats, System.Func<EnemyStats, (GameObject, Renderer[])> model,
        float radius, float height, float head)
    {
        var root = new GameObject(name);
        var (modelGo, glow) = model(stats);
        modelGo.name = "Model";
        modelGo.transform.SetParent(root.transform, false);

        var agent = root.AddComponent<NavMeshAgent>();
        agent.radius = radius; agent.height = height; agent.angularSpeed = 540f; agent.acceleration = 14f;

        var col = root.AddComponent<CapsuleCollider>();
        col.radius = radius; col.height = height; col.center = new Vector3(0f, height * 0.5f, 0f);

        root.AddComponent<EnemyHealth>();
        var ai = root.AddComponent<EnemyAI>();
        var so = new SerializedObject(ai);
        so.FindProperty("stats").objectReferenceValue = stats;
        so.ApplyModifiedPropertiesWithoutUndo();

        var fb = root.AddComponent<EnemyFeedback>();
        var fso = new SerializedObject(fb);
        fso.FindProperty("headHeight").floatValue = head;
        fso.FindProperty("glowColor").colorValue = stats.glowColor;
        var arr = fso.FindProperty("glowRenderers");
        arr.arraySize = glow.Length;
        for (int i = 0; i < glow.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = glow[i];
        fso.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/{name}.prefab");
        Object.DestroyImmediate(root);
    }

    // -------------------------------------------------------------- models
    private static (GameObject, Renderer[]) BuildSpiderModel(EnemyStats s)
    {
        var m = new GameObject();
        var body = Mat("Spider_Body", new Color(0.12f, 0.13f, 0.12f));
        var glow = Glow("Spider_Glow", s.glowColor);
        Part(m, PrimitiveType.Sphere, "Abdomen", new Vector3(0, 0.6f, -0.45f), new Vector3(1.1f, 0.8f, 1.3f), body);
        Part(m, PrimitiveType.Sphere, "Head", new Vector3(0, 0.55f, 0.35f), new Vector3(0.7f, 0.55f, 0.7f), body);
        var e1 = Part(m, PrimitiveType.Sphere, "EyeL", new Vector3(-0.15f, 0.65f, 0.65f), Vector3.one * 0.14f, glow);
        var e2 = Part(m, PrimitiveType.Sphere, "EyeR", new Vector3(0.15f, 0.65f, 0.65f), Vector3.one * 0.14f, glow);
        var e3 = Part(m, PrimitiveType.Sphere, "EyeC", new Vector3(0f, 0.75f, 0.62f), Vector3.one * 0.1f, glow);
        for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 4; i++)
            {
                float z = 0.4f - i * 0.3f;
                var leg = Part(m, PrimitiveType.Capsule, $"Leg{side}{i}", new Vector3(side * 0.7f, 0.4f, z),
                    new Vector3(0.09f, 0.45f, 0.09f), body);
                leg.transform.localRotation = Quaternion.Euler(0f, 0f, side * -55f);
            }
        // Glowing crystal shards on the back (from the concept).
        var c1 = Part(m, PrimitiveType.Cube, "Crystal1", new Vector3(0.15f, 1.05f, -0.5f), new Vector3(0.14f, 0.35f, 0.14f), glow);
        c1.transform.localRotation = Quaternion.Euler(15f, 30f, 10f);
        var c2 = Part(m, PrimitiveType.Cube, "Crystal2", new Vector3(-0.15f, 1.0f, -0.65f), new Vector3(0.12f, 0.28f, 0.12f), glow);
        c2.transform.localRotation = Quaternion.Euler(-10f, 10f, -15f);
        return (m, new[] { R(e1), R(e2), R(e3), R(c1), R(c2) });
    }

    private static (GameObject, Renderer[]) BuildMinerModel(EnemyStats s)
    {
        var m = new GameObject();
        var cloth = Mat("Miner_Cloth", new Color(0.36f, 0.25f, 0.17f));
        var skin = Mat("Miner_Skin", new Color(0.42f, 0.38f, 0.3f));
        var helmet = Mat("Miner_Helmet", new Color(0.55f, 0.32f, 0.12f));
        var glow = Glow("Miner_Glow", s.glowColor);
        Part(m, PrimitiveType.Capsule, "Body", new Vector3(0, 1.0f, 0), new Vector3(0.7f, 0.6f, 0.5f), cloth);
        Part(m, PrimitiveType.Sphere, "Head", new Vector3(0, 1.7f, 0.05f), Vector3.one * 0.42f, skin);
        Part(m, PrimitiveType.Cylinder, "Helmet", new Vector3(0, 1.88f, 0.05f), new Vector3(0.5f, 0.1f, 0.5f), helmet);
        var lamp = Part(m, PrimitiveType.Sphere, "Lamp", new Vector3(0, 1.88f, 0.27f), Vector3.one * 0.12f, glow);
        var e1 = Part(m, PrimitiveType.Sphere, "EyeL", new Vector3(-0.09f, 1.72f, 0.2f), Vector3.one * 0.07f, glow);
        var e2 = Part(m, PrimitiveType.Sphere, "EyeR", new Vector3(0.09f, 1.72f, 0.2f), Vector3.one * 0.07f, glow);
        Part(m, PrimitiveType.Capsule, "ArmL", new Vector3(-0.45f, 1.05f, 0), new Vector3(0.18f, 0.45f, 0.18f), skin);
        Part(m, PrimitiveType.Capsule, "ArmR", new Vector3(0.45f, 1.05f, 0), new Vector3(0.18f, 0.45f, 0.18f), skin);
        var handle = Part(m, PrimitiveType.Cylinder, "PickHandle", new Vector3(0.5f, 1.2f, 0.25f), new Vector3(0.06f, 0.55f, 0.06f), cloth);
        handle.transform.localRotation = Quaternion.Euler(35f, 0f, 0f);
        var head = Part(m, PrimitiveType.Cube, "PickHead", new Vector3(0.5f, 1.65f, 0.55f), new Vector3(0.08f, 0.1f, 0.6f), helmet);
        head.transform.localRotation = Quaternion.Euler(35f, 0f, 0f);
        Part(m, PrimitiveType.Capsule, "LegL", new Vector3(-0.17f, 0.4f, 0), new Vector3(0.22f, 0.42f, 0.22f), cloth);
        Part(m, PrimitiveType.Capsule, "LegR", new Vector3(0.17f, 0.4f, 0), new Vector3(0.22f, 0.42f, 0.22f), cloth);
        return (m, new[] { R(lamp), R(e1), R(e2) });
    }

    private static (GameObject, Renderer[]) BuildGuardianModel(EnemyStats s)
    {
        var m = new GameObject();
        var wraps = Mat("Guardian_Wraps", new Color(0.72f, 0.65f, 0.5f));
        var gold = Mat("Guardian_Gold", new Color(0.85f, 0.65f, 0.2f));
        var glow = Glow("Guardian_Glow", s.glowColor);
        Part(m, PrimitiveType.Capsule, "Body", new Vector3(0, 1.3f, 0), new Vector3(0.9f, 0.75f, 0.6f), wraps);
        Part(m, PrimitiveType.Cube, "Mask", new Vector3(0, 2.2f, 0.05f), new Vector3(0.48f, 0.55f, 0.45f), gold);
        var e1 = Part(m, PrimitiveType.Sphere, "EyeL", new Vector3(-0.11f, 2.25f, 0.29f), Vector3.one * 0.09f, glow);
        var e2 = Part(m, PrimitiveType.Sphere, "EyeR", new Vector3(0.11f, 2.25f, 0.29f), Vector3.one * 0.09f, glow);
        Part(m, PrimitiveType.Cube, "ShoulderL", new Vector3(-0.58f, 1.85f, 0), new Vector3(0.45f, 0.25f, 0.5f), gold);
        Part(m, PrimitiveType.Cube, "ShoulderR", new Vector3(0.58f, 1.85f, 0), new Vector3(0.45f, 0.25f, 0.5f), gold);
        Part(m, PrimitiveType.Capsule, "ArmL", new Vector3(-0.62f, 1.25f, 0.05f), new Vector3(0.28f, 0.55f, 0.28f), wraps);
        Part(m, PrimitiveType.Capsule, "ArmR", new Vector3(0.62f, 1.25f, 0.05f), new Vector3(0.28f, 0.55f, 0.28f), wraps);
        Part(m, PrimitiveType.Sphere, "FistL", new Vector3(-0.64f, 0.75f, 0.1f), Vector3.one * 0.32f, gold);
        Part(m, PrimitiveType.Sphere, "FistR", new Vector3(0.64f, 0.75f, 0.1f), Vector3.one * 0.32f, gold);
        var rune1 = Part(m, PrimitiveType.Cube, "RuneChest", new Vector3(0, 1.45f, 0.31f), new Vector3(0.3f, 0.06f, 0.02f), glow);
        var rune2 = Part(m, PrimitiveType.Cube, "RuneChest2", new Vector3(0, 1.3f, 0.31f), new Vector3(0.06f, 0.3f, 0.02f), glow);
        Part(m, PrimitiveType.Capsule, "LegL", new Vector3(-0.22f, 0.5f, 0), new Vector3(0.3f, 0.5f, 0.3f), wraps);
        Part(m, PrimitiveType.Capsule, "LegR", new Vector3(0.22f, 0.5f, 0), new Vector3(0.3f, 0.5f, 0.3f), wraps);
        return (m, new[] { R(e1), R(e2), R(rune1), R(rune2) });
    }

    // ------------------------------------------------------------- helpers
    private static GameObject Part(GameObject parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var p = GameObject.CreatePrimitive(type);
        p.name = name;
        Object.DestroyImmediate(p.GetComponent<Collider>());
        p.transform.SetParent(parent.transform, false);
        p.transform.localPosition = pos;
        p.transform.localScale = scale;
        p.GetComponent<Renderer>().sharedMaterial = mat;
        return p;
    }

    private static Renderer R(GameObject go) => go.GetComponent<Renderer>();

    private static EnemyStats Stats(string name, System.Action<EnemyStats> setup)
    {
        string path = $"{Folder}/Stats/{name}.asset";
        var s = AssetDatabase.LoadAssetAtPath<EnemyStats>(path);
        if (s != null) return s;   // keep tuned values
        s = ScriptableObject.CreateInstance<EnemyStats>();
        setup(s);
        AssetDatabase.CreateAsset(s, path);
        return s;
    }

    private static Material Mat(string name, Color c)
    {
        string path = $"{Folder}/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, path); }
        m.color = c;
        m.SetFloat("_Glossiness", 0.15f);
        return m;
    }

    private static Material Glow(string name, Color c)
    {
        var m = Mat(name, c);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", c * 1.5f);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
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
