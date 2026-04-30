using System;
using System.Collections.Generic;
using UnityEngine;

namespace MyProject.Items
{
    [CreateAssetMenu(menuName = "Items/Loot Tables/Weed Drop Table", fileName = "Weed Drop Table")]
    public sealed class WeedDropTable : ScriptableObject
    {
        [SerializeField, Range(0f, 1f)] private float dropChance = 1f;
        [SerializeField, Min(0)] private int minDrops = 1;
        [SerializeField, Min(0)] private int maxDrops = 3;
        [SerializeField] private LootEntry[] entries = Array.Empty<LootEntry>();

        public float DropChance => Mathf.Clamp01(dropChance);
        public int MinDrops => Mathf.Max(0, Mathf.Min(minDrops, MaxDrops));
        public int MaxDrops => Mathf.Max(0, maxDrops);
        public IReadOnlyList<LootEntry> Entries => entries ?? Array.Empty<LootEntry>();

        public void Roll(List<ItemDrop> results)
        {
            if (results == null)
                return;

            results.Clear();

            if (entries == null || entries.Length == 0 || UnityEngine.Random.value > DropChance)
                return;

            int dropCount = UnityEngine.Random.Range(MinDrops, MaxDrops + 1);
            for (int i = 0; i < dropCount; i++)
            {
                LootEntry entry = PickEntry();
                if (entry == null || entry.Item == null)
                    continue;

                results.Add(new ItemDrop(entry.Item, entry.RollAmount()));
            }
        }

        private LootEntry PickEntry()
        {
            float totalWeight = 0f;
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i] != null && entries[i].Item != null)
                    totalWeight += Mathf.Max(0f, entries[i].Weight);
            }

            if (totalWeight <= 0f)
                return null;

            float roll = UnityEngine.Random.value * totalWeight;
            for (int i = 0; i < entries.Length; i++)
            {
                LootEntry entry = entries[i];
                if (entry == null || entry.Item == null)
                    continue;

                roll -= Mathf.Max(0f, entry.Weight);
                if (roll <= 0f)
                    return entry;
            }

            return entries[^1];
        }

        [Serializable]
        public sealed class LootEntry
        {
            [SerializeField] private ItemDefinition item;
            [SerializeField, Min(0f)] private float weight = 1f;
            [SerializeField, Min(1)] private int minAmount = 1;
            [SerializeField, Min(1)] private int maxAmount = 1;

            public ItemDefinition Item => item;
            public float Weight => weight;

            public int RollAmount()
            {
                int min = Mathf.Max(1, Mathf.Min(minAmount, maxAmount));
                int max = Mathf.Max(min, maxAmount);
                return UnityEngine.Random.Range(min, max + 1);
            }
        }
    }
}
