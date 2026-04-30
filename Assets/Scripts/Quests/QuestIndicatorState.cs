namespace MyProject.Quests
{
    public readonly struct QuestIndicatorState
    {
        public QuestIndicatorState(bool hasAvailableQuest, QuestQuestionIndicatorState questionState)
        {
            HasAvailableQuest = hasAvailableQuest;
            QuestionState = questionState;
        }

        public bool HasAvailableQuest { get; }
        public QuestQuestionIndicatorState QuestionState { get; }
        public bool HasAnyIcon => HasAvailableQuest || QuestionState != QuestQuestionIndicatorState.Hidden;

        public static QuestIndicatorState None => new(false, QuestQuestionIndicatorState.Hidden);
    }
}
