using System;

namespace MyProject.Quests
{
    public abstract class QuestObjectiveRuntime : IDisposable
    {
        protected QuestObjectiveRuntime(QuestObjectiveDefinition definition)
        {
            Definition = definition;
        }

        public event Action ProgressChanged;

        public QuestObjectiveDefinition Definition { get; }
        public abstract bool IsComplete { get; }
        public abstract string ProgressText { get; }

        public virtual void Begin(QuestRuntimeContext context)
        {
        }

        public virtual void Dispose()
        {
        }

        public virtual bool CanSatisfyTurnInRequirements()
        {
            return IsComplete;
        }

        public virtual bool TryCommitTurnInRequirements()
        {
            return true;
        }

        protected void NotifyProgressChanged()
        {
            ProgressChanged?.Invoke();
        }
    }
}
