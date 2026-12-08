
using System.Collections.Generic;
using UnityEngine;

public class CraftingSystem : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ItemInventory inventory;
    public ItemInventory Inventory => inventory;
    [Header("Testing")]
    [SerializeField] private CraftingRecipe testRecipe;

    private void Awake()
    {
        if (inventory == null)
            inventory = GetComponent<ItemInventory>();
    }

    public bool CanCraft(CraftingRecipe recipe)
    {
        if (inventory == null || recipe == null ||
            recipe.Result == null ||
            recipe.ResultQuantity <= 0)
            return false;

        // Combine repeated ingredients into one requirement.
        Dictionary<ItemDefinition, int> required =
            new Dictionary<ItemDefinition, int>();

        foreach (CraftingIngredient ingredient in recipe.Ingredients)
        {
            if (ingredient == null || ingredient.item == null ||
                ingredient.quantity <= 0)
                return false;

            if (!required.ContainsKey(ingredient.item))
                required.Add(ingredient.item, 0);

            required[ingredient.item] += ingredient.quantity;
        }

        if (required.Count == 0)
            return false;

        // Simulate the inventory AFTER ingredients are removed.
        List<ItemDefinition> items = new List<ItemDefinition>();
        List<int> quantities = new List<int>();

        foreach (InventorySlot slot in inventory.Slots)
        {
            items.Add(slot.IsEmpty ? null : slot.Item);
            quantities.Add(slot.IsEmpty ? 0 : slot.Quantity);
        }

        foreach (var requirement in required)
        {
            if (inventory.Count(requirement.Key) < requirement.Value)
                return false;

            int remaining = requirement.Value;

            for (int i = quantities.Count - 1;
                 i >= 0 && remaining > 0; i--)
            {
                if (items[i] != requirement.Key)
                    continue;

                int removed = Mathf.Min(quantities[i], remaining);
                quantities[i] -= removed;
                remaining -= removed;

                if (quantities[i] == 0)
                    items[i] = null;
            }
        }

        // Check if the result fits after material consumption.
        long available = 0;
        ItemDefinition result = recipe.Result;

        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] == null)
                available += result.MaxStackSize;
            else if (items[i] == result)
                available += Mathf.Max(
                    0, result.MaxStackSize - quantities[i]);
        }

        return available >= recipe.ResultQuantity;
    }

    public bool TryCraft(CraftingRecipe recipe)
    {
        if (!CanCraft(recipe))
        {
            Debug.Log("Cannot craft: missing ingredients or space.");
            return false;
        }

        foreach (CraftingIngredient ingredient in recipe.Ingredients)
        {
            inventory.TryRemove(ingredient.item, ingredient.quantity);
        }

        inventory.TryAdd(recipe.Result, recipe.ResultQuantity);

        Debug.Log("Crafted: " + recipe.Result.DisplayName);
        return true;
    }

    // Temporary testing option in the component's menu.
    [ContextMenu("Test Craft Recipe")]
    private void TestCraftRecipe()
    {
        TryCraft(testRecipe);
    }


    public void CraftSelectedRecipe()
    {
        if (testRecipe == null)
        {
            Debug.LogWarning("No crafting recipe assigned.");
            return;
        }

        TryCraft(testRecipe);
    }

}
