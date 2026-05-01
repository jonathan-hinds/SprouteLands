using System;
using System.Collections.Generic;
using UnityEngine;

namespace MyProject.Quests
{
    [CreateAssetMenu(menuName = "Quests/Quest", fileName = "Quest")]
    public sealed class QuestDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string questId = "quest_id";
        [SerializeField] private string title = "New Quest";
        [SerializeField, TextArea(2, 4)] private string description = "Quest description.";

        [Header("Dialogue")]
        [SerializeField, TextArea(2, 4)] private string[] offerLines = Array.Empty<string>();
        [SerializeField, TextArea(2, 4)] private string[] acceptedLines = Array.Empty<string>();
        [SerializeField, TextArea(2, 4)] private string[] declinedLines = Array.Empty<string>();
        [SerializeField, TextArea(2, 4)] private string[] inProgressLines = Array.Empty<string>();
        [SerializeField, TextArea(2, 4)] private string[] readyToTurnInLines = Array.Empty<string>();
        [SerializeField, TextArea(2, 4)] private string[] completedLines = Array.Empty<string>();

        [Header("Completion")]
        [SerializeField] private string turnInNpcId = string.Empty;
        [SerializeField] private bool showAcceptedCueOnQuestGiver = true;
        [SerializeField] private QuestObjectiveDefinition[] objectives = Array.Empty<QuestObjectiveDefinition>();

        [Header("Availability")]
        [SerializeField] private string[] requiredCompletedQuestIds = Array.Empty<string>();

        [Header("Rewards")]
        [SerializeField] private QuestReward[] rewards = Array.Empty<QuestReward>();

        public string QuestId => string.IsNullOrWhiteSpace(questId) ? name : questId.Trim();
        public string Title => string.IsNullOrWhiteSpace(title) ? QuestId : title.Trim();
        public string Description => string.IsNullOrWhiteSpace(description) ? Title : description.Trim();
        public bool ShowAcceptedCueOnQuestGiver => showAcceptedCueOnQuestGiver;
        public IReadOnlyList<QuestObjectiveDefinition> Objectives => objectives ?? Array.Empty<QuestObjectiveDefinition>();
        public IReadOnlyList<string> RequiredCompletedQuestIds => requiredCompletedQuestIds ?? Array.Empty<string>();
        public IReadOnlyList<QuestReward> Rewards => rewards ?? Array.Empty<QuestReward>();
        public bool UsesDestinationCue
        {
            get
            {
                if (objectives == null)
                    return false;

                for (int i = 0; i < objectives.Length; i++)
                {
                    QuestObjectiveDefinition objective = objectives[i];
                    if (objective != null && !string.IsNullOrWhiteSpace(objective.SuggestedTurnInNpcId))
                        return true;
                }

                return false;
            }
        }

        public string GetTurnInNpcId(string giverNpcId)
        {
            if (!string.IsNullOrWhiteSpace(turnInNpcId))
                return turnInNpcId.Trim();

            if (objectives != null)
            {
                for (int i = 0; i < objectives.Length; i++)
                {
                    QuestObjectiveDefinition objective = objectives[i];
                    if (objective != null && !string.IsNullOrWhiteSpace(objective.SuggestedTurnInNpcId))
                        return objective.SuggestedTurnInNpcId.Trim();
                }
            }

            return string.IsNullOrWhiteSpace(giverNpcId) ? string.Empty : giverNpcId.Trim();
        }

        public bool ShouldShowDestinationCueAtNpc(string npcId)
        {
            if (objectives == null)
                return false;

            for (int i = 0; i < objectives.Length; i++)
            {
                QuestObjectiveDefinition objective = objectives[i];
                if (objective != null && objective.ShouldShowDestinationCueAtNpc(npcId))
                    return true;
            }

            return false;
        }

        public string[] GetOfferLines()
        {
            return GetLinesOrFallback(offerLines, Description);
        }

        public string[] GetAcceptedLines()
        {
            return GetLinesOrFallback(acceptedLines, $"Accepted: {Title}");
        }

        public string[] GetDeclinedLines()
        {
            return GetLinesOrFallback(declinedLines, "Maybe another time.");
        }

        public string[] GetReadyToTurnInLines()
        {
            return FilterBlankLines(readyToTurnInLines);
        }

        public string[] GetCompletedLines()
        {
            return GetLinesOrFallback(completedLines, $"Completed: {Title}");
        }

        public string[] GetInProgressLines(QuestState state)
        {
            string[] authoredLines = FilterBlankLines(inProgressLines);
            if (authoredLines.Length > 0)
                return authoredLines;

            if (state == null || state.Objectives.Count == 0)
                return new[] { Description };

            string[] progressLines = new string[state.Objectives.Count];
            for (int i = 0; i < state.Objectives.Count; i++)
                progressLines[i] = state.Objectives[i].ProgressText;

            return progressLines;
        }

        private static string[] GetLinesOrFallback(string[] lines, string fallback)
        {
            string[] filtered = FilterBlankLines(lines);
            if (filtered.Length > 0)
                return filtered;

            return string.IsNullOrWhiteSpace(fallback) ? Array.Empty<string>() : new[] { fallback };
        }

        private static string[] FilterBlankLines(string[] lines)
        {
            if (lines == null || lines.Length == 0)
                return Array.Empty<string>();

            List<string> filtered = new();
            for (int i = 0; i < lines.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(lines[i]))
                    filtered.Add(lines[i]);
            }

            return filtered.ToArray();
        }
    }
}
