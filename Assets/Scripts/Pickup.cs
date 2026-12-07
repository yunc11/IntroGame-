
using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
[RequireComponent(typeof(Rigidbody))]
public class Pickup : MonoBehaviour
{
    [SerializeField] private PickupType type = PickupType.EnergyCore;
    [SerializeField] private int scrapAmount = 1;
    [SerializeField] private float pickupRadius = 1.2f;
    [SerializeField] private float spinSpeed = 90f;

    private bool collected;

    private void Awake()
    {
        // Configure the collider for automatic pickup detection.
        SphereCollider pickupCollider = GetComponent<SphereCollider>();
        pickupCollider.enabled = true;
        pickupCollider.isTrigger = true;
        pickupCollider.radius = pickupRadius;

        // Enable physics trigger events without gravity or forces.
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
    }

    private void Update()
    {
        // Retain the original visual rotation.
        transform.Rotate(
            Vector3.up,
            spinSpeed * Time.deltaTime,
            Space.World
        );
    }

    private void OnTriggerEnter(Collider other)
    {
        TryCollect(other);
    }

    private void OnTriggerStay(Collider other)
    {
        // Retry collection if the player's inventory becomes available.
        TryCollect(other);
    }

    private void TryCollect(Collider other)
    {
        // Prevent the same pickup from being collected twice.
        if (collected) return;

        PlayerInventory inventory =
            other.GetComponentInParent<PlayerInventory>();

        if (inventory == null) return;

        if (!inventory.CompareTag("Player")) return;

        if (type == PickupType.EnergyCore)
        {
            if (!inventory.TryAddCore()) return;
        }
        else
        {
            inventory.AddScrap(scrapAmount);
        }

        collected = true;
        Destroy(gameObject);
    }
}

public enum PickupType
{
    EnergyCore,
    Scrap
}
