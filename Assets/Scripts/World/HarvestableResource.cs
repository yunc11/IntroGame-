using System.Collections;
using UnityEngine;
using UnityEngine.Events;


public class HarvestableResource : MonoBehaviour
{
    [Tooltip("Matches the inventory item name, e.g. Wood, Metal, Diamond, Stone.")]
    public string resourceName = "Wood";
    public int amountPerHarvest = 2;
    public int hitsToHarvest = 4;
    public float respawnSeconds = 90f;

    [Tooltip("Fires when fully harvested: (resource name, amount).")]
    public UnityEvent<string, int> OnHarvested;
    [Tooltip("Fires on every hit (good for sounds/particles).")]
    public UnityEvent OnHit;

    public bool IsAvailable { get; private set; } = true;

    private int hitsLeft;
    private Renderer[] renderers;
    private Collider[] colliders;
    private Vector3 basePosition;

    private void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>();
        colliders = GetComponentsInChildren<Collider>();
        basePosition = transform.position;
        hitsLeft = hitsToHarvest;
    }

    /// <summary>Hit the resource once. Returns true if this hit harvested it.</summary>
    public bool Hit()
    {
        if (!IsAvailable) return false;

        OnHit?.Invoke();
        StartCoroutine(Shake());

        hitsLeft--;
        if (hitsLeft > 0) return false;

        OnHarvested?.Invoke(resourceName, amountPerHarvest);
        StartCoroutine(RespawnRoutine());
        return true;
    }

    private IEnumerator Shake()
    {
        for (float t = 0f; t < 0.15f; t += Time.deltaTime)
        {
            transform.position = basePosition + Random.insideUnitSphere * 0.05f;
            yield return null;
        }
        transform.position = basePosition;
    }

    private IEnumerator RespawnRoutine()
    {
        SetVisible(false);
        yield return new WaitForSeconds(respawnSeconds);
        hitsLeft = hitsToHarvest;
        SetVisible(true);
    }

    private void SetVisible(bool visible)
    {
        IsAvailable = visible;
        foreach (var r in renderers) r.enabled = visible;
        foreach (var c in colliders) c.enabled = visible;
    }
}
