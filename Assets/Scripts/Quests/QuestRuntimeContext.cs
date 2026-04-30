namespace MyProject.Quests
{
    public readonly struct QuestRuntimeContext
    {
        public QuestRuntimeContext(QuestDefinition quest, string giverNpcId, QuestManager manager)
        {
            Quest = quest;
            GiverNpcId = giverNpcId;
            Manager = manager;
        }

        public QuestDefinition Quest { get; }
        public string GiverNpcId { get; }
        public QuestManager Manager { get; }
    }
}
