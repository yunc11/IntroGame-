using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public enum QuestItemType { EnergyCore, FrostCrystal, SunRelic }


public class QuestItem : MonoBehaviour
{
    [Header("Item")]
    public QuestItemType type = QuestItemType.EnergyCore;
    public string displayName = "Energy Core";
    [Tooltip("Aman's item asset, so the item appears in the inventory/hotbar.")]
    public ItemDefinition inventoryItem;
    [Tooltip("How many of this type exist in the level (used in the '1/3' message).")]
    public int totalInLevel = 3;

    [Header("Interaction")]
    public float interactRadius = 3f;

    [Header("Parts (set by the builder)")]
    public Transform floater;            // everything that bobs
    public Transform spinner;            // spins around Y
    public Transform[] rings;            // turn on their own axes
    public Renderer[] glowRenderers;     // emission pulses
    public Light glowLight;
    public ParticleSystem idleParticles;
    public ParticleSystem collectBurst;
    public GameObject keyMarker;         // the floating [E]
    public LineRenderer beacon;
    public Renderer[] pedestalRunes;     // dim after collection
    public AudioSource hum;
    public AudioClip collectClip;

    [Header("Animation")]
    public float bobHeight = 0.12f, bobSpeed = 1.6f, spinSpeed = 35f, ringSpeed = 70f;
    public float pulseSpeed = 2.2f, pulseAmount = 0.35f;

    // Collected counts for this play session. Enemy detection reads EnergyCore.
    private static readonly Dictionary<QuestItemType, int> collected = new Dictionary<QuestItemType, int>();
    public static event Action<QuestItemType, int> OnCollected;
    public static int Count(QuestItemType t) => collected.TryGetValue(t, out int n) ? n : 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        collected.Clear();
        OnCollected = null;
        // Reloading the scene (death restarts the level) starts the counts again.
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= ClearOnLoad;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += ClearOnLoad;
    }

    private static void ClearOnLoad(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) => collected.Clear();

    private Transform player;
    private Vector3 floaterBase;
    private Color[] baseEmission;
    private float baseLightIntensity, markerAlpha;
    private bool taken;
    private TMPro.TMP_Text markerText;

    private void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        if (floater != null) floaterBase = floater.localPosition;
        if (glowLight != null) baseLightIntensity = glowLight.intensity;

        baseEmission = new Color[glowRenderers != null ? glowRenderers.Length : 0];
        for (int i = 0; i < baseEmission.Length; i++)
            if (glowRenderers[i] != null) baseEmission[i] = glowRenderers[i].material.GetColor("_EmissionColor");

        if (keyMarker != null)
        {
            markerText = keyMarker.GetComponentInChildren<TMPro.TMP_Text>();
            keyMarker.SetActive(false);
        }
        if (hum != null) hum.time = UnityEngine.Random.Range(0f, hum.clip != null ? hum.clip.length : 0f);
    }

    private void Update()
    {
        if (taken) return;
        Animate();

        if (player == null) return;
        Vector3 d = player.position - transform.position; d.y = 0f;
        bool near = d.magnitude <= interactRadius;

        // Floating [E] fades in when close and faces the camera.
        markerAlpha = Mathf.MoveTowards(markerAlpha, near ? 1f : 0f, Time.deltaTime * 4f);
        if (keyMarker != null)
        {
            keyMarker.SetActive(markerAlpha > 0.01f);
            if (markerText != null) markerText.alpha = markerAlpha;
            if (Camera.main != null) keyMarker.transform.rotation = Camera.main.transform.rotation;
        }

        if (!near) return;
        InteractionPrompt.Show($"Collect {displayName}", this);
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame && InteractionPrompt.IsOwner(this))
            StartCoroutine(Collect());
    }

    private void Animate()
    {
        float t = Time.time;
        if (floater != null) floater.localPosition = floaterBase + Vector3.up * Mathf.Sin(t * bobSpeed) * bobHeight;
        if (spinner != null) spinner.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.Self);
        if (rings != null)
            for (int i = 0; i < rings.Length; i++)
                if (rings[i] != null) rings[i].Rotate(i % 2 == 0 ? Vector3.right : Vector3.forward, ringSpeed * (1f + 0.3f * i) * Time.deltaTime, Space.Self);

        float pulse = 1f + Mathf.Sin(t * pulseSpeed) * pulseAmount;
        for (int i = 0; i < baseEmission.Length; i++)
            if (glowRenderers[i] != null) glowRenderers[i].material.SetColor("_EmissionColor", baseEmission[i] * pulse);
        if (glowLight != null) glowLight.intensity = baseLightIntensity * (0.85f + 0.15f * pulse);
    }

    private IEnumerator Collect()
    {
        taken = true;
        if (keyMarker != null) keyMarker.SetActive(false);
        if (idleParticles != null) idleParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        if (collectBurst != null) collectBurst.Play();
        if (collectClip != null) PlayCollectSound();

        // Flash, then the item shrinks and flies into the player.
        Vector3 start = floater.position;
        Vector3 startScale = floater.localScale;
        float startLight = glowLight != null ? glowLight.intensity : 0f;
        for (float k = 0f; k < 1f; k += Time.deltaTime / 0.55f)
        {
            float e = k * k;
            Vector3 target = player != null ? player.position + Vector3.up * 1.1f : start;
            floater.position = Vector3.Lerp(start, target, e) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.6f;
            floater.localScale = startScale * Mathf.Lerp(1.15f, 0.05f, e);
            if (glowLight != null) glowLight.intensity = Mathf.Lerp(startLight * 4f, 0f, k);
            if (hum != null) hum.volume *= 0.9f;
            if (beacon != null) beacon.widthMultiplier = Mathf.Lerp(1f, 0f, k);
            yield return null;
        }
        floater.gameObject.SetActive(false);
        if (hum != null) hum.Stop();
        if (beacon != null) beacon.enabled = false;
        if (glowLight != null) glowLight.enabled = false;
        if (pedestalRunes != null)
            foreach (var r in pedestalRunes) if (r != null) r.material.SetColor("_EmissionColor", r.material.GetColor("_EmissionColor") * 0.15f);

        // Add to the inventory so it shows in the hotbar.
        collected[type] = Count(type) + 1;
        bool stored = true;
        if (inventoryItem != null)
        {
            var inv = player != null ? player.GetComponentInParent<ItemInventory>() : null;
            if (inv == null) inv = FindFirstObjectByType<ItemInventory>();
            stored = inv != null && inv.TryAdd(inventoryItem, 1);
            if (!stored) Debug.LogWarning($"{displayName}: could not add to the inventory (full or missing). It still counts as collected.");
        }
        string countText = totalInLevel > 1 ? $"  {Count(type)}/{totalInLevel}" : "";
        InteractionPrompt.Notify($"{displayName} collected{countText}");
        OnCollected?.Invoke(type, Count(type));

        yield return new WaitForSeconds(2.5f);
        if (collectBurst != null) collectBurst.gameObject.SetActive(false);
        enabled = false;
    }

    private void PlayCollectSound()
    {
        // 2D so it is clearly heard as "you got it", not as a sound from the world.
        var go = new GameObject("CollectSound");
        var src = go.AddComponent<AudioSource>();
        src.clip = collectClip; src.spatialBlend = 0f; src.volume = 0.5f;
        src.Play();
        Destroy(go, collectClip.length + 0.1f);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactRadius);
    }
}
