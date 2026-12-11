using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;


[RequireComponent(typeof(EnemyHealth))]
public class EnemyFeedback : MonoBehaviour
{
    [SerializeField] private float headHeight = 1.6f;
    [SerializeField] private Color glowColor = new Color(0.3f, 1f, 0.5f);
    [Tooltip("Renderers that glow (eyes etc.). Empty = none.")]
    [SerializeField] private Renderer[] glowRenderers;

    private EnemyHealth health;
    private Renderer[] renderers;
    private readonly List<Material> materials = new List<Material>();
    private readonly List<Color> baseColors = new List<Color>();
    private Transform barRoot, barFill;
    private TextMeshPro alertText;
    private Camera cam;
    private float barVisibleUntil;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        var ai = GetComponent<EnemyAI>();
        if (ai != null && ai.Stats != null) glowColor = ai.Stats.glowColor;

        renderers = GetComponentsInChildren<Renderer>();
        foreach (var r in renderers)
            foreach (var m in r.materials)   // instanced so each enemy flashes on its own
            {
                materials.Add(m);
                baseColors.Add(m.HasProperty("_Color") ? m.color : Color.white);
            }
        SetGlow(1f);
    }

    private void Start()
    {
        cam = Camera.main;
        health.OnDamaged += HandleDamaged;
        health.OnDied += HandleDied;
        BuildHealthBar();
        BuildAlert();
    }

    private void OnDestroy()
    {
        if (health == null) return;
        health.OnDamaged -= HandleDamaged;
        health.OnDied -= HandleDied;
    }

    private void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        Quaternion face = Quaternion.LookRotation(barRoot.position - cam.transform.position);
        barRoot.rotation = face;
        alertText.transform.rotation = face;
        barRoot.gameObject.SetActive(!health.IsDead && Time.time < barVisibleUntil);
    }

    // ---------------------------------------------------------------- public
    public void ShowAlert() => StartCoroutine(AlertRoutine());

    public void ShowWindup(float duration) => StartCoroutine(WindupRoutine(duration));

    // ---------------------------------------------------------------- events
    private void HandleDamaged(int amount, Vector3 from)
    {
        barVisibleUntil = Time.time + 4f;
        barFill.localScale = new Vector3(Mathf.Max(0.001f, health.Fraction), 1f, 1f);
        barFill.localPosition = new Vector3(-(1f - health.Fraction) * 0.5f, 0f, -0.01f);
        StartCoroutine(HitFlash());
        SpawnDamageNumber(amount);
    }

    private void HandleDied() => StartCoroutine(DeathRoutine());

    // ------------------------------------------------------------- routines
    private IEnumerator AlertRoutine()
    {
        alertText.gameObject.SetActive(true);
        Vector3 basePos = alertText.transform.localPosition;
        for (float t = 0f; t < 0.9f; t += Time.deltaTime)
        {
            float pop = t < 0.15f ? Mathf.Lerp(0.3f, 1.3f, t / 0.15f) : Mathf.Lerp(1.3f, 1f, (t - 0.15f) / 0.2f);
            alertText.transform.localScale = Vector3.one * pop;
            alertText.transform.localPosition = basePos + Vector3.up * Mathf.Sin(t * 12f) * 0.05f;
            yield return null;
        }
        alertText.transform.localPosition = basePos;
        alertText.gameObject.SetActive(false);
    }

    private IEnumerator WindupRoutine(float duration)
    {
        Vector3 baseScale = transform.localScale;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float k = t / Mathf.Max(0.01f, duration);
            SetGlow(1f + 3f * k);
            transform.localScale = baseScale * (1f + 0.08f * Mathf.Sin(k * Mathf.PI));
            yield return null;
        }
        transform.localScale = baseScale;
        SetGlow(1f);
    }

    private IEnumerator HitFlash()
    {
        for (int i = 0; i < materials.Count; i++)
            if (materials[i].HasProperty("_Color")) materials[i].color = Color.Lerp(baseColors[i], Color.white, 0.8f);
        yield return new WaitForSeconds(0.08f);
        for (int i = 0; i < materials.Count; i++)
            if (materials[i].HasProperty("_Color")) materials[i].color = baseColors[i];
    }

    private IEnumerator DeathRoutine()
    {
        Vector3 start = transform.localScale;
        Vector3 pos = transform.position;
        for (float t = 0f; t < 1f; t += Time.deltaTime)
        {
            transform.localScale = start * Mathf.Lerp(1f, 0.2f, t);
            transform.position = pos + Vector3.down * t * 0.6f;
            SetGlow(Mathf.Lerp(1f, 0f, t));
            yield return null;
        }
    }

    // ---------------------------------------------------------------- helpers
    private void SetGlow(float intensity)
    {
        if (glowRenderers == null) return;
        foreach (var r in glowRenderers)
        {
            if (r == null) continue;
            var m = r.material;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", glowColor * intensity);
        }
    }

    private void BuildHealthBar()
    {
        barRoot = new GameObject("HealthBar").transform;
        barRoot.SetParent(transform, false);
        barRoot.localPosition = Vector3.up * (headHeight + 0.35f);

        var bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(bg.GetComponent<Collider>());
        bg.transform.SetParent(barRoot, false);
        bg.transform.localScale = new Vector3(1.1f, 0.16f, 1f);
        bg.GetComponent<Renderer>().material = UnlitMaterial(new Color(0.05f, 0.05f, 0.05f, 0.85f));

        var fill = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(fill.GetComponent<Collider>());
        fill.transform.SetParent(barRoot, false);
        barFill = fill.transform;
        barFill.localScale = new Vector3(1f, 1f, 1f);
        barFill.localPosition = new Vector3(0f, 0f, -0.01f);
        // Scale the fill inside a holder sized like the bar.
        var holder = new GameObject("Fill").transform;
        holder.SetParent(barRoot, false);
        holder.localScale = new Vector3(1f, 0.11f, 1f);
        holder.localPosition = new Vector3(0f, 0f, -0.01f);
        fill.transform.SetParent(holder, false);
        fill.GetComponent<Renderer>().material = UnlitMaterial(glowColor);
        barRoot.gameObject.SetActive(false);
    }

    private void BuildAlert()
    {
        var go = new GameObject("Alert");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.up * (headHeight + 0.9f);
        alertText = go.AddComponent<TextMeshPro>();
        alertText.text = "!";
        alertText.fontSize = 9;
        alertText.fontStyle = FontStyles.Bold;
        alertText.alignment = TextAlignmentOptions.Center;
        alertText.color = new Color(1f, 0.85f, 0.1f);
        alertText.outlineWidth = 0.25f;
        alertText.outlineColor = Color.black;
        go.SetActive(false);
    }

    private void SpawnDamageNumber(int amount)
    {
        var go = new GameObject("DamageNumber");
        go.transform.position = transform.position + Vector3.up * (headHeight + 0.2f) + Random.insideUnitSphere * 0.3f;
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = amount.ToString();
        tmp.fontSize = 5;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.outlineWidth = 0.3f;
        tmp.outlineColor = Color.black;
        go.AddComponent<FloatingText>();
    }

    private static Material UnlitMaterial(Color c)
    {
        var shader = Shader.Find("Unlit/Color") ?? Shader.Find("Standard");
        return new Material(shader) { color = c };
    }
}

/// <summary>Floats a damage number upwards, faces the camera, fades and removes it.</summary>
public class FloatingText : MonoBehaviour
{
    private TextMeshPro tmp;
    private float life;

    private void Awake() => tmp = GetComponent<TextMeshPro>();

    private void Update()
    {
        life += Time.deltaTime;
        transform.position += Vector3.up * Time.deltaTime * 1.2f;
        if (Camera.main != null)
            transform.rotation = Quaternion.LookRotation(transform.position - Camera.main.transform.position);
        if (tmp != null) tmp.alpha = Mathf.Clamp01(1.2f - life);
        if (life > 1.2f) Destroy(gameObject);
    }
}
