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
            return AddItem(item, amount, -1, 0);
        }

        public int AddItem(ItemDefinition item, int amount, int preferredStartSlot, int preferredSlotCount)
        {
            if (item == null || amount <= 0)
                return 0;

            EnsureSlotCount();
            int remaining = amount;
            bool hasPreferredRange = TryGetSlotRange(preferredStartSlot, preferredSlotCount, out int preferredStart, out int preferredEnd);

            if (hasPreferredRange)
            {
                remaining = AddToRange(item, remaining, preferredStart, preferredEnd, false);
                remaining = AddToRange(item, remaining, preferredStart, preferredEnd, true);
            }

            remaining = AddToRange(item, remaining, 0, slots.Count, false);
            remaining = AddToRange(item, remaining, 0, slots.Count, true);

            int accepted = amount - remaining;
            if (accepted <= 0)
                return 0;

            ItemAdded?.Invoke(item, accepted);
            QuestManager.InstanceOrNull?.ReportItemGathered(item.ItemId, accepted);
            Changed?.Invoke();
            return accepted;
        }

        public bool IsSlotEmpty(int slotIndex)
        {
            EnsureSlotCount();
            return slotIndex < 0 || slotIndex >= slots.Count || slots[slotIndex].IsEmpty;
        }

        public bool SwapSlots(int firstSlotIndex, int secondSlotIndex)
        {
            EnsureSlotCount();

            if (!IsValidSlot(firstSlotIndex) || !IsValidSlot(secondSlotIndex) || firstSlotIndex == secondSlotIndex)
                return false;

            (slots[firstSlotIndex], slots[secondSlotIndex]) = (slots[secondSlotIndex], slots[firstSlotIndex]);
            Changed?.Invoke();
            return true;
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

        private int AddToRange(ItemDefinition item, int remaining, int startSlot, int endSlot, bool emptyOnly)
        {
            if (remaining <= 0)
                return 0;

            int start = Mathf.Clamp(startSlot, 0, slots.Count);
            int end = Mathf.Clamp(endSlot, start, slots.Count);

            for (int i = start; i < end && remaining > 0; i++)
            {
                ItemStack slot = slots[i];
                if (emptyOnly != slot.IsEmpty || !slot.CanStack(item))
                    continue;

                remaining -= slot.Add(item, remaining);
            }

            return remaining;
        }

        private bool TryGetSlotRange(int startSlot, int slotCount, out int start, out int end)
        {
            start = 0;
            end = 0;

            if (startSlot < 0 || slotCount <= 0 || slots.Count == 0)
                return false;

            start = Mathf.Clamp(startSlot, 0, slots.Count);
            end = Mathf.Clamp(start + slotCount, start, slots.Count);
            return end > start;
        }

        private bool IsValidSlot(int slotIndex)
        {
            return slotIndex >= 0 && slotIndex < slots.Count;
        }
    }
}
