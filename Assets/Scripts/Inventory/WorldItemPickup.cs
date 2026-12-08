
using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
[RequireComponent(typeof(Rigidbody))]
public class WorldItemPickup : MonoBehaviour
{
    [SerializeField] private ItemDefinition item;
    [SerializeField, Min(1)] private int quantity = 1;
    [SerializeField] private float pickupRadius = 1.2f;
    [SerializeField] private float spinSpeed = 60f;

    private bool collected;

    private void Awake()
    {
        SphereCollider trigger = GetComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = pickupRadius;

        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
    }

    private void Update()
    {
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
        TryCollect(other);
    }

    private void TryCollect(Collider other)
    {
        if (collected || item == null)
            return;

        ItemInventory inventory =
            other.GetComponentInParent<ItemInventory>();

        if (inventory == null || !inventory.CompareTag("Player"))
            return;

        if (!inventory.TryAdd(item, quantity))
        {
            // Leave the pickup in the world if inventory is full.
            return;
        }

        collected = true;

        Debug.Log(
            $"Collected {quantity} x {item.DisplayName}. " +
            $"Total: {inventory.Count(item)}"
        );

        Destroy(gameObject);
    }
}
