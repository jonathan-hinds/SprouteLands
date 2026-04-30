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

        protected void NotifyProgressChanged()
        {
            ProgressChanged?.Invoke();
        }
    }
}
