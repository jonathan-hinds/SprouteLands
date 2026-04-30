using UnityEngine;

namespace MyProject.Quests
{
    public readonly struct QuestObjectiveDisplayInfo
    {
        public QuestObjectiveDisplayInfo(string label, Sprite icon, int currentAmount, int requiredAmount, bool showAmount)
        {
            Label = string.IsNullOrWhiteSpace(label) ? "Objective" : label.Trim();
            Icon = icon;
            CurrentAmount = Mathf.Max(0, currentAmount);
            RequiredAmount = Mathf.Max(1, requiredAmount);
            ShowAmount = showAmount;
        }

        public string Label { get; }
        public Sprite Icon { get; }
        public int CurrentAmount { get; }
        public int RequiredAmount { get; }
        public bool ShowAmount { get; }

        public string RequirementText => ShowAmount ? $"{Label} {CurrentAmount}/{RequiredAmount}" : Label;
    }
}
