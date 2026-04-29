using System;
using UnityEngine;

namespace MyProject.NPC
{
    [Serializable]
    public sealed class NPCDialogueContent
    {
        [SerializeField] private string displayName = "NPC";
        [SerializeField] private DialogueRepeatMode repeatMode = DialogueRepeatMode.RepeatEveryConversation;
        [SerializeField, TextArea(2, 4)] private string[] initialLines = Array.Empty<string>();
        [SerializeField, TextArea(2, 4)] private string[] repeatLines = Array.Empty<string>();
        [SerializeField] private Sprite[] portraitFrames = Array.Empty<Sprite>();

        public string DisplayName => displayName;
        public DialogueRepeatMode RepeatMode => repeatMode;
        public Sprite[] PortraitFrames => portraitFrames;

        public string[] GetInitialLines()
        {
            return initialLines ?? Array.Empty<string>();
        }

        public string[] GetRepeatLines()
        {
            return repeatLines ?? Array.Empty<string>();
        }

        public bool HasAnyLines()
        {
            return HasText(initialLines) || HasText(repeatLines);
        }

        private static bool HasText(string[] lines)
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
    }
}
