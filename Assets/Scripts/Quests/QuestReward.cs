using System;
using MyProject.Items;
using UnityEngine;

namespace MyProject.Quests
{
    [Serializable]
    public sealed class QuestReward
    {
        [SerializeField] private ItemDefinition item;
        [SerializeField, Min(1)] private int amount = 1;
        [SerializeField] private bool preferToolSlot = true;
        [SerializeField] private bool selectIfTool = true;

        public ItemDefinition Item => item;
        public int Amount => Mathf.Max(1, amount);
        public bool PreferToolSlot => preferToolSlot;
        public bool SelectIfTool => selectIfTool;
        public bool IsValid => item != null && amount > 0;

        public QuestRewardDisplayInfo GetDisplayInfo()
        {
            string rewardName = item != null ? item.DisplayName : "Reward";
            Sprite rewardIcon = item != null ? item.Icon : null;
            return new QuestRewardDisplayInfo(rewardName, rewardIcon, Amount);
        }
    }

    public readonly struct QuestRewardDisplayInfo
    {
        public QuestRewardDisplayInfo(string label, Sprite icon, int amount)
        {
            Label = string.IsNullOrWhiteSpace(label) ? "Reward" : label.Trim();
            Icon = icon;
            Amount = Mathf.Max(1, amount);
        }

        public string Label { get; }
        public Sprite Icon { get; }
        public int Amount { get; }
        public string RewardText => Amount > 1 ? $"{Label} x{Amount}" : Label;
    }
}
