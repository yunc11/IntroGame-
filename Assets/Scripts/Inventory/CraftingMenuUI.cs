
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CraftingMenuUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CraftingSystem craftingSystem;
    [SerializeField] private TMP_Dropdown recipeDropdown;
    [SerializeField] private TMP_Text requirementsText;
    [SerializeField] private Button craftButton;

    [Header("Available Recipes")]
    [SerializeField] private List<CraftingRecipe> recipes =
        new List<CraftingRecipe>();

    private readonly List<CraftingRecipe> availableRecipes =
        new List<CraftingRecipe>();

    private void Start()
    {
        if (craftingSystem == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");

            if (player != null)
                craftingSystem = player.GetComponent<CraftingSystem>();
        }
        if (craftingSystem == null ||
            craftingSystem.Inventory == null ||
            recipeDropdown == null ||
            requirementsText == null ||
            craftButton == null)
        {
            Debug.LogError("CraftingMenuUI: Missing references.");
            enabled = false;
            return;
        }

        recipeDropdown.ClearOptions();
        availableRecipes.Clear();

        List<string> names = new List<string>();

        foreach (CraftingRecipe recipe in recipes)
        {
            if (recipe == null)
                continue;

            availableRecipes.Add(recipe);
            names.Add(recipe.RecipeName);
        }

        if (names.Count > 0)
            recipeDropdown.AddOptions(names);

        recipeDropdown.SetValueWithoutNotify(0);
        recipeDropdown.RefreshShownValue();

        recipeDropdown.onValueChanged.AddListener(OnRecipeChanged);

        craftingSystem.Inventory.OnInventoryChanged +=
            RefreshRequirements;

        RefreshRequirements();
    }

    private void OnRecipeChanged(int index)
    {
        RefreshRequirements();
    }

    private void RefreshRequirements()
    {
        int index = recipeDropdown.value;

        if (index < 0 || index >= availableRecipes.Count)
        {
            requirementsText.text = "No recipe selected";
            craftButton.interactable = false;
            return;
        }

        CraftingRecipe recipe = availableRecipes[index];
        ItemInventory inventory = craftingSystem.Inventory;

        List<string> requirements = new List<string>();

        foreach (CraftingIngredient ingredient in recipe.Ingredients)
        {
            int owned = inventory.Count(ingredient.item);

            requirements.Add(
                $"{ingredient.item.DisplayName}: " +
                $"{owned}/{ingredient.quantity}"
            );
        }

        requirementsText.text =
            "Requires: " + string.Join(" | ", requirements);

        craftButton.interactable =
            craftingSystem.CanCraft(recipe);
    }

    public void CraftSelected()
    {
        int index = recipeDropdown.value;

        if (index < 0 || index >= availableRecipes.Count)
            return;

        craftingSystem.TryCraft(availableRecipes[index]);
        RefreshRequirements();
    }

    private void OnDestroy()
    {
        if (recipeDropdown != null)
            recipeDropdown.onValueChanged.RemoveListener(
                OnRecipeChanged);

        if (craftingSystem != null &&
            craftingSystem.Inventory != null)
        {
            craftingSystem.Inventory.OnInventoryChanged -=
                RefreshRequirements;
        }
    }
}
