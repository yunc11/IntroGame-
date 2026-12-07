using UnityEngine;

public enum ItemCategory
{
    Resource,
    Consumable,
    Weapon,
    Armour,
    Quest
}

[CreateAssetMenu(fileName = "NewItem", menuName = "Dimension Instability/Item Definition")]
public class ItemDefinition : ScriptableObject
{
    [SerializeField] private string itemId;
    [SerializeField] private string displayName;
    [TextArea(2, 4)]
    [SerializeField] private string description;
    [SerializeField] private Sprite icon;
    [SerializeField] private ItemCategory category = ItemCategory.Resource;
    [Min(1)]
    [SerializeField] private int maxStackSize = 20;

    public string ItemId => itemId;
    public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
    public string Description => description;
    public Sprite Icon => icon;
    public ItemCategory Category => category;
    public int MaxStackSize => Mathf.Max(1, maxStackSize);

    private void OnValidate()
    {
        maxStackSize = Mathf.Max(1, maxStackSize);
    }
}
