using System;
using UnityEngine;

namespace MyProject.Items
{
    [CreateAssetMenu(menuName = "Items/Item Definition", fileName = "Item Definition")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string itemId = "item_id";
        [SerializeField] private string displayName = "Item";
        [SerializeField, TextArea(2, 4)] private string description = "A useful item.";
        [SerializeField] private ItemCategory category = ItemCategory.CraftingMaterial;
        [SerializeField] private ToolKind toolKind = ToolKind.None;

        [Header("Presentation")]
        [SerializeField] private Sprite icon;

        [Header("Stacking")]
        [SerializeField, Min(1)] private int maxStackSize = 10;

        public string ItemId => NormalizeId(string.IsNullOrWhiteSpace(itemId) ? name : itemId);
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? ItemId : displayName.Trim();
        public string Description => string.IsNullOrWhiteSpace(description) ? string.Empty : description.Trim();
        public ItemCategory Category => category;
        public ToolKind ToolKind => category == ItemCategory.Tool ? toolKind : global::MyProject.Items.ToolKind.None;
        public Sprite Icon => icon;
        public int MaxStackSize => Mathf.Max(1, maxStackSize);

        public bool MatchesId(string id)
        {
            return IdsMatch(ItemId, id);
        }

        public static bool IdsMatch(string first, string second)
        {
            return string.Equals(NormalizeId(first), NormalizeId(second), StringComparison.OrdinalIgnoreCase);
        }

        public static string NormalizeId(string id)
        {
            return string.IsNullOrWhiteSpace(id) ? string.Empty : id.Trim();
        }
    }
}
