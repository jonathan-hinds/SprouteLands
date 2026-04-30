namespace MyProject.UI
{
    public readonly struct DialogueChoiceOption
    {
        public DialogueChoiceOption(string text, bool isEnabled = true)
        {
            Text = string.IsNullOrWhiteSpace(text) ? "..." : text.Trim();
            IsEnabled = isEnabled;
        }

        public string Text { get; }
        public bool IsEnabled { get; }
    }
}
