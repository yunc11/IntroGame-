using UnityEngine;


[RequireComponent(typeof(ParticleSystem))]
public class SnowWeather : MonoBehaviour
{
    public Texture2D snowMask;          // Mask_Snow.png (red = snow amount), must be Read/Write enabled
    public Terrain terrain;
    public float maxRate = 450f;        // flakes per second at full snow
    public float heightAboveCamera = 14f;
    public float fadeSpeed = 1.5f;

    private ParticleSystem ps;
    private Transform cam;
    private float current;

    private void Awake()
    {
        ps = GetComponent<ParticleSystem>();
        if (terrain == null) terrain = Terrain.activeTerrain;
    }

    private void LateUpdate()
    {
        if (cam == null)
        {
            if (Camera.main == null) return;
            cam = Camera.main.transform;
        }
        transform.position = cam.position + Vector3.up * heightAboveCamera;

        float target = 0f;
        if (snowMask != null && terrain != null && snowMask.isReadable)
        {
            Vector3 size = terrain.terrainData.size, o = terrain.transform.position;
            float u = (cam.position.x - o.x) / size.x, v = (cam.position.z - o.z) / size.z;
            target = snowMask.GetPixelBilinear(u, v).r;
        }
        current = Mathf.MoveTowards(current, target, fadeSpeed * Time.deltaTime);
        var em = ps.emission;
        em.rateOverTime = maxRate * current;
    }
}
