using System;
using MyProject.Quests;
using UnityEngine;

namespace MyProject.NPC
{
    [CreateAssetMenu(menuName = "NPC/Dialogue Profile", fileName = "NPC Dialogue Profile")]
    public sealed class NPCDialogueProfile : ScriptableObject
    {
        [SerializeField] private NPCDialogueContent content = new();
        [SerializeField] private QuestDefinition[] quests = Array.Empty<QuestDefinition>();

        public NPCDialogueContent Content => content;
        public QuestDefinition[] Quests => quests ?? Array.Empty<QuestDefinition>();
    }
}
