using MyProject.Items;
using UnityEngine;

namespace MyProject.Quests
{
    [CreateAssetMenu(menuName = "Quests/Objectives/Gather Item", fileName = "Gather Item Objective")]
    public sealed class GatherItemQuestObjectiveDefinition : QuestObjectiveDefinition
    {
        [SerializeField] private ItemDefinition itemDefinition;
        [SerializeField] private string itemId = "item_id";
        [SerializeField] private string itemDisplayName = "Item";
        [SerializeField] private Sprite itemIcon;
        [SerializeField, Min(1)] private int requiredAmount = 1;

        public string ItemId => itemDefinition != null ? itemDefinition.ItemId : string.IsNullOrWhiteSpace(itemId) ? itemDisplayName : itemId.Trim();
        public string ItemDisplayName => itemDefinition != null ? itemDefinition.DisplayName : string.IsNullOrWhiteSpace(itemDisplayName) ? ItemId : itemDisplayName.Trim();
        public Sprite ItemIcon => itemDefinition != null && itemDefinition.Icon != null ? itemDefinition.Icon : itemIcon;
        public int RequiredAmount => Mathf.Max(1, requiredAmount);

        public override QuestObjectiveRuntime CreateRuntimeObjective(QuestRuntimeContext context)
        {
            return new GatherItemObjectiveRuntime(this);
        }

        public override QuestObjectiveDisplayInfo GetDisplayInfo()
        {
            int currentAmount = 0;
            Inventory inventory = Inventory.PlayerInventoryOrNull;
            if (inventory != null)
                currentAmount = Mathf.Min(RequiredAmount, inventory.GetItemCount(ItemId));

            return new QuestObjectiveDisplayInfo(ItemDisplayName, ItemIcon, currentAmount, RequiredAmount, true);
        }

        private sealed class GatherItemObjectiveRuntime : QuestObjectiveRuntime
        {
            private readonly GatherItemQuestObjectiveDefinition definition;
            private QuestManager questManager;
            private int currentAmount;

            public GatherItemObjectiveRuntime(GatherItemQuestObjectiveDefinition definition) : base(definition)
            {
                this.definition = definition;
            }

            public override bool IsComplete => currentAmount >= definition.RequiredAmount;
            public override string ProgressText => $"{definition.ItemDisplayName}: {currentAmount}/{definition.RequiredAmount}";

            public override void Begin(QuestRuntimeContext context)
            {
                questManager = context.Manager;

                Inventory inventory = Inventory.PlayerInventoryOrNull;
                if (inventory != null)
                    currentAmount = Mathf.Min(definition.RequiredAmount, inventory.GetItemCount(definition.ItemId));

                if (questManager != null)
                    questManager.ItemGathered += OnItemGathered;
            }

            public override void Dispose()
            {
                if (questManager != null)
                    questManager.ItemGathered -= OnItemGathered;
            }

            private void OnItemGathered(string gatheredItemId, int amount)
            {
                if (IsComplete || amount <= 0 || !QuestManager.IdsMatch(gatheredItemId, definition.ItemId))
                    return;

                currentAmount = Mathf.Min(definition.RequiredAmount, currentAmount + amount);
                NotifyProgressChanged();
            }
        }
    }
}
