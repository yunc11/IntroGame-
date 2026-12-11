using UnityEngine;

[RequireComponent(typeof(Light))]
public class LightFlicker : MonoBehaviour
{
    public float amount = 0.25f;
    public float speed = 6f;
    private Light lt;
    private float baseIntensity, seed;

    private void Awake()
    {
        lt = GetComponent<Light>();
        baseIntensity = lt.intensity;
        seed = Random.value * 100f;
    }

    private void Update()
    {
        float n = Mathf.PerlinNoise(seed, Time.time * speed) - 0.5f;
        lt.intensity = baseIntensity * (1f + n * 2f * amount);
    }
}
