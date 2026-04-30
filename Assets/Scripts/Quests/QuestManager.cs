using System;
using System.Collections.Generic;
using UnityEngine;

namespace MyProject.Quests
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class QuestManager : MonoBehaviour
    {
        private static QuestManager instance;

        private readonly Dictionary<string, QuestState> questStates = new(StringComparer.OrdinalIgnoreCase);

        public event Action QuestStateChanged;
        public event Action<string, int> ItemGathered;
        public event Action<string> NpcSpokenTo;

        public static QuestManager Instance
        {
            get
            {
                if (instance == null)
                    instance = FindFirstObjectByType<QuestManager>();

                if (instance == null)
                {
                    GameObject questManagerObject = new("Quest Manager");
                    instance = questManagerObject.AddComponent<QuestManager>();
                    DontDestroyOnLoad(questManagerObject);
                }

                return instance;
            }
        }

        public static QuestManager InstanceOrNull
        {
            get
            {
                if (instance == null)
                    instance = FindFirstObjectByType<QuestManager>();

                return instance;
            }
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
        }

        private void OnDestroy()
        {
            if (instance == this)
                instance = null;
        }

        public QuestStatus GetQuestStatus(QuestDefinition quest)
        {
            if (quest == null)
                return QuestStatus.NotStarted;

            return questStates.TryGetValue(quest.QuestId, out QuestState state) ? state.Status : QuestStatus.NotStarted;
        }

        public QuestState GetQuestState(QuestDefinition quest)
        {
            if (quest == null)
                return null;

            questStates.TryGetValue(quest.QuestId, out QuestState state);
            return state;
        }

        public bool IsQuestAvailable(QuestDefinition quest)
        {
            return quest != null && !questStates.ContainsKey(quest.QuestId);
        }

        public bool TryAcceptQuest(QuestDefinition quest, string giverNpcId, out QuestState state)
        {
            state = null;
            if (quest == null || questStates.ContainsKey(quest.QuestId))
                return false;

            state = new QuestState(quest, giverNpcId, this);
            state.Changed += OnQuestStateChanged;
            questStates.Add(quest.QuestId, state);
            NotifyQuestStateChanged();
            return true;
        }

        public bool TryTurnInQuest(QuestDefinition quest, string npcId)
        {
            QuestState state = GetQuestState(quest);
            if (state == null || state.Status != QuestStatus.ReadyToTurnIn || !state.IsTurnInNpc(npcId))
                return false;

            state.Complete();
            NotifyQuestStateChanged();
            return true;
        }

        public void ReportItemGathered(string itemId, int amount = 1)
        {
            if (amount <= 0)
                return;

            ItemGathered?.Invoke(NormalizeId(itemId), amount);
        }

        public void ReportNpcSpokenTo(string npcId)
        {
            string normalizedNpcId = NormalizeId(npcId);
            if (string.IsNullOrEmpty(normalizedNpcId))
                return;

            NpcSpokenTo?.Invoke(normalizedNpcId);
        }

        public bool HasAnyInteractionForNpc(string npcId, IReadOnlyList<QuestDefinition> authoredQuests)
        {
            string normalizedNpcId = NormalizeId(npcId);

            if (authoredQuests != null)
            {
                for (int i = 0; i < authoredQuests.Count; i++)
                {
                    if (IsQuestAvailable(authoredQuests[i]))
                        return true;
                }
            }

            foreach (QuestState state in questStates.Values)
            {
                if (IsStateRelevantToNpc(state, normalizedNpcId))
                    return true;
            }

            return false;
        }

        public QuestIndicatorState GetIndicatorState(string npcId, IReadOnlyList<QuestDefinition> authoredQuests)
        {
            string normalizedNpcId = NormalizeId(npcId);
            bool hasAvailableQuest = false;
            QuestQuestionIndicatorState questionState = QuestQuestionIndicatorState.Hidden;

            if (authoredQuests != null)
            {
                for (int i = 0; i < authoredQuests.Count; i++)
                {
                    if (IsQuestAvailable(authoredQuests[i]))
                    {
                        hasAvailableQuest = true;
                        break;
                    }
                }
            }

            foreach (QuestState state in questStates.Values)
            {
                if (state == null || state.Status == QuestStatus.Completed)
                    continue;

                if (state.Status == QuestStatus.ReadyToTurnIn && state.IsTurnInNpc(normalizedNpcId))
                {
                    questionState = QuestQuestionIndicatorState.ReadyToTurnIn;
                    continue;
                }

                if (state.Status != QuestStatus.InProgress)
                    continue;

                if (state.ShouldShowDestinationCueAtNpc(normalizedNpcId))
                    questionState = QuestQuestionIndicatorState.ReadyToTurnIn;
                else if (questionState != QuestQuestionIndicatorState.ReadyToTurnIn &&
                         state.Definition != null &&
                         state.Definition.ShowAcceptedCueOnQuestGiver &&
                         !state.Definition.UsesDestinationCue &&
                         IdsMatch(state.GiverNpcId, normalizedNpcId))
                    questionState = QuestQuestionIndicatorState.InProgress;
            }

            return new QuestIndicatorState(hasAvailableQuest, questionState);
        }

        public void GetRelevantQuestStatesForNpc(string npcId, List<QuestState> results)
        {
            if (results == null)
                return;

            results.Clear();
            string normalizedNpcId = NormalizeId(npcId);

            foreach (QuestState state in questStates.Values)
            {
                if (IsStateRelevantToNpc(state, normalizedNpcId))
                    results.Add(state);
            }
        }

        public static string NormalizeId(string id)
        {
            return string.IsNullOrWhiteSpace(id) ? string.Empty : id.Trim();
        }

        public static bool IdsMatch(string first, string second)
        {
            return string.Equals(NormalizeId(first), NormalizeId(second), StringComparison.OrdinalIgnoreCase);
        }

        private bool IsStateRelevantToNpc(QuestState state, string normalizedNpcId)
        {
            if (state == null || state.Status == QuestStatus.Completed)
                return false;

            if (state.Status == QuestStatus.ReadyToTurnIn)
                return state.IsTurnInNpc(normalizedNpcId);

            return state.Status == QuestStatus.InProgress &&
                   (IdsMatch(state.GiverNpcId, normalizedNpcId) || state.ShouldShowDestinationCueAtNpc(normalizedNpcId));
        }

        private void OnQuestStateChanged()
        {
            NotifyQuestStateChanged();
        }

        private void NotifyQuestStateChanged()
        {
            QuestStateChanged?.Invoke();
        }
    }
}
