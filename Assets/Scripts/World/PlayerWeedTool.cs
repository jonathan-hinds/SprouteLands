using MyProject.Items;
using MyProject.Player;
using MyProject.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MyProject.World
{
    [DisallowMultipleComponent]
    public sealed class PlayerWeedTool : MonoBehaviour
    {
        [Header("Input")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string actionMapName = "Player";
        [SerializeField] private string weedActionName = "Attack";

        [Header("Targeting")]
        [SerializeField] private Transform interactionOrigin;
        [SerializeField] private WeedTilemap weedTilemap;
        [SerializeField] private PlayerHoeAnimator hoeAnimator;
        [SerializeField] private PlayerToolLoadout toolLoadout;
        [SerializeField, Min(0.1f)] private float reach = 0.9f;
        [SerializeField, Min(0.05f)] private float searchRadius = 0.55f;
        [SerializeField, Min(0.01f)] private float useCooldown = 0.18f;

        private TopDownPlayerController playerController;
        private InputActionMap actionMap;
        private InputAction weedAction;
        private bool enabledActionMap;
        private bool isUsingHoe;
        private float nextUseTime;

        private void Reset()
        {
            interactionOrigin = transform;
            playerController = GetComponent<TopDownPlayerController>();
            hoeAnimator = GetComponent<PlayerHoeAnimator>();
            toolLoadout = GetComponent<PlayerToolLoadout>();
        }

        private void Awake()
        {
            if (interactionOrigin == null)
                interactionOrigin = transform;

            if (playerController == null)
                playerController = GetComponent<TopDownPlayerController>();

            if (hoeAnimator == null)
                hoeAnimator = GetComponent<PlayerHoeAnimator>();

            if (toolLoadout == null)
                toolLoadout = GetComponent<PlayerToolLoadout>();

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
            if (isUsingHoe || Time.time < nextUseTime || !WasWeedPressedThisFrame())
                return;

            if (playerController != null && playerController.IsMovementLocked)
                return;

            DialogueUIController dialogueUi = DialogueUIController.Instance;
            if (dialogueUi != null && dialogueUi.IsConversationActive)
                return;

            if (!HasHoeEquipped())
                return;

            TryUseHoe();
        }

        public void Configure(
            InputActionAsset actions,
            string mapName,
            string actionName,
            WeedTilemap targetTilemap,
            PlayerHoeAnimator targetHoeAnimator,
            PlayerToolLoadout targetToolLoadout,
            float targetReach,
            float targetSearchRadius)
        {
            inputActions = actions;
            actionMapName = string.IsNullOrWhiteSpace(mapName) ? "Player" : mapName.Trim();
            weedActionName = string.IsNullOrWhiteSpace(actionName) ? "Attack" : actionName.Trim();
            weedTilemap = targetTilemap;
            hoeAnimator = targetHoeAnimator;
            toolLoadout = targetToolLoadout;
            reach = Mathf.Max(0.1f, targetReach);
            searchRadius = Mathf.Max(0.05f, targetSearchRadius);
            ResolveInputAction();
        }

        private void TryUseHoe()
        {
            if (weedTilemap == null)
                weedTilemap = FindFirstObjectByType<WeedTilemap>();

            if (weedTilemap == null)
                return;

            Vector2 facing = playerController != null ? playerController.FacingDirection : Vector2.down;
            if (facing.sqrMagnitude <= 0.0001f)
                facing = Vector2.down;

            Vector2 origin = interactionOrigin != null ? interactionOrigin.position : transform.position;
            Vector2 target = origin + facing.normalized * reach;

            if (!weedTilemap.HasWeedNear(target, searchRadius))
                return;

            isUsingHoe = true;
            nextUseTime = Time.time + useCooldown;

            if (hoeAnimator == null)
                hoeAnimator = GetComponent<PlayerHoeAnimator>();

            bool animationStarted = hoeAnimator != null && hoeAnimator.Play(facing, () => weedTilemap.TryBreakClosest(target, searchRadius));
            if (animationStarted)
            {
                float animationDuration = Mathf.Max(useCooldown, hoeAnimator.Duration);
                Invoke(nameof(FinishHoeUse), animationDuration);
                return;
            }

            weedTilemap.TryBreakClosest(target, searchRadius);
            FinishHoeUse();
        }

        private void FinishHoeUse()
        {
            isUsingHoe = false;
        }

        private bool HasHoeEquipped()
        {
            if (toolLoadout == null)
                toolLoadout = GetComponent<PlayerToolLoadout>();

            return toolLoadout != null && toolLoadout.HasActiveTool(ToolKind.Hoe);
        }

        private bool WasWeedPressedThisFrame()
        {
            if (weedAction != null && weedAction.WasPressedThisFrame())
                return true;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.fKey.wasPressedThisFrame)
                return true;

            Gamepad gamepad = Gamepad.current;
            return gamepad != null && gamepad.buttonWest.wasPressedThisFrame;
        }

        private void ResolveInputAction()
        {
            if (inputActions == null)
                return;

            actionMap = inputActions.FindActionMap(actionMapName, false);
            weedAction = actionMap != null ? actionMap.FindAction(weedActionName, false) : null;
        }
    }
}
