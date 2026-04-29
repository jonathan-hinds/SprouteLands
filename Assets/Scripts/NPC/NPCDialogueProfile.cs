using UnityEngine;

namespace MyProject.NPC
{
    [CreateAssetMenu(menuName = "NPC/Dialogue Profile", fileName = "NPC Dialogue Profile")]
    public sealed class NPCDialogueProfile : ScriptableObject
    {
        [SerializeField] private NPCDialogueContent content = new();

        public NPCDialogueContent Content => content;
    }
}
