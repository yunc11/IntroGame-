using UnityEngine;
using UnityEngine.SceneManagement;

public class DayNightLighting : MonoBehaviour
{
    private const string GameplaySceneName = "MainScene";

    [Header("References")]
    [SerializeField] private Light sun;

    [Header("Timing")]
    [Tooltip("Enable this while testing. Disable it when Aman's survival timer supplies the elapsed time.")]
    [SerializeField] private bool useStandaloneClock = true;
    [SerializeField, Min(1f)] private float dayDuration = 90f;
    [SerializeField, Min(1f)] private float nightDuration = 30f;
    [SerializeField, Min(0f)] private float transitionDuration = 5f;

    [Header("Sun")]
    [SerializeField] private Color daySunColor = new Color(1f, 0.95f, 0.84f);
    [SerializeField] private Color nightSunColor = new Color(0.35f, 0.45f, 0.7f);
    [SerializeField, Min(0f)] private float daySunIntensity = 1f;
    [SerializeField, Min(0f)] private float nightSunIntensity = 0.45f;
    [SerializeField] private float sunYaw = -30f;
    [Tooltip("Keeps the blue night light above the map like moonlight.")]
    [SerializeField, Range(0f, 180f)] private float nightLightPitch = 35f;

    [Header("Environment")]
    [SerializeField, Min(0f)] private float dayAmbientIntensity = 1f;
    [SerializeField, Min(0f)] private float nightAmbientIntensity = 0.65f;

    [Header("Sky")]
    [SerializeField] private Color daySkyTint = Color.white;
    [SerializeField] private Color nightSkyTint = new Color(0.08f, 0.12f, 0.25f);
    [SerializeField, Min(0f)] private float daySkyExposure = 1f;
    [SerializeField, Min(0f)] private float nightSkyExposure = 0.18f;

    private float cycleTime;
    private Light originalRenderSun;
    private Material originalSkybox;
    private Material runtimeSkybox;

    public float CycleDuration => dayDuration + nightDuration;
    public float CycleTime => cycleTime;
    public float CycleProgress => CycleDuration > 0f ? cycleTime / CycleDuration : 0f;
    public bool IsDay => cycleTime < dayDuration;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterForSceneLoads()
    {
        SceneManager.sceneLoaded -= CreateManagerForGameplayScene;
        SceneManager.sceneLoaded += CreateManagerForGameplayScene;
    }

    private static void CreateManagerForGameplayScene(Scene scene, LoadSceneMode loadMode)
    {
        if (scene.name != GameplaySceneName)
            return;

        if (Object.FindFirstObjectByType<DayNightLighting>() != null)
            return;

        GameObject manager = new GameObject("DayNightManager");
        manager.AddComponent<DayNightLighting>();
    }

    private void Awake()
    {
        originalRenderSun = RenderSettings.sun;

        if (sun == null)
            sun = originalRenderSun;

        if (sun == null)
            sun = FindDirectionalLight();

        if (sun != null)
            RenderSettings.sun = sun;

        CreateRuntimeSkybox();
        ApplyLighting();
    }

    private void OnDestroy()
    {
        if (RenderSettings.sun == sun)
            RenderSettings.sun = originalRenderSun;

        if (runtimeSkybox == null)
            return;

        if (RenderSettings.skybox == runtimeSkybox)
            RenderSettings.skybox = originalSkybox;

        Destroy(runtimeSkybox);
    }

    private void Update()
    {
        if (!useStandaloneClock)
            return;

        SetElapsedTime(cycleTime + Time.deltaTime);
    }

    // Aman's survival progression system can call this method with its shared timer.
    public void SetElapsedTime(float totalElapsedSeconds)
    {
        cycleTime = Mathf.Repeat(totalElapsedSeconds, CycleDuration);
        ApplyLighting();
    }

    private void ApplyLighting()
    {
        float daylightStrength = CalculateDaylightStrength();

        if (sun != null)
        {
            sun.color = Color.Lerp(nightSunColor, daySunColor, daylightStrength);
            sun.intensity = Mathf.Lerp(nightSunIntensity, daySunIntensity, daylightStrength);
            sun.transform.rotation = Quaternion.Euler(CalculateSunAngle(), sunYaw, 0f);
        }

        RenderSettings.ambientIntensity = Mathf.Lerp(
            nightAmbientIntensity,
            dayAmbientIntensity,
            daylightStrength
        );

        ApplySkyLighting(daylightStrength);
    }

    private void CreateRuntimeSkybox()
    {
        originalSkybox = RenderSettings.skybox;

        if (originalSkybox == null)
            return;

        // Work on a runtime copy so the project's original skybox asset is never modified.
        runtimeSkybox = new Material(originalSkybox);
        runtimeSkybox.name = originalSkybox.name + " (Day Night Runtime)";
        RenderSettings.skybox = runtimeSkybox;
    }

    private Light FindDirectionalLight()
    {
        Light[] sceneLights = FindObjectsByType<Light>(FindObjectsSortMode.None);

        foreach (Light sceneLight in sceneLights)
        {
            if (sceneLight.type == LightType.Directional)
                return sceneLight;
        }

        Debug.LogWarning("DayNightLighting: no Directional Light found in the scene.");
        return null;
    }

    private void ApplySkyLighting(float daylightStrength)
    {
        if (runtimeSkybox == null)
            return;

        Color skyTint = Color.Lerp(nightSkyTint, daySkyTint, daylightStrength);
        float skyExposure = Mathf.Lerp(nightSkyExposure, daySkyExposure, daylightStrength);

        // Unity's Procedural and Cubemap skybox shaders use different tint names.
        if (runtimeSkybox.HasProperty("_SkyTint"))
            runtimeSkybox.SetColor("_SkyTint", skyTint);

        if (runtimeSkybox.HasProperty("_Tint"))
            runtimeSkybox.SetColor("_Tint", skyTint);

        if (runtimeSkybox.HasProperty("_Exposure"))
            runtimeSkybox.SetFloat("_Exposure", skyExposure);
    }

    private float CalculateDaylightStrength()
    {
        float safeTransition = Mathf.Min(
            transitionDuration,
            Mathf.Min(dayDuration, nightDuration) * 0.5f
        );

        if (safeTransition <= 0f)
            return IsDay ? 1f : 0f;

        // Fade from night to day at the beginning of a new cycle.
        if (cycleTime < safeTransition)
            return Mathf.SmoothStep(0f, 1f, cycleTime / safeTransition);

        float duskStart = dayDuration - safeTransition;
        float duskEnd = dayDuration + safeTransition;

        // Keep full daylight between the dawn and dusk transitions.
        if (cycleTime < duskStart)
            return 1f;

        // Fade into night across the day/night boundary.
        if (cycleTime < duskEnd)
        {
            float duskProgress = (cycleTime - duskStart) / (duskEnd - duskStart);
            return Mathf.SmoothStep(1f, 0f, duskProgress);
        }

        return 0f;
    }

    private float CalculateSunAngle()
    {
        if (IsDay)
        {
            float dayProgress = dayDuration > 0f ? cycleTime / dayDuration : 0f;
            return Mathf.Lerp(10f, 170f, dayProgress);
        }

        // Use the same directional light as a dim blue moon during the night.
        // Keeping it above the map prevents completely black surfaces.
        return nightLightPitch;
    }
}
