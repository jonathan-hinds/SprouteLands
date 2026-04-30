using UnityEngine;

namespace MyProject.Quests
{
    public abstract class QuestObjectiveDefinition : ScriptableObject
    {
        [SerializeField, TextArea(1, 3)] private string objectiveText = "Complete the objective.";

        public string ObjectiveText => string.IsNullOrWhiteSpace(objectiveText) ? name : objectiveText.Trim();

        public abstract QuestObjectiveRuntime CreateRuntimeObjective(QuestRuntimeContext context);

        public virtual string SuggestedTurnInNpcId => string.Empty;

        public virtual QuestObjectiveDisplayInfo GetDisplayInfo()
        {
            return new QuestObjectiveDisplayInfo(ObjectiveText, null, 0, 1, false);
        }

        public virtual bool ShouldShowDestinationCueAtNpc(string npcId)
        {
            return false;
        }
    }
}
