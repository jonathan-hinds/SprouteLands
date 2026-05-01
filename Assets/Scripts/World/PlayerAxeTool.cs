using MyProject.Items;
using MyProject.Player;
using MyProject.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MyProject.World
{
    [DisallowMultipleComponent]
    public sealed class PlayerAxeTool : MonoBehaviour
    {
        [Header("Input")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string actionMapName = "Player";
        [SerializeField] private string axeActionName = "Attack";

        [Header("Targeting")]
        [SerializeField] private Transform interactionOrigin;
        [SerializeField] private PlayerToolLoadout toolLoadout;
        [SerializeField] private PlayerToolSpriteAnimator toolAnimator;
        [SerializeField] private LoggingMinigameUIController minigameUi;
        [SerializeField] private AxeToolProfile[] axeProfiles = System.Array.Empty<AxeToolProfile>();

        private TopDownPlayerController playerController;
        private InputActionMap actionMap;
        private InputAction axeAction;
        private bool enabledActionMap;
        private bool isUsingAxe;
        private bool lockedPlayerForMinigame;
        private float nextUseTime;
        private ChoppableTree pendingTree;
        private AxeToolProfile pendingProfile;
        private Vector2 pendingFacing;

        private void Reset()
        {
            interactionOrigin = transform;
            playerController = GetComponent<TopDownPlayerController>();
            toolLoadout = GetComponent<PlayerToolLoadout>();
            toolAnimator = GetComponent<PlayerToolSpriteAnimator>();
            minigameUi = FindFirstObjectByType<LoggingMinigameUIController>();
        }

        private void Awake()
        {
            ResolveReferences();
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
            UnlockPlayerForMinigame();

            if (enabledActionMap && actionMap != null)
                actionMap.Disable();

            enabledActionMap = false;
        }

        private void Update()
        {
            if (isUsingAxe || Time.time < nextUseTime || !WasAxePressedThisFrame())
                return;

            if (playerController != null && playerController.IsMovementLocked)
                return;

            DialogueUIController dialogueUi = DialogueUIController.Instance;
            if (dialogueUi != null && dialogueUi.IsConversationActive)
                return;

            AxeToolProfile profile = GetActiveAxeProfile();
            if (profile == null)
                return;

            TryBeginAxeUse(profile);
        }

        public void Configure(
            InputActionAsset actions,
            string mapName,
            string actionName,
            PlayerToolLoadout targetToolLoadout,
            PlayerToolSpriteAnimator targetToolAnimator,
            LoggingMinigameUIController targetMinigameUi,
            AxeToolProfile[] profiles)
        {
            inputActions = actions;
            actionMapName = string.IsNullOrWhiteSpace(mapName) ? "Player" : mapName.Trim();
            axeActionName = string.IsNullOrWhiteSpace(actionName) ? "Attack" : actionName.Trim();
            toolLoadout = targetToolLoadout;
            toolAnimator = targetToolAnimator;
            minigameUi = targetMinigameUi;
            axeProfiles = profiles ?? System.Array.Empty<AxeToolProfile>();
            ResolveReferences();
            ResolveInputAction();
        }

        private void TryBeginAxeUse(AxeToolProfile profile)
        {
            Vector2 facing = playerController != null ? playerController.FacingDirection : Vector2.down;
            if (facing.sqrMagnitude <= 0.0001f)
                facing = Vector2.down;

            Vector2 origin = interactionOrigin != null ? interactionOrigin.position : transform.position;
            Vector2 target = origin + facing.normalized * profile.Reach;

            if (!ChoppableTree.TryFindClosest(target, profile.SearchRadius, out ChoppableTree tree))
                return;

            pendingTree = tree;
            pendingProfile = profile;
            pendingFacing = facing;
            isUsingAxe = true;
            nextUseTime = Time.time + profile.UseCooldown;
            LockPlayerForMinigame();

            if (minigameUi == null)
                minigameUi = FindFirstObjectByType<LoggingMinigameUIController>();

            if (minigameUi != null && minigameUi.Begin(profile.Minigame, OnMinigameCompleted))
                return;

            OnMinigameCompleted(new LoggingMinigameResult(0f, false));
        }

        private void OnMinigameCompleted(LoggingMinigameResult result)
        {
            UnlockPlayerForMinigame();

            ChoppableTree tree = pendingTree;
            AxeToolProfile profile = pendingProfile;
            Vector2 facing = pendingFacing;
            pendingTree = null;
            pendingProfile = null;

            if (profile == null || tree == null || !tree.CanChop)
            {
                FinishAxeUse();
                return;
            }

            float damage = profile.CalculateDamage(result.Quality);
            if (toolAnimator == null)
                toolAnimator = GetComponent<PlayerToolSpriteAnimator>();

            bool animationStarted = toolAnimator != null && toolAnimator.Play(
                profile.AnimationSet,
                facing,
                () => tree.ApplyAxeHit(damage, result.Quality));

            if (animationStarted)
            {
                float animationDuration = Mathf.Max(profile.UseCooldown, toolAnimator.GetDuration(profile.AnimationSet, facing));
                Invoke(nameof(FinishAxeUse), animationDuration);
                return;
            }

            tree.ApplyAxeHit(damage, result.Quality);
            FinishAxeUse();
        }

        private void FinishAxeUse()
        {
            isUsingAxe = false;
        }

        private AxeToolProfile GetActiveAxeProfile()
        {
            if (toolLoadout == null)
                toolLoadout = GetComponent<PlayerToolLoadout>();

            if (toolLoadout == null || !toolLoadout.HasActiveTool(ToolKind.Axe))
                return null;

            ItemDefinition activeItem = toolLoadout.ActiveItem;
            for (int i = 0; i < axeProfiles.Length; i++)
            {
                AxeToolProfile profile = axeProfiles[i];
                if (profile != null && profile.Matches(activeItem))
                    return profile;
            }

            return null;
        }

        private void LockPlayerForMinigame()
        {
            if (playerController == null || playerController.IsMovementLocked)
                return;

            playerController.SetMovementLocked(true);
            lockedPlayerForMinigame = true;
        }

        private void UnlockPlayerForMinigame()
        {
            if (playerController != null && lockedPlayerForMinigame)
                playerController.SetMovementLocked(false);

            lockedPlayerForMinigame = false;
        }

        private bool WasAxePressedThisFrame()
        {
            if (axeAction != null && axeAction.WasPressedThisFrame())
                return true;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.fKey.wasPressedThisFrame)
                return true;

            Gamepad gamepad = Gamepad.current;
            return gamepad != null && gamepad.buttonWest.wasPressedThisFrame;
        }

        private void ResolveReferences()
        {
            if (interactionOrigin == null)
                interactionOrigin = transform;

            if (playerController == null)
                playerController = GetComponent<TopDownPlayerController>();

            if (toolLoadout == null)
                toolLoadout = GetComponent<PlayerToolLoadout>();

            if (toolAnimator == null)
                toolAnimator = GetComponent<PlayerToolSpriteAnimator>();

            if (minigameUi == null)
                minigameUi = FindFirstObjectByType<LoggingMinigameUIController>();
        }

        private void ResolveInputAction()
        {
            if (inputActions == null)
                return;

            actionMap = inputActions.FindActionMap(actionMapName, false);
            axeAction = actionMap != null ? actionMap.FindAction(axeActionName, false) : null;
        }
    }
}
