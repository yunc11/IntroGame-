
using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class CraftingIngredient
{
    public ItemDefinition item;

    [Min(1)]
    public int quantity = 1;
}

[CreateAssetMenu(
    fileName = "NewRecipe",
    menuName = "Dimension Instability/Crafting Recipe"
)]
public class CraftingRecipe : ScriptableObject
{
    [Header("Recipe Information")]
    [SerializeField] private string recipeName;

    [Header("Required Materials")]
    [SerializeField] private List<CraftingIngredient>
        ingredients = new List<CraftingIngredient>();

    [Header("Crafted Item")]
    [SerializeField] private ItemDefinition result;

    [Min(1)]
    [SerializeField] private int resultQuantity = 1;

    public string RecipeName => recipeName;

    public IReadOnlyList<CraftingIngredient> Ingredients =>
        ingredients;

    public ItemDefinition Result => result;

    public int ResultQuantity => resultQuantity;
}
