using System;
using System.Collections;
using System.Collections.Generic;
using MyProject.Quests;
using MyProject.UI;
using UnityEngine;

namespace MyProject.NPC
{
    [DisallowMultipleComponent]
    public sealed class NPCDialogue : MonoBehaviour
    {
        [Header("Dialogue")]
        [SerializeField] private NPCDialogueProfile profile;
        [SerializeField] private NPCDialogueContent inlineContent = new();
        [SerializeField] private QuestDefinition[] inlineQuests = Array.Empty<QuestDefinition>();

        [Header("Presentation")]
        [SerializeField] private NPCDialogIndicator dialogIndicator;
        [SerializeField] private NPCQuestIndicator questIndicator;
        [SerializeField] private bool showIndicatorWhenAvailable = true;
        [SerializeField] private Sprite questAvailableIcon;
        [SerializeField] private Sprite questTurnInIcon;
        [SerializeField, Range(0f, 1f)] private float acceptedQuestIconAlpha = 0.5f;

        [Header("References")]
        [SerializeField] private NPCRoamer roamer;
        [SerializeField] private string npcId = string.Empty;

        private bool completedInitialConversation;
        private bool conversationActive;
        private readonly List<QuestDefinition> authoredQuestBuffer = new();
        private readonly List<QuestState> questStateBuffer = new();
        private readonly List<QuestMenuEntry> questMenuEntries = new();
        private readonly List<DialogueChoiceOption> choiceBuffer = new();

        public string DisplayName => Content.DisplayName;
        public Sprite[] PortraitFrames => Content.PortraitFrames;
        public bool HasDialogue => Content.HasAnyLines();
        public bool CanInteract => HasDialogue || HasQuestInteraction;
        public bool IsConversationActive => conversationActive;
        public string QuestNpcId
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(npcId))
                    return npcId.Trim();

                if (!string.IsNullOrWhiteSpace(DisplayName))
                    return DisplayName.Trim();

                return gameObject.name;
            }
        }

        private NPCDialogueContent Content => profile != null ? profile.Content : inlineContent;
        private bool HasQuestInteraction => QuestManager.Instance.HasAnyInteractionForNpc(QuestNpcId, GetAuthoredQuests());

        private void Reset()
        {
            dialogIndicator = GetComponent<NPCDialogIndicator>();
            questIndicator = GetComponent<NPCQuestIndicator>();
            roamer = GetComponent<NPCRoamer>();
        }

        private void Awake()
        {
            if (dialogIndicator == null)
                dialogIndicator = GetComponent<NPCDialogIndicator>();

            if (questIndicator == null)
                questIndicator = GetComponent<NPCQuestIndicator>();

            if (roamer == null)
                roamer = GetComponent<NPCRoamer>();

            RefreshIndicator();
        }

        private void OnEnable()
        {
            if (!Application.isPlaying)
                return;

            QuestManager.Instance.QuestStateChanged += RefreshIndicator;
            RefreshIndicator();
        }

        private void OnDisable()
        {
            QuestManager manager = QuestManager.InstanceOrNull;
            if (manager != null)
                manager.QuestStateChanged -= RefreshIndicator;
        }

        private void OnValidate()
        {
            if (dialogIndicator == null)
                dialogIndicator = GetComponent<NPCDialogIndicator>();

            if (questIndicator == null)
                questIndicator = GetComponent<NPCQuestIndicator>();

            if (roamer == null)
                roamer = GetComponent<NPCRoamer>();
        }

        public bool TryStartConversation(Transform player)
        {
            if (conversationActive || !CanInteract)
                return false;

            DialogueUIController uiController = DialogueUIController.Instance;
            if (uiController == null)
                uiController = FindFirstObjectByType<DialogueUIController>();

            if (uiController == null || uiController.IsConversationActive)
                return false;

            QuestManager.Instance.ReportNpcSpokenTo(QuestNpcId);

            string[] lines = HasDialogue ? GetLinesForCurrentConversation() : Array.Empty<string>();
            bool hasQuestInteraction = HasQuestInteraction;
            if (lines.Length == 0 && !hasQuestInteraction)
                return false;

            conversationActive = true;
            RefreshIndicator();

            if (roamer != null)
            {
                roamer.SetRoamingPaused(true);
                if (player != null)
                    roamer.FaceToward(player.position);
            }

            bool usingInitialConversation = IsUsingInitialConversationForCurrentConversation();
            Func<DialogueUIController, IEnumerator> postDialogueRoutine = hasQuestInteraction ? RunQuestInteraction : null;
            bool started = uiController.BeginConversation(this, lines, postDialogueRoutine, OnConversationFinished, usingInitialConversation);
            if (!started)
            {
                conversationActive = false;
                if (roamer != null)
                    roamer.SetRoamingPaused(false);

                RefreshIndicator();
            }

            return started;
        }

        private string[] GetLinesForCurrentConversation()
        {
            string[] primaryLines = Content.GetInitialLines();
            string[] repeatLines = Content.GetRepeatLines();

            if (IsUsingInitialConversationForCurrentConversation() || !HasAnyText(repeatLines))
                return FilterBlankLines(primaryLines);

            return FilterBlankLines(repeatLines);
        }

        private bool IsUsingInitialConversationForCurrentConversation()
        {
            return ShouldUseInitialConversation() && HasAnyText(Content.GetInitialLines());
        }

        private bool ShouldUseInitialConversation()
        {
            return Content.RepeatMode == DialogueRepeatMode.RepeatEveryConversation || !completedInitialConversation;
        }

        private void OnConversationFinished(bool completedInitialPass)
        {
            conversationActive = false;

            if (completedInitialPass)
                completedInitialConversation = true;

            if (roamer != null)
                roamer.SetRoamingPaused(false);

            RefreshIndicator();
        }

        private IEnumerator RunQuestInteraction(DialogueUIController uiController)
        {
            while (true)
            {
                BuildQuestMenuEntries();
                if (questMenuEntries.Count == 0)
                    yield break;

                choiceBuffer.Clear();
                for (int i = 0; i < questMenuEntries.Count; i++)
                    choiceBuffer.Add(new DialogueChoiceOption(questMenuEntries[i].Label));

                choiceBuffer.Add(new DialogueChoiceOption("Goodbye."));

                int selectedChoice = -1;
                yield return uiController.ShowChoicePrompt(Content.QuestPromptLine, choiceBuffer, selected => selectedChoice = selected);

                if (selectedChoice < 0 || selectedChoice >= questMenuEntries.Count)
                    yield break;

                yield return HandleQuestMenuEntry(uiController, questMenuEntries[selectedChoice]);
                RefreshIndicator();
            }
        }

        private void BuildQuestMenuEntries()
        {
            questMenuEntries.Clear();
            QuestManager manager = QuestManager.Instance;
            string currentNpcId = QuestNpcId;

            manager.GetRelevantQuestStatesForNpc(currentNpcId, questStateBuffer);

            for (int i = 0; i < questStateBuffer.Count; i++)
            {
                QuestState state = questStateBuffer[i];
                if (state.Status == QuestStatus.ReadyToTurnIn && state.IsTurnInNpc(currentNpcId))
                    questMenuEntries.Add(new QuestMenuEntry(QuestMenuEntryType.ReadyToTurnIn, state.Definition, state));
            }

            IReadOnlyList<QuestDefinition> authoredQuests = GetAuthoredQuests();
            for (int i = 0; i < authoredQuests.Count; i++)
            {
                QuestDefinition quest = authoredQuests[i];
                if (manager.IsQuestAvailable(quest))
                    questMenuEntries.Add(new QuestMenuEntry(QuestMenuEntryType.Available, quest, null));
            }

            for (int i = 0; i < questStateBuffer.Count; i++)
            {
                QuestState state = questStateBuffer[i];
                if (state.Status == QuestStatus.InProgress)
                    questMenuEntries.Add(new QuestMenuEntry(QuestMenuEntryType.InProgress, state.Definition, state));
            }
        }

        private IEnumerator HandleQuestMenuEntry(DialogueUIController uiController, QuestMenuEntry entry)
        {
            switch (entry.Type)
            {
                case QuestMenuEntryType.Available:
                    yield return HandleAvailableQuest(uiController, entry.Quest);
                    break;
                case QuestMenuEntryType.ReadyToTurnIn:
                    yield return HandleReadyQuest(uiController, entry.Quest);
                    break;
                case QuestMenuEntryType.InProgress:
                    yield return uiController.ShowDialogueLines(entry.Quest.GetInProgressLines(entry.State));
                    break;
            }
        }

        private IEnumerator HandleAvailableQuest(DialogueUIController uiController, QuestDefinition quest)
        {
            if (quest == null)
                yield break;

            yield return uiController.ShowDialogueLines(quest.GetOfferLines());
            yield return uiController.ShowQuestDetailsPanel(quest);

            choiceBuffer.Clear();
            choiceBuffer.Add(new DialogueChoiceOption("Accept"));
            choiceBuffer.Add(new DialogueChoiceOption("Decline"));

            int selectedChoice = -1;
            yield return uiController.ShowChoicePrompt(
                Content.QuestDecisionPromptLine,
                choiceBuffer,
                selected => selectedChoice = selected,
                uiController.HideQuestDetailsPanel);

            if (selectedChoice == 0)
            {
                QuestManager.Instance.TryAcceptQuest(quest, QuestNpcId, out _);
                yield return uiController.ShowDialogueLines(quest.GetAcceptedLines());
            }
            else
            {
                yield return uiController.ShowDialogueLines(quest.GetDeclinedLines());
            }
        }

        private IEnumerator HandleReadyQuest(DialogueUIController uiController, QuestDefinition quest)
        {
            if (quest == null)
                yield break;

            string[] readyLines = quest.GetReadyToTurnInLines();
            if (readyLines.Length > 0)
                yield return uiController.ShowDialogueLines(readyLines);

            if (QuestManager.Instance.TryTurnInQuest(quest, QuestNpcId))
                yield return uiController.ShowDialogueLines(quest.GetCompletedLines());
        }

        private void RefreshIndicator()
        {
            QuestManager manager = QuestManager.Instance;
            QuestIndicatorState questState = conversationActive ? QuestIndicatorState.None : manager.GetIndicatorState(QuestNpcId, GetAuthoredQuests());

            if (dialogIndicator != null)
                dialogIndicator.SetVisible(showIndicatorWhenAvailable && HasDialogue && !conversationActive && !questState.HasAnyIcon);

            if (questIndicator == null && questState.HasAnyIcon)
                questIndicator = gameObject.AddComponent<NPCQuestIndicator>();

            if (questIndicator != null)
            {
                questIndicator.Configure(questAvailableIcon, questTurnInIcon, acceptedQuestIconAlpha);
                questIndicator.SetState(questState);
            }
        }

        private IReadOnlyList<QuestDefinition> GetAuthoredQuests()
        {
            authoredQuestBuffer.Clear();

            if (profile != null)
                AddQuests(profile.Quests);

            AddQuests(inlineQuests);
            return authoredQuestBuffer;
        }

        private void AddQuests(QuestDefinition[] quests)
        {
            if (quests == null)
                return;

            for (int i = 0; i < quests.Length; i++)
                AddQuest(quests[i]);
        }

        private void AddQuest(QuestDefinition quest)
        {
            if (quest == null)
                return;

            for (int i = 0; i < authoredQuestBuffer.Count; i++)
            {
                QuestDefinition existingQuest = authoredQuestBuffer[i];
                if (existingQuest == quest || QuestManager.IdsMatch(existingQuest.QuestId, quest.QuestId))
                    return;
            }

            authoredQuestBuffer.Add(quest);
        }

        private static string[] FilterBlankLines(string[] lines)
        {
            if (lines == null || lines.Length == 0)
                return Array.Empty<string>();

            int count = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(lines[i]))
                    count++;
            }

            if (count == 0)
                return Array.Empty<string>();

            string[] filtered = new string[count];
            int next = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(lines[i]))
                    filtered[next++] = lines[i];
            }

            return filtered;
        }

        private static bool HasAnyText(string[] lines)
        {
            if (lines == null)
                return false;

            for (int i = 0; i < lines.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(lines[i]))
                    return true;
            }

            return false;
        }

        private enum QuestMenuEntryType
        {
            Available,
            InProgress,
            ReadyToTurnIn
        }

        private readonly struct QuestMenuEntry
        {
            public QuestMenuEntry(QuestMenuEntryType type, QuestDefinition quest, QuestState state)
            {
                Type = type;
                Quest = quest;
                State = state;
            }

            public QuestMenuEntryType Type { get; }
            public QuestDefinition Quest { get; }
            public QuestState State { get; }

            public string Label
            {
                get
                {
                    string title = Quest != null ? Quest.Title : "Quest";
                    return Type switch
                    {
                        QuestMenuEntryType.ReadyToTurnIn => $"{title} (Complete)",
                        QuestMenuEntryType.InProgress => $"{title} (In Progress)",
                        _ => title
                    };
                }
            }
        }
    }
}
