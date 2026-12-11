using TMPro;
using UnityEngine;


[RequireComponent(typeof(SphereCollider))]
public class SafeZone : MonoBehaviour
{
    public static bool PlayerInside => insideCount > 0;
    private static int insideCount;

    [SerializeField] private string zoneName = "Safe Zone";
    [SerializeField] private Color glowColor = new Color(0.45f, 0.85f, 1f);
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.6f;
    [SerializeField] private float fadeSpeed = 2.5f;

    private LineRenderer ring, haze;
    private bool playerHere;
    private float alpha;
    private static TextMeshProUGUI banner;
    private static float bannerTimer;

    private void Reset() => GetComponent<SphereCollider>().isTrigger = true;

    private void Start()
    {
        GetComponent<SphereCollider>().isTrigger = true;
        float radius = GetComponent<SphereCollider>().radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.z);
        ring = BuildRing("Ring", radius, 0.35f);
        haze = BuildRing("Haze", radius - 0.8f, 1.6f);
        ApplyAlpha();
    }

    private void Update()
    {
        alpha = Mathf.MoveTowards(alpha, playerHere ? maxAlpha : 0f, Time.deltaTime * fadeSpeed);
        ApplyAlpha();

        if (banner != null && bannerTimer > 0f)
        {
            bannerTimer -= Time.deltaTime;
            banner.alpha = Mathf.Clamp01(bannerTimer);
        }
    }

    private void ApplyAlpha()
    {
        float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 2.5f);
        SetColor(ring, alpha * pulse);
        SetColor(haze, alpha * 0.25f * pulse);
        ring.enabled = haze.enabled = alpha > 0.001f;
    }

    private void SetColor(LineRenderer lr, float a)
    {
        Color c = new Color(glowColor.r, glowColor.g, glowColor.b, a);
        lr.startColor = lr.endColor = c;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || playerHere) return;
        playerHere = true;
        insideCount++;
        ShowBanner($"{zoneName}\n<size=60%>Enemies can't follow you here</size>");
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player") || !playerHere) return;
        playerHere = false;
        insideCount = Mathf.Max(0, insideCount - 1);
    }

    private void OnDisable()
    {
        if (playerHere) insideCount = Mathf.Max(0, insideCount - 1);
        playerHere = false;
    }

    // A loop of points hugging the terrain so the ring follows the ground.
    private LineRenderer BuildRing(string name, float radius, float width)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.loop = true;
        lr.widthMultiplier = width;
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.alignment = LineAlignment.TransformZ;
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);   // lie flat

        const int points = 72;
        lr.positionCount = points;
        Terrain t = Terrain.activeTerrain;
        for (int i = 0; i < points; i++)
        {
            float a = i * Mathf.PI * 2f / points;
            Vector3 p = transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
            p.y = (t != null ? t.SampleHeight(p) + t.transform.position.y : transform.position.y) + 0.12f;
            lr.SetPosition(i, p);
        }
        return lr;
    }

    private static void ShowBanner(string text)
    {
        if (banner == null)
        {
            var canvasGo = new GameObject("ZoneBanner");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120;
            var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(canvasGo.transform, false);
            banner = textGo.AddComponent<TextMeshProUGUI>();
            banner.alignment = TextAlignmentOptions.Center;
            banner.fontSize = 44;
            banner.color = new Color(0.75f, 0.92f, 1f);
            banner.outlineWidth = 0.2f;
            banner.outlineColor = Color.black;
            banner.raycastTarget = false;
            var rt = banner.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.75f);
            rt.sizeDelta = new Vector2(1000f, 140f);
        }
        banner.text = text;
        bannerTimer = 2.5f;
        banner.alpha = 1f;
    }
}
