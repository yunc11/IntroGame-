using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;


public class RiftPortal : MonoBehaviour
{
    public enum Slot { Core1 = 0, Core2 = 1, Core3 = 2, SunRelic = 3, FrostCrystal = 4 }

    [Header("Built automatically")]
    public GameObject[] slotItems = new GameObject[5];       // the item shown in each socket
    public Renderer[] slotGlows = new Renderer[5];           // the socket rim glow
    public Renderer[] runes;                                  // rune strips on the frame and platform
    public PortalFragment[] fragments;                        // broken ring sections
    public Transform portalSurface;
    public Light portalLight;
    public LineRenderer[] energyLines;
    public ParticleSystem sparks;

    [Header("Look")]
    public Color runeColor = new Color(0.25f, 0.95f, 1f);
    public float spinSpeed = 35f;

    [Header("Testing")]
    [Tooltip("In Play mode: P places the next item, O resets.")]
    public bool debugKeys = true;

    public bool IsActive { get; private set; }
    public event Action<Slot> OnItemPlaced;
    public event Action OnActivated;
    public UnityEvent onActivated;

    private readonly bool[] filled = new bool[5];
    private readonly List<Material> runeMats = new List<Material>();
    private float runeLevel;      // 0..1 brightness of the runes
    private Material surfaceMat;
    private Vector3 surfaceFullScale = Vector3.one;

    public bool IsFilled(Slot s) => filled[(int)s];
    public int FilledCount { get { int c = 0; foreach (bool f in filled) if (f) c++; return c; } }

    private void Awake()
    {
        if (runes != null)
            foreach (var r in runes)
                if (r != null) { var m = r.material; m.EnableKeyword("_EMISSION"); runeMats.Add(m); }
        if (portalSurface != null)
        {
            surfaceMat = portalSurface.GetComponent<Renderer>().material;
            surfaceFullScale = portalSurface.localScale;
        }
        ResetPortal();
    }

    private void Update()
    {
        if (debugKeys && Keyboard.current != null)
        {
            if (Keyboard.current.pKey.wasPressedThisFrame) PlaceNext();
            if (Keyboard.current.oKey.wasPressedThisFrame) ResetPortal();
        }

        // Runes pulse gently once lit.
        float pulse = IsActive ? 0.85f + 0.15f * Mathf.Sin(Time.time * 3f) : 1f;
        Color c = runeColor * (runeLevel * 2.2f * pulse);
        foreach (var m in runeMats) m.SetColor("_EmissionColor", c);
        for (int i = 0; i < slotGlows.Length; i++)
            if (slotGlows[i] != null)
                slotGlows[i].material.SetColor("_EmissionColor", filled[i] ? runeColor * 2f * pulse : Color.black);

        if (IsActive && portalSurface != null)
            portalSurface.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.Self);
    }

    /// <summary>Puts an item into its socket. Returns false if it was already there.</summary>
    public bool PlaceItem(Slot slot)
    {
        int i = (int)slot;
        if (filled[i] || IsActive) return false;
        filled[i] = true;

        if (slotItems[i] != null) StartCoroutine(PopIn(slotItems[i].transform));
        if (i <= 2) foreach (var f in fragments) if (f != null && f.restoredByCore == i) f.Restore();

        runeLevel = FilledCount / 5f * 0.6f;
        OnItemPlaced?.Invoke(slot);
        if (FilledCount == 5) StartCoroutine(ActivateRoutine());
        return true;
    }

    public void PlaceNext()
    {
        for (int i = 0; i < 5; i++)
            if (!filled[i]) { PlaceItem((Slot)i); return; }
    }

    [ContextMenu("Reset portal")]
    public void ResetPortal()
    {
        StopAllCoroutines();
        IsActive = false;
        for (int i = 0; i < 5; i++)
        {
            filled[i] = false;
            if (slotItems[i] != null) slotItems[i].SetActive(false);
        }
        if (fragments != null) foreach (var f in fragments) if (f != null) f.Break();
        runeLevel = 0f;
        if (portalSurface != null) { portalSurface.localScale = new Vector3(0.01f, surfaceFullScale.y, 0.01f); portalSurface.gameObject.SetActive(false); }
        if (portalLight != null) portalLight.intensity = 0f;
        if (energyLines != null) foreach (var l in energyLines) if (l != null) l.enabled = false;
        if (sparks != null) sparks.Stop();
    }

    [ContextMenu("Test: fill all and activate")]
    private void TestActivate() { for (int i = 0; i < 5; i++) PlaceItem((Slot)i); }

    private IEnumerator PopIn(Transform item)
    {
        Vector3 target = item.localScale;
        item.gameObject.SetActive(true);
        for (float t = 0f; t < 0.4f; t += Time.deltaTime)
        {
            float k = t / 0.4f;
            item.localScale = target * (k < 0.7f ? Mathf.Lerp(0f, 1.25f, k / 0.7f) : Mathf.Lerp(1.25f, 1f, (k - 0.7f) / 0.3f));
            yield return null;
        }
        item.localScale = target;
    }

    private IEnumerator ActivateRoutine()
    {
        yield return new WaitForSeconds(0.6f);

        // 1. Runes brighten around the frame.
        for (float t = 0f; t < 1.2f; t += Time.deltaTime) { runeLevel = Mathf.Lerp(0.6f, 1f, t / 1.2f); yield return null; }

        // 2. Energy flows from the sockets to the centre.
        if (energyLines != null) foreach (var l in energyLines) if (l != null) l.enabled = true;
        yield return new WaitForSeconds(0.5f);

        // 3. The centre opens into a swirling gateway.
        IsActive = true;
        if (sparks != null) sparks.Play();
        if (portalSurface != null)
        {
            portalSurface.gameObject.SetActive(true);
            Vector3 full = surfaceFullScale;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 1.5f);
                portalSurface.localScale = new Vector3(full.x * k + 0.01f, full.y, full.z * k + 0.01f);
                if (portalLight != null) portalLight.intensity = 3f * k;
                yield return null;
            }
            portalSurface.localScale = full;
        }
        OnActivated?.Invoke();
        onActivated?.Invoke();
    }
}
