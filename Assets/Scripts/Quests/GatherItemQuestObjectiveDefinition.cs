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
        [SerializeField] private bool consumeItemsOnTurnIn = true;

        public string ItemId => itemDefinition != null ? itemDefinition.ItemId : string.IsNullOrWhiteSpace(itemId) ? itemDisplayName : itemId.Trim();
        public string ItemDisplayName => itemDefinition != null ? itemDefinition.DisplayName : string.IsNullOrWhiteSpace(itemDisplayName) ? ItemId : itemDisplayName.Trim();
        public Sprite ItemIcon => itemDefinition != null && itemDefinition.Icon != null ? itemDefinition.Icon : itemIcon;
        public int RequiredAmount => Mathf.Max(1, requiredAmount);
        public bool ConsumeItemsOnTurnIn => consumeItemsOnTurnIn;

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
            private Inventory inventory;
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
                inventory = Inventory.PlayerInventoryOrNull;

                RefreshInventoryProgress();

                if (questManager != null)
                    questManager.ItemGathered += OnItemGathered;

                if (inventory != null)
                    inventory.Changed += OnInventoryChanged;
            }

            public override void Dispose()
            {
                if (questManager != null)
                    questManager.ItemGathered -= OnItemGathered;

                if (inventory != null)
                    inventory.Changed -= OnInventoryChanged;
            }

            public override bool CanSatisfyTurnInRequirements()
            {
                if (!definition.ConsumeItemsOnTurnIn)
                    return IsComplete;

                RefreshInventoryProgress();
                return IsComplete;
            }

            public override bool TryCommitTurnInRequirements()
            {
                if (!definition.ConsumeItemsOnTurnIn)
                    return true;

                Inventory playerInventory = inventory != null ? inventory : Inventory.PlayerInventoryOrNull;
                if (playerInventory == null || playerInventory.GetItemCount(definition.ItemId) < definition.RequiredAmount)
                    return false;

                int removed = playerInventory.RemoveItem(definition.ItemId, definition.RequiredAmount);
                currentAmount = Mathf.Min(definition.RequiredAmount, playerInventory.GetItemCount(definition.ItemId));
                return removed == definition.RequiredAmount;
            }

            private void OnItemGathered(string gatheredItemId, int amount)
            {
                if (IsComplete || amount <= 0 || !QuestManager.IdsMatch(gatheredItemId, definition.ItemId))
                    return;

                if (definition.ConsumeItemsOnTurnIn)
                {
                    RefreshInventoryProgress();
                    return;
                }

                currentAmount = Mathf.Min(definition.RequiredAmount, currentAmount + amount);
                NotifyProgressChanged();
            }

            private void OnInventoryChanged()
            {
                if (definition.ConsumeItemsOnTurnIn)
                    RefreshInventoryProgress();
            }

            private void RefreshInventoryProgress()
            {
                if (!definition.ConsumeItemsOnTurnIn)
                    return;

                Inventory playerInventory = inventory != null ? inventory : Inventory.PlayerInventoryOrNull;
                int previousAmount = currentAmount;
                currentAmount = playerInventory != null
                    ? Mathf.Min(definition.RequiredAmount, playerInventory.GetItemCount(definition.ItemId))
                    : 0;

                if (currentAmount != previousAmount)
                    NotifyProgressChanged();
            }
        }
    }
}
