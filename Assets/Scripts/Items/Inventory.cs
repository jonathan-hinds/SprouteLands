using System;
using System.Collections.Generic;
using MyProject.Quests;
using UnityEngine;

namespace MyProject.Items
{
    [DefaultExecutionOrder(-90)]
    [DisallowMultipleComponent]
    public sealed class Inventory : MonoBehaviour
    {
        private static Inventory playerInventory;

        [SerializeField, Min(1)] private int capacity = 32;
        [SerializeField] private List<ItemStack> slots = new();

        public event Action Changed;
        public event Action<ItemDefinition, int> ItemAdded;

        public static Inventory PlayerInventory
        {
            get
            {
                if (playerInventory == null)
                    playerInventory = FindFirstObjectByType<Inventory>();

                return playerInventory;
            }
        }

        public static Inventory PlayerInventoryOrNull
        {
            get
            {
                if (playerInventory == null)
                    playerInventory = FindFirstObjectByType<Inventory>();

                return playerInventory;
            }
        }

        public int Capacity => capacity;
        public IReadOnlyList<ItemStack> Slots => slots;

        private void Awake()
        {
            if (playerInventory == null)
                playerInventory = this;

            EnsureSlotCount();
        }

        private void OnDestroy()
        {
            if (playerInventory == this)
                playerInventory = null;
        }

        private void OnValidate()
        {
            capacity = Mathf.Max(1, capacity);
            EnsureSlotCount();
        }

        public void Configure(int slotCount)
        {
            int clampedSlotCount = Mathf.Max(1, slotCount);
            if (capacity == clampedSlotCount && slots.Count == clampedSlotCount)
                return;

            capacity = clampedSlotCount;
            EnsureSlotCount();
            Changed?.Invoke();
        }

        public int AddItem(ItemDefinition item, int amount)
        {
            if (item == null || amount <= 0)
                return 0;

            EnsureSlotCount();
            int remaining = amount;

            for (int i = 0; i < slots.Count && remaining > 0; i++)
            {
                ItemStack slot = slots[i];
                if (slot.IsEmpty || !slot.CanStack(item))
                    continue;

                remaining -= slot.Add(item, remaining);
            }

            for (int i = 0; i < slots.Count && remaining > 0; i++)
            {
                ItemStack slot = slots[i];
                if (!slot.IsEmpty)
                    continue;

                remaining -= slot.Add(item, remaining);
            }

            int accepted = amount - remaining;
            if (accepted <= 0)
                return 0;

            ItemAdded?.Invoke(item, accepted);
            QuestManager.InstanceOrNull?.ReportItemGathered(item.ItemId, accepted);
            Changed?.Invoke();
            return accepted;
        }

        public int GetItemCount(string itemId)
        {
            EnsureSlotCount();
            int count = 0;

            for (int i = 0; i < slots.Count; i++)
            {
                ItemStack slot = slots[i];
                if (!slot.IsEmpty && slot.Item.MatchesId(itemId))
                    count += slot.Amount;
            }

            return count;
        }

        public int RemoveItem(string itemId, int amount)
        {
            if (amount <= 0)
                return 0;

            EnsureSlotCount();
            int remaining = amount;

            for (int i = 0; i < slots.Count && remaining > 0; i++)
            {
                ItemStack slot = slots[i];
                if (slot.IsEmpty || !slot.Item.MatchesId(itemId))
                    continue;

                remaining -= slot.Remove(remaining);
            }

            int removed = amount - remaining;
            if (removed > 0)
                Changed?.Invoke();

            return removed;
        }

        public bool HasSpaceFor(ItemDefinition item, int amount = 1)
        {
            if (item == null || amount <= 0)
                return false;

            EnsureSlotCount();
            int remaining = amount;

            for (int i = 0; i < slots.Count && remaining > 0; i++)
            {
                ItemStack slot = slots[i];
                if (!slot.CanStack(item))
                    continue;

                int slotAmount = slot.IsEmpty ? 0 : slot.Amount;
                remaining -= Mathf.Max(0, item.MaxStackSize - slotAmount);
            }

            return remaining <= 0;
        }

        private void EnsureSlotCount()
        {
            if (slots == null)
                slots = new List<ItemStack>(capacity);

            while (slots.Count < capacity)
                slots.Add(new ItemStack());

            if (slots.Count > capacity)
                slots.RemoveRange(capacity, slots.Count - capacity);
        }
    }
}
