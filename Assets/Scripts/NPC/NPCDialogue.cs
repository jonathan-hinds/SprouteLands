using System;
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

        [Header("Presentation")]
        [SerializeField] private NPCDialogIndicator dialogIndicator;
        [SerializeField] private bool showIndicatorWhenAvailable = true;

        [Header("References")]
        [SerializeField] private NPCRoamer roamer;

        private bool completedInitialConversation;
        private bool conversationActive;

        public string DisplayName => Content.DisplayName;
        public Sprite[] PortraitFrames => Content.PortraitFrames;
        public bool HasDialogue => Content.HasAnyLines();
        public bool IsConversationActive => conversationActive;

        private NPCDialogueContent Content => profile != null ? profile.Content : inlineContent;

        private void Reset()
        {
            dialogIndicator = GetComponent<NPCDialogIndicator>();
            roamer = GetComponent<NPCRoamer>();
        }

        private void Awake()
        {
            if (dialogIndicator == null)
                dialogIndicator = GetComponent<NPCDialogIndicator>();

            if (roamer == null)
                roamer = GetComponent<NPCRoamer>();

            RefreshIndicator();
        }

        private void OnValidate()
        {
            if (dialogIndicator == null)
                dialogIndicator = GetComponent<NPCDialogIndicator>();

            if (roamer == null)
                roamer = GetComponent<NPCRoamer>();
        }

        public bool TryStartConversation(Transform player)
        {
            if (conversationActive || !HasDialogue)
                return false;

            DialogueUIController uiController = DialogueUIController.Instance;
            if (uiController == null)
                uiController = FindFirstObjectByType<DialogueUIController>();

            if (uiController == null || uiController.IsConversationActive)
                return false;

            string[] lines = GetLinesForCurrentConversation();
            if (lines.Length == 0)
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
            bool started = uiController.BeginConversation(this, lines, OnConversationFinished, usingInitialConversation);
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

        private void RefreshIndicator()
        {
            if (dialogIndicator == null)
                return;

            dialogIndicator.SetVisible(showIndicatorWhenAvailable && HasDialogue && !conversationActive);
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
    }
}
