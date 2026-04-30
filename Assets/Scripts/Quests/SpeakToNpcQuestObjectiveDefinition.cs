using UnityEngine;

namespace MyProject.Quests
{
    [CreateAssetMenu(menuName = "Quests/Objectives/Speak To NPC", fileName = "Speak To NPC Objective")]
    public sealed class SpeakToNpcQuestObjectiveDefinition : QuestObjectiveDefinition
    {
        [SerializeField] private string targetNpcId = "npc_id";
        [SerializeField] private string targetDisplayName = "NPC";
        [SerializeField] private Sprite objectiveIcon;

        public string TargetNpcId => string.IsNullOrWhiteSpace(targetNpcId) ? targetDisplayName : targetNpcId.Trim();
        public string TargetDisplayName => string.IsNullOrWhiteSpace(targetDisplayName) ? TargetNpcId : targetDisplayName.Trim();
        public override string SuggestedTurnInNpcId => TargetNpcId;

        public override QuestObjectiveRuntime CreateRuntimeObjective(QuestRuntimeContext context)
        {
            return new SpeakToNpcObjectiveRuntime(this);
        }

        public override bool ShouldShowDestinationCueAtNpc(string npcId)
        {
            return QuestManager.IdsMatch(npcId, TargetNpcId);
        }

        public override QuestObjectiveDisplayInfo GetDisplayInfo()
        {
            return new QuestObjectiveDisplayInfo($"Speak with {TargetDisplayName}", objectiveIcon, 0, 1, false);
        }

        private sealed class SpeakToNpcObjectiveRuntime : QuestObjectiveRuntime
        {
            private readonly SpeakToNpcQuestObjectiveDefinition definition;
            private QuestManager questManager;
            private bool hasSpoken;

            public SpeakToNpcObjectiveRuntime(SpeakToNpcQuestObjectiveDefinition definition) : base(definition)
            {
                this.definition = definition;
            }

            public override bool IsComplete => hasSpoken;
            public override string ProgressText => hasSpoken ? $"Spoke with {definition.TargetDisplayName}" : $"Speak with {definition.TargetDisplayName}";

            public override void Begin(QuestRuntimeContext context)
            {
                questManager = context.Manager;

                if (questManager != null)
                    questManager.NpcSpokenTo += OnNpcSpokenTo;
            }

            public override void Dispose()
            {
                if (questManager != null)
                    questManager.NpcSpokenTo -= OnNpcSpokenTo;
            }

            private void OnNpcSpokenTo(string npcId)
            {
                if (hasSpoken || !QuestManager.IdsMatch(npcId, definition.TargetNpcId))
                    return;

                hasSpoken = true;
                NotifyProgressChanged();
            }
        }
    }
}
