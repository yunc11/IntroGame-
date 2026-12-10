using UnityEngine;

public static class WorldLayoutData
{
    public const float MapSize = 250f;

    public struct Point { public string group, name; public Vector2 pos;
        public Point(string g, string n, float x, float z) { group = g; name = n; pos = new Vector2(x, z); } }

    public struct Sign { public string name; public Vector2 pos; public string[] lines;
        public Sign(string n, float x, float z, params string[] l) { name = n; pos = new Vector2(x, z); lines = l; } }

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
        new Point("Landmarks", "MineCamp", 188.8f, 186.4f),
        new Point("Landmarks", "CrystalCave", 211.2f, 200.7f),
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
        new Point("EnemySpawns", "Miners_A", 188.8f, 186.4f),
        new Point("EnemySpawns", "Miners_B", 175.6f, 172.0f),
        new Point("EnemySpawns", "Miners_C", 209.4f, 199.7f),
        new Point("EnemySpawns", "Guards_A", 57.5f, 90.2f),
        new Point("EnemySpawns", "Guards_B", 42.5f, 80.0f),
        new Point("EnemySpawns", "Guards_C", 29.4f, 73.9f),
        new Point("Resources", "Metal_1", 181.2f, 182.3f),
        new Point("Resources", "Metal_2", 196.2f, 176.1f),
        new Point("Resources", "Metal_3", 200.0f, 192.5f),
        new Point("Resources", "Metal_4", 183.1f, 194.5f),
        new Point("Resources", "Diamond_1", 55.6f, 75.9f),
        new Point("Resources", "Diamond_2", 38.8f, 90.2f),
        new Point("Resources", "Diamond_3", 23.8f, 84.1f),
        new Point("Animals", "Deer_1", 183.1f, 51.4f),
        new Point("Animals", "Deer_2", 145.6f, 47.3f),
        new Point("Animals", "Deer_3", 136.3f, 182.3f),
        new Point("Animals", "Goat_1", 162.5f, 190.5f),
        new Point("Animals", "Goat_2", 220.6f, 153.6f),
        new Point("Signposts", "Sign_Spawn", 119.8f, 41.1f),
        new Point("Signposts", "Sign_Hub", 132.5f, 84.1f),
        new Point("Signposts", "Sign_North", 135.3f, 143.4f),
        new Point("Signposts", "Sign_Crossing", 87.5f, 88.2f),
        new Point("Signposts", "Sign_Settlement", 164.4f, 63.6f),
        new Point("Signposts", "Sign_Nest", 201.9f, 100.5f),
    };

    public static readonly Sign[] Signs =
    {
        new Sign("Sign_Spawn", 119.8f, 41.1f, "^ Rift Site", "> Settlement"),
        new Sign("Sign_Hub", 132.5f, 84.1f, "^ Old Bridge", "< Frozen Crossing", "> Spider Nest", "v Spawn"),
        new Sign("Sign_North", 135.3f, 143.4f, "^ Lookout Hill", "< Forest Shrine", "> Mine Entrance"),
        new Sign("Sign_Crossing", 87.5f, 88.2f, "< Ancient Ruins", "> Rift Site"),
        new Sign("Sign_Settlement", 164.4f, 63.6f, "> Deer Meadow", "< Spawn"),
        new Sign("Sign_Nest", 201.9f, 100.5f, "v Deer Meadow", "< Rift Site"),
    };

    public static readonly Ore[] Ores =
    {
        new Ore("Metal_1", 181.2f, 182.3f, false),
        new Ore("Metal_2", 196.2f, 176.1f, false),
        new Ore("Metal_3", 200.0f, 192.5f, false),
        new Ore("Metal_4", 183.1f, 194.5f, false),
        new Ore("Diamond_1", 55.6f, 75.9f, true),
        new Ore("Diamond_2", 38.8f, 90.2f, true),
        new Ore("Diamond_3", 23.8f, 84.1f, true),
    };

    public static readonly Vector2 BridgePos = new Vector2(141.9f, 120.5f);
    public static readonly float BridgeYaw = -11.5f;
    public static readonly Vector2 WaterfallTop = new Vector2(199.6f, 165.9f);
    public static readonly Vector3 Pond = new Vector3(183.1f, 135.6f, 9.4f);

    // River centre line from source (waterfall) to exit, with its half width in metres.
    public static readonly Vector2[] River = { new Vector2(201.9f, 172.0f), new Vector2(200.3f, 168.5f), new Vector2(198.8f, 164.7f), new Vector2(197.3f, 160.8f), new Vector2(195.7f, 156.8f), new Vector2(194.0f, 152.9f), new Vector2(192.2f, 148.9f), new Vector2(190.2f, 145.2f), new Vector2(187.9f, 141.7f), new Vector2(185.3f, 138.4f), new Vector2(182.3f, 135.6f), new Vector2(179.0f, 133.1f), new Vector2(175.4f, 131.0f), new Vector2(171.6f, 129.2f), new Vector2(167.7f, 127.6f), new Vector2(163.7f, 126.1f), new Vector2(159.7f, 124.9f), new Vector2(155.7f, 123.7f), new Vector2(151.6f, 122.7f), new Vector2(147.6f, 121.7f), new Vector2(143.5f, 120.8f), new Vector2(139.4f, 120.0f), new Vector2(135.3f, 119.2f), new Vector2(131.2f, 118.5f), new Vector2(127.1f, 117.7f), new Vector2(123.0f, 116.9f), new Vector2(118.9f, 116.1f), new Vector2(114.9f, 115.2f), new Vector2(110.9f, 114.3f), new Vector2(106.9f, 113.2f), new Vector2(102.9f, 112.0f), new Vector2(98.9f, 110.5f), new Vector2(94.9f, 108.8f), new Vector2(91.0f, 106.8f), new Vector2(87.4f, 104.5f), new Vector2(84.3f, 101.7f), new Vector2(81.9f, 98.5f), new Vector2(80.4f, 94.7f), new Vector2(79.5f, 90.6f), new Vector2(79.0f, 86.3f), new Vector2(78.7f, 82.0f), new Vector2(78.4f, 77.8f), new Vector2(78.0f, 73.7f), new Vector2(77.5f, 69.6f), new Vector2(76.8f, 65.5f), new Vector2(76.0f, 61.5f), new Vector2(75.0f, 57.4f), new Vector2(74.0f, 53.4f), new Vector2(72.9f, 49.3f), new Vector2(71.8f, 45.2f), new Vector2(70.9f, 41.1f), new Vector2(70.0f, 37.1f), new Vector2(69.3f, 33.0f), new Vector2(68.8f, 28.9f) };
    public const float RiverHalfWidth = 3.4f;

    // Playable boundary (closed loop) for invisible walls.
    public static readonly Vector2[] Boundary = { new Vector2(134.4f, 237.5f), new Vector2(145.3f, 236.6f), new Vector2(156.1f, 234.1f), new Vector2(166.6f, 230.5f), new Vector2(176.7f, 226.2f), new Vector2(186.7f, 221.6f), new Vector2(196.9f, 217.2f), new Vector2(207.1f, 212.8f), new Vector2(216.5f, 207.1f), new Vector2(224.2f, 199.4f), new Vector2(230.3f, 190.0f), new Vector2(234.7f, 179.6f), new Vector2(237.5f, 168.8f), new Vector2(238.5f, 157.7f), new Vector2(237.7f, 146.7f), new Vector2(234.8f, 136.0f), new Vector2(229.5f, 126.3f), new Vector2(222.2f, 117.9f), new Vector2(217.2f, 108.5f), new Vector2(215.6f, 97.5f), new Vector2(213.8f, 86.4f), new Vector2(210.3f, 75.9f), new Vector2(205.2f, 66.1f), new Vector2(199.1f, 56.8f), new Vector2(192.1f, 48.3f), new Vector2(184.1f, 40.8f), new Vector2(175.4f, 34.2f), new Vector2(166.2f, 28.0f), new Vector2(156.8f, 21.9f), new Vector2(147.0f, 17.0f), new Vector2(136.3f, 14.9f), new Vector2(125.1f, 15.4f), new Vector2(114.1f, 17.3f), new Vector2(103.5f, 20.2f), new Vector2(93.1f, 23.5f), new Vector2(82.4f, 27.3f), new Vector2(72.9f, 32.6f), new Vector2(66.0f, 40.9f), new Vector2(59.0f, 49.7f), new Vector2(49.9f, 56.1f), new Vector2(39.4f, 59.1f), new Vector2(28.7f, 61.9f), new Vector2(19.8f, 68.8f), new Vector2(17.0f, 79.6f), new Vector2(21.4f, 89.8f), new Vector2(30.9f, 95.4f), new Vector2(41.2f, 100.0f), new Vector2(51.2f, 104.3f), new Vector2(61.4f, 107.3f), new Vector2(72.9f, 108.8f), new Vector2(84.5f, 110.5f), new Vector2(89.5f, 118.8f), new Vector2(88.4f, 130.5f), new Vector2(85.2f, 140.9f), new Vector2(82.2f, 151.3f), new Vector2(80.4f, 162.3f), new Vector2(80.0f, 173.3f), new Vector2(80.9f, 184.2f), new Vector2(82.7f, 195.1f), new Vector2(84.9f, 206.2f), new Vector2(88.5f, 216.7f), new Vector2(95.2f, 225.0f), new Vector2(104.8f, 230.7f), new Vector2(115.4f, 234.7f), new Vector2(126.2f, 237.0f) };
}
