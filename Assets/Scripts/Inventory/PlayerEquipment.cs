
using UnityEngine;

public class PlayerEquipment : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ItemInventory inventory;

    [Header("Equipment Items")]
    [SerializeField] private ItemDefinition woodenSword;
    [SerializeField] private ItemDefinition woodenShield;

    [Header("Equipment Visuals")]
    [SerializeField] private GameObject woodenSwordVisual;
    [SerializeField] private GameObject woodenShieldVisual;

    [Header("Combat Stats")]
    [SerializeField] private int baseDamage = 10;
    [SerializeField] private int swordDamage = 20;
    [SerializeField] private float baseRange = 2f;
    [SerializeField] private float swordRange = 3f;
    [SerializeField, Range(0f, 1f)]
    private float shieldDamageReduction = 0.25f;

    private int selectedSlot;

    public int AttackDamage =>
        IsEquipped(woodenSword) ? swordDamage : baseDamage;

    public float AttackRange =>
        IsEquipped(woodenSword) ? swordRange : baseRange;

    public float DamageReduction =>
        IsEquipped(woodenShield) ? shieldDamageReduction : 0f;

    private void Awake()
    {
        if (inventory == null)
            inventory = GetComponent<ItemInventory>();
        UpdateEquipmentVisuals();
    }
    private void OnEnable()
    {
        if (inventory == null)
            inventory = GetComponent<ItemInventory>();

        if (inventory != null)
            inventory.OnInventoryChanged += UpdateEquipmentVisuals;

        UpdateEquipmentVisuals();
    }

    private void OnDisable()
    {
        if (inventory != null)
            inventory.OnInventoryChanged -= UpdateEquipmentVisuals;
    }

    public void SelectSlot(int index)
    {
        if (inventory == null)
            return;

        if (index < 0 ||
            index >= Mathf.Min(5, inventory.Capacity))
            return;

        selectedSlot = index;
        UpdateEquipmentVisuals();
        ItemDefinition equipped = GetEquippedItem();

        Debug.Log(
            equipped != null
                ? "Selected equipment: " + equipped.DisplayName
                : "Selected empty hotbar slot"
        );
    }

    public ItemDefinition GetEquippedItem()
    {
        if (inventory == null ||
            selectedSlot >= inventory.Slots.Count)
            return null;

        InventorySlot slot = inventory.Slots[selectedSlot];

        return slot.IsEmpty ? null : slot.Item;
    }

    private bool IsEquipped(ItemDefinition item)
    {
        return item != null && GetEquippedItem() == item;
    }

    
    private void UpdateEquipmentVisuals()
    {
        if (woodenSwordVisual != null)
        {
            woodenSwordVisual.SetActive(
                IsEquipped(woodenSword)
            );
        }

        if (woodenShieldVisual != null)
        {
            woodenShieldVisual.SetActive(
                IsEquipped(woodenShield)
            );
        }
    }

}
