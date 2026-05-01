using System;
using MyProject.Items;
using UnityEngine;

namespace MyProject.Crafting
{
    [Serializable]
    public sealed class CraftingIngredient
    {
        [SerializeField] private ItemDefinition item;
        [SerializeField, Min(1)] private int amount = 1;

        public ItemDefinition Item => item;
        public int Amount => Mathf.Max(1, amount);
        public bool IsValid => item != null && amount > 0;

        public int GetRequiredAmount(int multiplier)
        {
            return Amount * Mathf.Max(1, multiplier);
        }

        public int GetAvailableAmount(Inventory inventory)
        {
            if (inventory == null || item == null)
                return 0;

            return inventory.GetItemCount(item.ItemId);
        }

        public bool IsSatisfiedBy(Inventory inventory, int multiplier)
        {
            return IsValid && GetAvailableAmount(inventory) >= GetRequiredAmount(multiplier);
        }
    }
}
