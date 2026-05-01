using System;
using System.Collections.Generic;
using UnityEngine;

namespace MyProject.Items
{
    [CreateAssetMenu(menuName = "Items/Loot Tables/Item Drop Table", fileName = "Item Drop Table")]
    public sealed class ItemDropTable : ScriptableObject
    {
        [SerializeField, Range(0f, 1f)] private float dropChance = 1f;
        [SerializeField] private DropEntry[] entries = Array.Empty<DropEntry>();

        public void Roll(List<ItemDrop> results)
        {
            if (results == null)
                return;

            results.Clear();

            if (entries == null || entries.Length == 0 || UnityEngine.Random.value > Mathf.Clamp01(dropChance))
                return;

            for (int i = 0; i < entries.Length; i++)
            {
                DropEntry entry = entries[i];
                if (entry == null || !entry.TryRoll(out ItemDrop drop))
                    continue;

                results.Add(drop);
            }
        }

        [Serializable]
        public sealed class DropEntry
        {
            [SerializeField] private ItemDefinition item;
            [SerializeField, Range(0f, 1f)] private float chance = 1f;
            [SerializeField, Min(1)] private int minAmount = 1;
            [SerializeField, Min(1)] private int maxAmount = 1;

            public bool TryRoll(out ItemDrop drop)
            {
                drop = default;

                if (item == null || UnityEngine.Random.value > Mathf.Clamp01(chance))
                    return false;

                int min = Mathf.Max(1, Mathf.Min(minAmount, maxAmount));
                int max = Mathf.Max(min, maxAmount);
                drop = new ItemDrop(item, UnityEngine.Random.Range(min, max + 1));
                return true;
            }
        }
    }
}
