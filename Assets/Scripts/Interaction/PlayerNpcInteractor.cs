using MyProject.NPC;
using MyProject.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MyProject.Interaction
{
    [DisallowMultipleComponent]
    public sealed class PlayerNpcInteractor : MonoBehaviour
    {
        [Header("Input")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string actionMapName = "Player";
        [SerializeField] private string interactActionName = "Interact";

        [Header("Interaction")]
        [SerializeField, Min(0.1f)] private float interactionRadius = 1.25f;
        [SerializeField] private LayerMask npcLayerMask = ~0;
        [SerializeField] private Transform interactionOrigin;

        private InputActionMap actionMap;
        private InputAction interactAction;
        private bool enabledActionMap;

        private void Reset()
        {
            interactionOrigin = transform;
        }

        private void Awake()
        {
            if (interactionOrigin == null)
                interactionOrigin = transform;

            ResolveInputAction();
        }

        private void OnEnable()
        {
            ResolveInputAction();

            if (actionMap != null && !actionMap.enabled)
            {
                actionMap.Enable();
                enabledActionMap = true;
            }
        }

        private void OnDisable()
        {
            if (enabledActionMap && actionMap != null)
                actionMap.Disable();

            enabledActionMap = false;
        }

        private void Update()
        {
            DialogueUIController dialogueUI = DialogueUIController.Instance;
            if (dialogueUI != null && dialogueUI.IsConversationActive)
                return;

            if (!WasInteractPressedThisFrame())
                return;

            NPCDialogue closestNPC = FindClosestNPC();
            if (closestNPC != null)
                closestNPC.TryStartConversation(transform);
        }

        private NPCDialogue FindClosestNPC()
        {
            Vector2 origin = interactionOrigin != null ? interactionOrigin.position : transform.position;
            Collider2D[] hits = Physics2D.OverlapCircleAll(origin, interactionRadius, npcLayerMask);
            NPCDialogue closest = null;
            float closestDistanceSquared = float.PositiveInfinity;

            for (int i = 0; i < hits.Length; i++)
            {
                NPCDialogue npc = hits[i].GetComponentInParent<NPCDialogue>();
                if (npc == null || !npc.HasDialogue || npc.IsConversationActive)
                    continue;

                float distanceSquared = ((Vector2)npc.transform.position - origin).sqrMagnitude;
                if (distanceSquared < closestDistanceSquared)
                {
                    closestDistanceSquared = distanceSquared;
                    closest = npc;
                }
            }

            if (closest != null)
                return closest;

            NPCDialogue[] npcs = FindObjectsByType<NPCDialogue>(FindObjectsSortMode.None);
            for (int i = 0; i < npcs.Length; i++)
            {
                NPCDialogue npc = npcs[i];
                if (npc == null || !npc.HasDialogue || npc.IsConversationActive)
                    continue;

                float distanceSquared = ((Vector2)npc.transform.position - origin).sqrMagnitude;
                if (distanceSquared > interactionRadius * interactionRadius || distanceSquared >= closestDistanceSquared)
                    continue;

                closestDistanceSquared = distanceSquared;
                closest = npc;
            }

            return closest;
        }

        private bool WasInteractPressedThisFrame()
        {
            if (interactAction != null && interactAction.WasPressedThisFrame())
                return true;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
                return true;

            Gamepad gamepad = Gamepad.current;
            return gamepad != null && gamepad.buttonNorth.wasPressedThisFrame;
        }

        private void ResolveInputAction()
        {
            if (inputActions == null)
                return;

            actionMap = inputActions.FindActionMap(actionMapName, false);
            interactAction = actionMap != null ? actionMap.FindAction(interactActionName, false) : null;
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 origin = interactionOrigin != null ? interactionOrigin.position : transform.position;
            Gizmos.color = new Color(1f, 0.82f, 0.28f, 0.35f);
            Gizmos.DrawWireSphere(origin, interactionRadius);
        }
    }
}
