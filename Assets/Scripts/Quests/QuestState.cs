using System;
using System.Collections.Generic;

namespace MyProject.Quests
{
    public sealed class QuestState : IDisposable
    {
        private readonly List<QuestObjectiveRuntime> objectives = new();
        private readonly QuestManager questManager;

        public QuestState(QuestDefinition definition, string giverNpcId, QuestManager questManager)
        {
            Definition = definition;
            GiverNpcId = QuestManager.NormalizeId(giverNpcId);
            this.questManager = questManager;
            Status = QuestStatus.InProgress;
            CreateObjectives();
            RefreshStatus();
        }

        public event Action Changed;

        public QuestDefinition Definition { get; }
        public string QuestId => Definition != null ? Definition.QuestId : string.Empty;
        public string GiverNpcId { get; }
        public QuestStatus Status { get; private set; }
        public IReadOnlyList<QuestObjectiveRuntime> Objectives => objectives;

        public string TurnInNpcId => Definition != null ? QuestManager.NormalizeId(Definition.GetTurnInNpcId(GiverNpcId)) : GiverNpcId;

        public bool IsTurnInNpc(string npcId)
        {
            return QuestManager.IdsMatch(TurnInNpcId, npcId);
        }

        public bool ShouldShowDestinationCueAtNpc(string npcId)
        {
            return Definition != null && Definition.ShouldShowDestinationCueAtNpc(npcId);
        }

        public void Complete()
        {
            if (Status == QuestStatus.Completed)
                return;

            Status = QuestStatus.Completed;
            DisposeObjectives();
            Changed?.Invoke();
        }

        public bool TryCommitTurnInRequirements()
        {
            for (int i = 0; i < objectives.Count; i++)
            {
                if (!objectives[i].CanSatisfyTurnInRequirements())
                    return false;
            }

            for (int i = 0; i < objectives.Count; i++)
            {
                if (!objectives[i].TryCommitTurnInRequirements())
                    return false;
            }

            return true;
        }

        public void Dispose()
        {
            DisposeObjectives();
        }

        private void CreateObjectives()
        {
            if (Definition == null)
                return;

            QuestRuntimeContext context = new(Definition, GiverNpcId, questManager);
            IReadOnlyList<QuestObjectiveDefinition> objectiveDefinitions = Definition.Objectives;

            for (int i = 0; i < objectiveDefinitions.Count; i++)
            {
                QuestObjectiveDefinition objectiveDefinition = objectiveDefinitions[i];
                if (objectiveDefinition == null)
                    continue;

                QuestObjectiveRuntime objective = objectiveDefinition.CreateRuntimeObjective(context);
                if (objective == null)
                    continue;

                objective.ProgressChanged += OnObjectiveProgressChanged;
                objectives.Add(objective);
                objective.Begin(context);
            }
        }

        private void OnObjectiveProgressChanged()
        {
            RefreshStatus();
            Changed?.Invoke();
        }

        private void RefreshStatus()
        {
            if (Status == QuestStatus.Completed)
                return;

            bool allComplete = objectives.Count == 0;
            for (int i = 0; i < objectives.Count; i++)
            {
                if (!objectives[i].IsComplete)
                {
                    allComplete = false;
                    break;
                }

                allComplete = true;
            }

            Status = allComplete ? QuestStatus.ReadyToTurnIn : QuestStatus.InProgress;
        }

        private void DisposeObjectives()
        {
            for (int i = 0; i < objectives.Count; i++)
            {
                objectives[i].ProgressChanged -= OnObjectiveProgressChanged;
                objectives[i].Dispose();
            }

            objectives.Clear();
        }
    }
}
