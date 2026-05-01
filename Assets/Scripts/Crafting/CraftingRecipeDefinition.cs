using System;
using System.Collections.Generic;
using MyProject.Items;
using UnityEngine;

namespace MyProject.Crafting
{
    [CreateAssetMenu(menuName = "Crafting/Recipe", fileName = "Crafting Recipe")]
    public sealed class CraftingRecipeDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string recipeId = "recipe_id";
        [SerializeField] private string displayName = "Recipe";
        [SerializeField, TextArea(2, 4)] private string description = "A craftable recipe.";
        [SerializeField] private CraftingRecipeType recipeType = CraftingRecipeType.Item;

        [Header("Requirements")]
        [SerializeField] private CraftingIngredient[] requirements = Array.Empty<CraftingIngredient>();

        [Header("Item Output")]
        [SerializeField] private ItemDefinition itemOutput;
        [SerializeField, Min(1)] private int itemOutputAmount = 1;

        [Header("World Output")]
        [SerializeField] private WorldBuildableDefinition worldBuildable;

        public string RecipeId => ItemDefinition.NormalizeId(string.IsNullOrWhiteSpace(recipeId) ? name : recipeId);
        public string DisplayName
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(displayName))
                    return displayName.Trim();

                if (recipeType == CraftingRecipeType.World && worldBuildable != null)
                    return worldBuildable.DisplayName;

                return itemOutput != null ? itemOutput.DisplayName : RecipeId;
            }
        }

        public string Description => string.IsNullOrWhiteSpace(description) ? string.Empty : description.Trim();
        public CraftingRecipeType RecipeType => recipeType;
        public IReadOnlyList<CraftingIngredient> Requirements => requirements ?? Array.Empty<CraftingIngredient>();
        public ItemDefinition ItemOutput => itemOutput;
        public int ItemOutputAmount => Mathf.Max(1, itemOutputAmount);
        public WorldBuildableDefinition WorldBuildable => worldBuildable;
        public Sprite OutputIcon => recipeType == CraftingRecipeType.World && worldBuildable != null
            ? worldBuildable.Icon
            : itemOutput != null ? itemOutput.Icon : null;

        public bool CanCraft(Inventory inventory, int multiplier)
        {
            return CanCraft(inventory, multiplier, out _);
        }

        public bool CanCraft(Inventory inventory, int multiplier, out string failureReason)
        {
            failureReason = string.Empty;

            if (inventory == null)
            {
                failureReason = "No inventory.";
                return false;
            }

            if (!HasValidOutput())
            {
                failureReason = "Recipe has no output.";
                return false;
            }

            if (!HasRequiredIngredients(inventory, multiplier, out failureReason))
                return false;

            if (recipeType == CraftingRecipeType.Item && !inventory.HasSpaceFor(itemOutput, ItemOutputAmount))
            {
                failureReason = "No inventory space.";
                return false;
            }

            return true;
        }

        public bool TryCraftItem(Inventory inventory)
        {
            if (recipeType != CraftingRecipeType.Item || !CanCraft(inventory, 1))
                return false;

            if (!TryConsumeRequirements(inventory, 1))
                return false;

            return inventory.AddItem(itemOutput, ItemOutputAmount) == ItemOutputAmount;
        }

        public bool TryConsumeRequirements(Inventory inventory, int multiplier)
        {
            if (!HasRequiredIngredients(inventory, multiplier, out _))
                return false;

            for (int i = 0; i < Requirements.Count; i++)
            {
                CraftingIngredient ingredient = Requirements[i];
                if (ingredient == null || !ingredient.IsValid)
                    continue;

                int removed = inventory.RemoveItem(ingredient.Item.ItemId, ingredient.GetRequiredAmount(multiplier));
                if (removed < ingredient.GetRequiredAmount(multiplier))
                    return false;
            }

            return true;
        }

        private bool HasValidOutput()
        {
            return recipeType == CraftingRecipeType.World
                ? worldBuildable != null
                : itemOutput != null && itemOutputAmount > 0;
        }

        private bool HasRequiredIngredients(Inventory inventory, int multiplier, out string failureReason)
        {
            failureReason = string.Empty;

            if (inventory == null)
            {
                failureReason = "No inventory.";
                return false;
            }

            for (int i = 0; i < Requirements.Count; i++)
            {
                CraftingIngredient ingredient = Requirements[i];
                if (ingredient == null || !ingredient.IsValid)
                    continue;

                int required = ingredient.GetRequiredAmount(multiplier);
                if (ingredient.GetAvailableAmount(inventory) >= required)
                    continue;

                failureReason = $"Needs {required} {ingredient.Item.DisplayName}.";
                return false;
            }

            return true;
        }
    }
}
