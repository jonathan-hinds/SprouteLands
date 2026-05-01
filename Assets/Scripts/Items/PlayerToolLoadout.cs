using System;
using MyProject.Player;
using MyProject.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MyProject.Items
{
    [DefaultExecutionOrder(-80)]
    [DisallowMultipleComponent]
    public sealed class PlayerToolLoadout : MonoBehaviour
    {
        public const int DefaultToolSlotCount = 8;

        private static PlayerToolLoadout playerLoadout;

        [Header("Inventory")]
        [SerializeField] private Inventory inventory;
        [SerializeField, Range(1, DefaultToolSlotCount)] private int toolSlotCount = DefaultToolSlotCount;

        [Header("Input")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string actionMapName = "Player";
        [SerializeField] private string previousActionName = "Previous";
        [SerializeField] private string nextActionName = "Next";
        [SerializeField] private string wheelActionName = "ToolWheel";

        [Header("References")]
        [SerializeField] private TopDownPlayerController playerController;

        private InputActionMap actionMap;
        private InputAction previousAction;
        private InputAction nextAction;
        private InputAction wheelAction;
        private bool enabledActionMap;
        private bool isWheelOpen;
        private bool wasWheelHeld;
        private bool lockedPlayerForWheel;
        private int selectedSlotIndex;
        private int wheelPreviewSlotIndex = -1;

        public event Action<int> SelectionChanged;
        public event Action<bool> WheelVisibilityChanged;
        public event Action<int> WheelPreviewChanged;

        public static PlayerToolLoadout PlayerLoadoutOrNull
        {
            get
            {
                if (playerLoadout == null)
                    playerLoadout = FindFirstObjectByType<PlayerToolLoadout>();

                return playerLoadout;
            }
        }

        public int ToolSlotCount => Mathf.Clamp(toolSlotCount, 1, DefaultToolSlotCount);
        public int SelectedSlotIndex => Mathf.Clamp(selectedSlotIndex, 0, ToolSlotCount - 1);
        public int WheelPreviewSlotIndex => wheelPreviewSlotIndex;
        public ItemDefinition ActiveItem => GetItemAt(SelectedSlotIndex);

        private void Reset()
        {
            inventory = GetComponent<Inventory>();
            playerController = GetComponent<TopDownPlayerController>();
        }

        private void Awake()
        {
            if (playerLoadout == null)
                playerLoadout = this;

            ResolveReferences();
            ResolveInputActions();
            selectedSlotIndex = Mathf.Clamp(selectedSlotIndex, 0, ToolSlotCount - 1);
        }

        private void OnEnable()
        {
            ResolveInputActions();

            if (actionMap != null && !actionMap.enabled)
            {
                actionMap.Enable();
                enabledActionMap = true;
            }
        }

        private void OnDisable()
        {
            CloseWheel(false);

            if (enabledActionMap && actionMap != null)
                actionMap.Disable();

            enabledActionMap = false;
            wasWheelHeld = false;
        }

        private void OnDestroy()
        {
            if (playerLoadout == this)
                playerLoadout = null;
        }

        private void Update()
        {
            ResolveReferences();

            if (!isWheelOpen && ShouldIgnoreSelectionInput())
                return;

            HandleWheelInput();

            if (!isWheelOpen)
                HandleStepSelectionInput();
        }

        public void Configure(
            Inventory targetInventory,
            TopDownPlayerController targetPlayer,
            InputActionAsset actions,
            string mapName,
            string previousAction,
            string nextAction,
            string wheelAction,
            int slotCount)
        {
            inventory = targetInventory;
            playerController = targetPlayer;
            inputActions = actions;
            actionMapName = string.IsNullOrWhiteSpace(mapName) ? "Player" : mapName.Trim();
            previousActionName = string.IsNullOrWhiteSpace(previousAction) ? "Previous" : previousAction.Trim();
            nextActionName = string.IsNullOrWhiteSpace(nextAction) ? "Next" : nextAction.Trim();
            wheelActionName = string.IsNullOrWhiteSpace(wheelAction) ? "ToolWheel" : wheelAction.Trim();
            toolSlotCount = Mathf.Clamp(slotCount, 1, DefaultToolSlotCount);
            selectedSlotIndex = Mathf.Clamp(selectedSlotIndex, 0, ToolSlotCount - 1);
            ResolveInputActions();
            SelectionChanged?.Invoke(SelectedSlotIndex);
        }

        public ItemStack GetStackAt(int slotIndex)
        {
            if (inventory == null || slotIndex < 0 || slotIndex >= ToolSlotCount || slotIndex >= inventory.Slots.Count)
                return null;

            return inventory.Slots[slotIndex];
        }

        public ItemDefinition GetItemAt(int slotIndex)
        {
            ItemStack stack = GetStackAt(slotIndex);
            return stack != null && !stack.IsEmpty ? stack.Item : null;
        }

        public bool HasActiveTool(ToolKind toolKind)
        {
            ItemDefinition item = ActiveItem;
            return item != null && item.Category == ItemCategory.Tool && item.ToolKind == toolKind;
        }

        public int AddToolReward(ItemDefinition item, int amount, bool selectIfTool)
        {
            if (inventory == null || item == null || amount <= 0)
                return 0;

            int accepted = inventory.AddItem(item, amount, 0, ToolSlotCount);
            if (accepted > 0 && selectIfTool && item.Category == ItemCategory.Tool)
                SelectFirstMatchingItem(item);

            return accepted;
        }

        public bool SelectSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= ToolSlotCount || IsSlotEmpty(slotIndex))
                return false;

            if (selectedSlotIndex == slotIndex)
                return true;

            selectedSlotIndex = slotIndex;
            SelectionChanged?.Invoke(SelectedSlotIndex);
            return true;
        }

        public bool SelectNextOccupiedSlot()
        {
            return SelectOffset(1);
        }

        public bool SelectPreviousOccupiedSlot()
        {
            return SelectOffset(-1);
        }

        private void HandleWheelInput()
        {
            bool wheelHeld = IsWheelHeld();

            if (wheelHeld && !wasWheelHeld)
                OpenWheel();

            if (wheelHeld && isWheelOpen)
                UpdateWheelPreview();

            if (!wheelHeld && wasWheelHeld && isWheelOpen)
                CloseWheel(true);

            wasWheelHeld = wheelHeld;
        }

        private void HandleStepSelectionInput()
        {
            if (WasPreviousPressedThisFrame())
                SelectPreviousOccupiedSlot();
            else if (WasNextPressedThisFrame())
                SelectNextOccupiedSlot();
        }

        private void OpenWheel()
        {
            if (isWheelOpen)
                return;

            isWheelOpen = true;
            wheelPreviewSlotIndex = SelectedSlotIndex;
            LockPlayerForWheel();
            WheelVisibilityChanged?.Invoke(true);
            WheelPreviewChanged?.Invoke(wheelPreviewSlotIndex);
        }

        private void CloseWheel(bool commitSelection)
        {
            if (!isWheelOpen)
                return;

            if (commitSelection && wheelPreviewSlotIndex >= 0)
                SelectSlot(wheelPreviewSlotIndex);

            isWheelOpen = false;
            wheelPreviewSlotIndex = -1;
            UnlockPlayerForWheel();
            WheelPreviewChanged?.Invoke(wheelPreviewSlotIndex);
            WheelVisibilityChanged?.Invoke(false);
        }

        private void UpdateWheelPreview()
        {
            Vector2 direction = GetWheelDirection();
            int previewIndex = direction.sqrMagnitude > 0.2f ? GetSlotIndexFromDirection(direction) : SelectedSlotIndex;

            if (previewIndex == wheelPreviewSlotIndex)
                return;

            wheelPreviewSlotIndex = previewIndex;
            WheelPreviewChanged?.Invoke(wheelPreviewSlotIndex);
        }

        private int GetSlotIndexFromDirection(Vector2 direction)
        {
            float segmentSize = 360f / ToolSlotCount;
            float angle = Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
            if (angle < 0f)
                angle += 360f;

            return Mathf.RoundToInt(angle / segmentSize) % ToolSlotCount;
        }

        private Vector2 GetWheelDirection()
        {
            Gamepad gamepad = Gamepad.current;
            if (gamepad != null)
            {
                Vector2 rightStick = gamepad.rightStick.ReadValue();
                if (rightStick.sqrMagnitude > 0.18f)
                    return rightStick.normalized;

                Vector2 leftStick = gamepad.leftStick.ReadValue();
                if (leftStick.sqrMagnitude > 0.18f)
                    return leftStick.normalized;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null)
                return Vector2.zero;

            Vector2 screenCenter = new(Screen.width * 0.5f, Screen.height * 0.5f);
            Vector2 mouseDirection = mouse.position.ReadValue() - screenCenter;
            return mouseDirection.sqrMagnitude > 900f ? mouseDirection.normalized : Vector2.zero;
        }

        private bool SelectFirstMatchingItem(ItemDefinition item)
        {
            if (item == null)
                return false;

            for (int i = 0; i < ToolSlotCount; i++)
            {
                ItemDefinition candidate = GetItemAt(i);
                if (candidate != null && candidate.MatchesId(item.ItemId))
                    return SelectSlot(i);
            }

            return false;
        }

        private bool SelectOffset(int offset)
        {
            if (ToolSlotCount <= 0)
                return false;

            int start = SelectedSlotIndex;
            for (int step = 1; step <= ToolSlotCount; step++)
            {
                int candidate = PositiveModulo(start + offset * step, ToolSlotCount);
                if (!IsSlotEmpty(candidate))
                    return SelectSlot(candidate);
            }

            return false;
        }

        private bool IsSlotEmpty(int slotIndex)
        {
            ItemStack stack = GetStackAt(slotIndex);
            return stack == null || stack.IsEmpty;
        }

        private bool ShouldIgnoreSelectionInput()
        {
            DialogueUIController dialogueUi = DialogueUIController.Instance;
            if (dialogueUi != null && dialogueUi.IsConversationActive)
                return true;

            return playerController != null && playerController.IsMovementLocked;
        }

        private void LockPlayerForWheel()
        {
            if (playerController == null)
                return;

            if (!playerController.IsMovementLocked)
            {
                playerController.SetMovementLocked(true);
                lockedPlayerForWheel = true;
            }
        }

        private void UnlockPlayerForWheel()
        {
            if (playerController != null && lockedPlayerForWheel)
                playerController.SetMovementLocked(false);

            lockedPlayerForWheel = false;
        }

        private bool WasPreviousPressedThisFrame()
        {
            if (previousAction != null && previousAction.WasPressedThisFrame())
                return true;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.qKey.wasPressedThisFrame)
                return true;

            Gamepad gamepad = Gamepad.current;
            return gamepad != null && gamepad.leftShoulder.wasPressedThisFrame;
        }

        private bool WasNextPressedThisFrame()
        {
            if (nextAction != null && nextAction.WasPressedThisFrame())
                return true;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
                return true;

            Gamepad gamepad = Gamepad.current;
            return gamepad != null && gamepad.rightShoulder.wasPressedThisFrame;
        }

        private bool IsWheelHeld()
        {
            if (wheelAction != null && wheelAction.IsPressed())
                return true;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.rKey.isPressed)
                return true;

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
                return true;

            Gamepad gamepad = Gamepad.current;
            return gamepad != null && gamepad.leftTrigger.ReadValue() > 0.5f;
        }

        private void ResolveReferences()
        {
            if (inventory == null)
                inventory = GetComponent<Inventory>();

            if (playerController == null)
                playerController = GetComponent<TopDownPlayerController>();
        }

        private void ResolveInputActions()
        {
            if (inputActions == null)
                return;

            actionMap = inputActions.FindActionMap(actionMapName, false);
            if (actionMap == null)
                return;

            previousAction = actionMap.FindAction(previousActionName, false);
            nextAction = actionMap.FindAction(nextActionName, false);
            wheelAction = actionMap.FindAction(wheelActionName, false);
        }

        private static int PositiveModulo(int value, int modulo)
        {
            return (value % modulo + modulo) % modulo;
        }
    }
}
