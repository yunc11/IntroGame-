using UnityEngine;


public static class WorldLayoutData
{
    public const float MapSize = 250f;
    public const float TerrainHeight = 50f;   // heights below assume this terrain height

    public struct Point { public string group, name; public Vector2 pos;
        public Point(string g, string n, float x, float z) { group = g; name = n; pos = new Vector2(x, z); } }

    // Signpost: each line is an arrow plank; yaw is the compass direction it points (0 = +Z).
    public struct Sign { public string name; public Vector2 pos; public string[] lines; public float[] yaws;
        public Sign(string n, float x, float z, string[] l, float[] y) { name = n; pos = new Vector2(x, z); lines = l; yaws = y; } }

    public struct Ore { public string name; public Vector2 pos; public bool diamond;
        public Ore(string n, float x, float z, bool d) { name = n; pos = new Vector2(x, z); diamond = d; } }

    public static readonly Point[] Markers =
    {
        new Point("Landmarks", "Spawn", 117.5f, 28.9f),
        new Point("Landmarks", "RiftSite", 128.8f, 90.2f),
        new Point("Landmarks", "Settlement", 158.8f, 69.8f),
        new Point("Landmarks", "Shrine", 110.0f, 161.8f),
        new Point("Landmarks", "SpiderNest", 209.4f, 104.5f),
        new Point("Landmarks", "DeerMeadow", 183.1f, 51.4f),
        new Point("Landmarks", "Lookout", 121.2f, 206.8f),
        new Point("Landmarks", "MineGate", 166.2f, 157.7f),
        new Point("Landmarks", "MineCamp", 146.6f, 150.6f),
        new Point("Landmarks", "CrystalCave", 209.4f, 201.7f),
        new Point("Landmarks", "Bridge", 141.9f, 120.5f),
        new Point("Landmarks", "IceCrossing", 78.9f, 84.1f),
        new Point("Landmarks", "Temple", 48.1f, 84.1f),
        new Point("Landmarks", "Tomb", 29.4f, 73.9f),
        new Point("EnergyCores", "Core1_Settlement", 163.4f, 74.9f),
        new Point("EnergyCores", "Core2_Shrine", 107.2f, 164.9f),
        new Point("EnergyCores", "Core3_SpiderNest", 213.1f, 107.6f),
        new Point("EnemySpawns", "Spiders_A", 209.4f, 104.5f),
        new Point("EnemySpawns", "Spiders_B", 102.5f, 190.5f),
        new Point("EnemySpawns", "Spiders_C", 175.6f, 88.2f),
        new Point("EnemySpawns", "Spiders_D", 98.8f, 137.3f),
        new Point("EnemySpawns", "Miners_A", 186.9f, 180.2f),
        new Point("EnemySpawns", "Miners_B", 200.0f, 194.5f),
        new Point("EnemySpawns", "Miners_C", 206.6f, 199.7f),
        new Point("EnemySpawns", "Guards_A", 57.5f, 90.2f),
        new Point("EnemySpawns", "Guards_B", 42.5f, 80.0f),
        new Point("EnemySpawns", "Guards_C", 29.4f, 73.9f),
        new Point("Resources", "Metal_1", 177.5f, 176.1f),
        new Point("Resources", "Metal_2", 201.9f, 176.1f),
        new Point("Resources", "Metal_3", 192.5f, 200.7f),
        new Point("Resources", "Metal_4", 175.6f, 192.5f),
        new Point("Resources", "Diamond_1", 55.6f, 75.9f),
        new Point("Resources", "Diamond_2", 38.8f, 90.2f),
        new Point("Resources", "Diamond_3", 23.8f, 84.1f),
        new Point("Animals", "Deer_1", 183.1f, 51.4f),
        new Point("Animals", "Deer_2", 145.6f, 47.3f),
        new Point("Animals", "Deer_3", 136.3f, 182.3f),
        new Point("Animals", "Goat_1", 162.5f, 190.5f),
        new Point("Animals", "Goat_2", 220.6f, 153.6f),
        new Point("MineFeatures", "Cave_Crystal", 209.4f, 201.7f),
        new Point("MineFeatures", "Cave_West", 171.9f, 200.7f),
        new Point("MineFeatures", "Cave_East", 224.4f, 172.0f),
        new Point("MineFeatures", "Cave_North", 192.5f, 208.9f),
        new Point("Signposts", "Sign_Spawn", 115.2f, 40.5f),
        new Point("Signposts", "Sign_Hub", 128.9f, 76.2f),
        new Point("Signposts", "Sign_North", 129.9f, 145.0f),
        new Point("Signposts", "Sign_Crossing", 87.4f, 88.4f),
        new Point("Signposts", "Sign_Ruins", 64.0f, 81.5f),
        new Point("Signposts", "Sign_Settlement", 172.9f, 61.0f),
        new Point("Signposts", "Sign_Nest", 199.2f, 99.1f),
    };

    public static readonly Sign[] Signs =
    {
        new Sign("Sign_Spawn", 115.2f, 40.5f, new[] { "Rift Portal", "Settlement" }, new[] { 21f, 56f }),
        new Sign("Sign_Hub", 128.9f, 76.2f, new[] { "Old Bridge", "Frozen Crossing", "Spider Nest", "Spawn" }, new[] { 14f, -62f, 52f, -160f }),
        new Sign("Sign_North", 129.9f, 145.0f, new[] { "Mine Entrance", "Lookout Hill", "Forest Shrine", "Old Bridge" }, new[] { 72f, -6f, -42f, 127f }),
        new Sign("Sign_Crossing", 87.4f, 88.4f, new[] { "Ancient Ruins", "Rift Portal" }, new[] { -98f, 91f }),
        new Sign("Sign_Ruins", 64.0f, 81.5f, new[] { "Ancient Temple", "Frozen Crossing" }, new[] { -81f, 80f }),
        new Sign("Sign_Settlement", 172.9f, 61.0f, new[] { "Deer Meadow", "Settlement" }, new[] { 133f, -58f }),
        new Sign("Sign_Nest", 199.2f, 99.1f, new[] { "Spider Nest", "Deer Meadow", "Rift Portal" }, new[] { 62f, 178f, -85f }),
    };

    public static readonly Ore[] Ores =
    {
        new Ore("Metal_1", 177.5f, 176.1f, false),
        new Ore("Metal_2", 201.9f, 176.1f, false),
        new Ore("Metal_3", 192.5f, 200.7f, false),
        new Ore("Metal_4", 175.6f, 192.5f, false),
        new Ore("Diamond_1", 55.6f, 75.9f, true),
        new Ore("Diamond_2", 38.8f, 90.2f, true),
        new Ore("Diamond_3", 23.8f, 84.1f, true),
    };

    public static readonly Vector2 BridgePos = new Vector2(141.9f, 120.5f);
    public static readonly float BridgeYaw = -11.5f;
    public static readonly Vector2 WaterfallTop = new Vector2(199.6f, 165.9f);
    public static readonly Vector3 Pond = new Vector3(183.1f, 135.6f, 9.4f);

    // River centre line from source (waterfall) to exit, water surface height (m) and mesh half width (m).
    public static readonly Vector2[] River = { new Vector2(182.3f, 135.6f), new Vector2(180.2f, 133.9f), new Vector2(177.8f, 132.4f), new Vector2(175.4f, 131.0f), new Vector2(172.9f, 129.7f), new Vector2(170.3f, 128.6f), new Vector2(167.7f, 127.6f), new Vector2(165.0f, 126.6f), new Vector2(162.3f, 125.7f), new Vector2(159.7f, 124.9f), new Vector2(157.0f, 124.1f), new Vector2(154.3f, 123.4f), new Vector2(151.6f, 122.7f), new Vector2(148.9f, 122.0f), new Vector2(146.2f, 121.4f), new Vector2(143.5f, 120.8f), new Vector2(140.8f, 120.3f), new Vector2(138.1f, 119.7f), new Vector2(135.3f, 119.2f), new Vector2(132.6f, 118.7f), new Vector2(129.9f, 118.2f), new Vector2(127.1f, 117.7f), new Vector2(124.4f, 117.2f), new Vector2(121.7f, 116.6f), new Vector2(118.9f, 116.1f), new Vector2(116.3f, 115.5f), new Vector2(113.6f, 114.9f), new Vector2(110.9f, 114.3f), new Vector2(108.2f, 113.6f), new Vector2(105.6f, 112.8f), new Vector2(102.9f, 112.0f), new Vector2(100.3f, 111.0f), new Vector2(97.6f, 110.0f), new Vector2(94.9f, 108.8f), new Vector2(92.3f, 107.5f), new Vector2(89.8f, 106.1f), new Vector2(87.4f, 104.5f), new Vector2(85.3f, 102.7f), new Vector2(83.4f, 100.7f), new Vector2(81.9f, 98.5f), new Vector2(80.8f, 96.0f), new Vector2(80.0f, 93.4f), new Vector2(79.5f, 90.6f), new Vector2(79.2f, 87.8f), new Vector2(78.9f, 84.9f), new Vector2(78.7f, 82.0f), new Vector2(78.5f, 79.2f), new Vector2(78.3f, 76.5f), new Vector2(78.0f, 73.7f), new Vector2(77.7f, 71.0f), new Vector2(77.3f, 68.3f), new Vector2(76.8f, 65.5f), new Vector2(76.3f, 62.8f), new Vector2(75.6f, 60.1f), new Vector2(75.0f, 57.4f), new Vector2(74.3f, 54.7f), new Vector2(73.6f, 52.0f), new Vector2(72.9f, 49.3f), new Vector2(72.2f, 46.6f), new Vector2(71.5f, 43.9f), new Vector2(70.9f, 41.1f), new Vector2(70.3f, 38.4f), new Vector2(69.7f, 35.7f), new Vector2(69.3f, 33.0f), new Vector2(68.9f, 30.2f) };
    public static readonly float[] RiverWaterY = { 10.50f, 9.41f, 8.59f, 8.13f, 7.80f, 7.65f, 7.65f, 7.65f, 7.65f, 7.65f, 7.65f, 7.65f, 7.65f, 7.45f, 7.11f, 6.82f, 6.47f, 5.97f, 5.57f, 5.12f, 4.62f, 4.20f, 3.79f, 3.52f, 3.43f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f, 3.37f };
    public static readonly float[] RiverHalfWidths = { 5.64f, 5.64f, 5.63f, 5.63f, 5.62f, 5.63f, 5.63f, 5.63f, 5.62f, 5.59f, 5.54f, 5.50f, 5.46f, 5.45f, 5.45f, 5.46f, 5.48f, 5.49f, 5.50f, 5.50f, 5.50f, 5.51f, 5.51f, 5.51f, 5.51f, 5.51f, 5.52f, 5.55f, 5.58f, 5.61f, 5.63f, 5.65f, 5.66f, 5.66f, 5.68f, 5.70f, 5.72f, 5.74f, 5.75f, 5.74f, 5.72f, 5.69f, 5.67f, 5.66f, 5.66f, 5.67f, 5.68f, 5.69f, 5.68f, 5.65f, 5.61f, 5.57f, 5.53f, 5.49f, 5.46f, 5.45f, 5.44f, 5.45f, 5.46f, 5.49f, 5.51f, 5.52f, 5.53f, 5.53f, 5.53f };
    public const float RiverHalfWidth = 3.4f;
    public const float PondWaterY = 10.50f;

    // Playable boundary (closed loop) for invisible walls.
    public static readonly Vector2[] Boundary = { new Vector2(134.4f, 237.5f), new Vector2(145.3f, 236.6f), new Vector2(156.1f, 234.1f), new Vector2(166.6f, 230.5f), new Vector2(176.7f, 226.2f), new Vector2(186.7f, 221.6f), new Vector2(196.9f, 217.2f), new Vector2(207.1f, 212.8f), new Vector2(216.5f, 207.1f), new Vector2(224.2f, 199.4f), new Vector2(230.3f, 190.0f), new Vector2(234.7f, 179.6f), new Vector2(237.5f, 168.8f), new Vector2(238.5f, 157.7f), new Vector2(237.7f, 146.7f), new Vector2(234.8f, 136.0f), new Vector2(229.5f, 126.3f), new Vector2(222.2f, 117.9f), new Vector2(217.2f, 108.5f), new Vector2(215.6f, 97.5f), new Vector2(213.8f, 86.4f), new Vector2(210.3f, 75.9f), new Vector2(205.2f, 66.1f), new Vector2(199.1f, 56.8f), new Vector2(192.1f, 48.3f), new Vector2(184.1f, 40.8f), new Vector2(175.4f, 34.2f), new Vector2(166.2f, 28.0f), new Vector2(156.8f, 21.9f), new Vector2(147.0f, 17.0f), new Vector2(136.3f, 14.9f), new Vector2(125.1f, 15.4f), new Vector2(114.1f, 17.3f), new Vector2(103.5f, 20.2f), new Vector2(93.1f, 23.5f), new Vector2(82.4f, 27.3f), new Vector2(72.9f, 32.6f), new Vector2(66.0f, 40.9f), new Vector2(59.0f, 49.7f), new Vector2(49.9f, 56.1f), new Vector2(39.4f, 59.1f), new Vector2(28.7f, 61.9f), new Vector2(19.8f, 68.8f), new Vector2(17.0f, 79.6f), new Vector2(21.4f, 89.8f), new Vector2(30.9f, 95.4f), new Vector2(41.2f, 100.0f), new Vector2(51.2f, 104.3f), new Vector2(61.4f, 107.3f), new Vector2(72.9f, 108.8f), new Vector2(84.5f, 110.5f), new Vector2(89.5f, 118.8f), new Vector2(88.4f, 130.5f), new Vector2(85.2f, 140.9f), new Vector2(82.2f, 151.3f), new Vector2(80.4f, 162.3f), new Vector2(80.0f, 173.3f), new Vector2(80.9f, 184.2f), new Vector2(82.7f, 195.1f), new Vector2(84.9f, 206.2f), new Vector2(88.5f, 216.7f), new Vector2(95.2f, 225.0f), new Vector2(104.8f, 230.7f), new Vector2(115.4f, 234.7f), new Vector2(126.2f, 237.0f) };
}
