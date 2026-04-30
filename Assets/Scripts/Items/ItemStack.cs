using System;
using UnityEngine;

namespace MyProject.Items
{
    [Serializable]
    public sealed class ItemStack
    {
        [SerializeField] private ItemDefinition item;
        [SerializeField, Min(0)] private int amount;

        public ItemDefinition Item => IsEmpty ? null : item;
        public int Amount => IsEmpty ? 0 : amount;
        public bool IsEmpty => item == null || amount <= 0;

        public bool CanStack(ItemDefinition candidate)
        {
            if (candidate == null)
                return false;

            return IsEmpty || item == candidate || ItemDefinition.IdsMatch(item.ItemId, candidate.ItemId);
        }

        public int Add(ItemDefinition candidate, int amountToAdd)
        {
            if (candidate == null || amountToAdd <= 0 || !CanStack(candidate))
                return 0;

            if (IsEmpty)
            {
                item = candidate;
                amount = 0;
            }

            int space = Mathf.Max(0, item.MaxStackSize - amount);
            int accepted = Mathf.Min(space, amountToAdd);
            amount += accepted;
            return accepted;
        }

        public int Remove(int amountToRemove)
        {
            if (IsEmpty || amountToRemove <= 0)
                return 0;

            int removed = Mathf.Min(amount, amountToRemove);
            amount -= removed;

            if (amount <= 0)
                Clear();

            return removed;
        }

        public void Clear()
        {
            item = null;
            amount = 0;
        }
    }
}
