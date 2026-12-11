using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;


public class EnemySpawner : MonoBehaviour
{
    [System.Serializable]
    public class EnemyType
    {
        public string markerPrefix = "Spiders";
        public GameObject prefab;
        [Min(1)] public int perGroup = 3;
    }

    [SerializeField] private EnemyType[] types =
    {
        new EnemyType { markerPrefix = "Spiders", perGroup = 3 },
        new EnemyType { markerPrefix = "Miners", perGroup = 2 },
        new EnemyType { markerPrefix = "Guards", perGroup = 2 },
    };
    [SerializeField] private float groupSpread = 4f;
    [SerializeField] private float respawnDelay = 60f;
    [SerializeField] private float noRespawnNearPlayer = 35f;

    private class Slot
    {
        public GameObject prefab;
        public Vector3 point;
        public GameObject current;
        public float deadSince = -1f;
    }

    private readonly List<Slot> slots = new List<Slot>();
    private Transform player;
    private Terrain terrain;

    private void Start()
    {
        terrain = Terrain.activeTerrain;
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        BuildSlots();
        ResetAll();
    }

    private void BuildSlots()
    {
        Vector3 o = terrain != null ? terrain.transform.position : Vector3.zero;
        Vector3 s = terrain != null ? terrain.terrainData.size : Vector3.one * WorldLayoutData.MapSize;

        foreach (var m in WorldLayoutData.Markers)
        {
            if (m.group != "EnemySpawns") continue;
            foreach (var t in types)
            {
                if (t.prefab == null || !m.name.StartsWith(t.markerPrefix)) continue;
                Vector3 centre = new Vector3(o.x + m.pos.x * s.x / WorldLayoutData.MapSize, 0f,
                    o.z + m.pos.y * s.z / WorldLayoutData.MapSize);
                for (int i = 0; i < t.perGroup; i++)
                {
                    float a = i * Mathf.PI * 2f / t.perGroup;
                    Vector3 p = centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * groupSpread;
                    if (terrain != null) p.y = terrain.SampleHeight(p) + o.y;
                    if (NavMesh.SamplePosition(p, out NavMeshHit hit, 6f, NavMesh.AllAreas)) p = hit.position;
                    slots.Add(new Slot { prefab = t.prefab, point = p });
                }
            }
        }
        if (slots.Count == 0) Debug.LogWarning("EnemySpawner: no spawn slots - check prefabs are assigned.");
    }

    /// <summary>Removes all enemies and spawns every group fresh (use on death / level restart).</summary>
    public void ResetAll()
    {
        foreach (var slot in slots)
        {
            if (slot.current != null) Destroy(slot.current);
            Spawn(slot);
        }
    }

    private void Update()
    {
        foreach (var slot in slots)
        {
            if (slot.current != null) continue;
            if (slot.deadSince < 0f) slot.deadSince = Time.time;
            bool farFromPlayer = player == null || Vector3.Distance(player.position, slot.point) > noRespawnNearPlayer;
            if (Time.time - slot.deadSince >= respawnDelay && farFromPlayer) Spawn(slot);
        }
    }

    private void Spawn(Slot slot)
    {
        slot.current = Instantiate(slot.prefab, slot.point, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform);
        slot.deadSince = -1f;
    }
}
