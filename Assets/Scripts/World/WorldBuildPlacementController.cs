using System.Collections.Generic;
using MyProject.Audio;
using MyProject.Crafting;
using MyProject.Items;
using MyProject.Player;
using MyProject.Tiles;
using MyProject.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

namespace MyProject.World
{
    [DisallowMultipleComponent]
    public sealed class WorldBuildPlacementController : MonoBehaviour
    {
        private readonly struct PlacementValidation
        {
            public PlacementValidation(bool hasEnoughMaterials, bool geometryValid, string reason)
            {
                HasEnoughMaterials = hasEnoughMaterials;
                GeometryValid = geometryValid;
                Reason = reason;
            }

            public bool HasEnoughMaterials { get; }
            public bool GeometryValid { get; }
            public bool IsValid => HasEnoughMaterials && GeometryValid;
            public string Reason { get; }
        }

        [Header("References")]
        [SerializeField] private Inventory inventory;
        [SerializeField] private TopDownPlayerController playerController;

        [Header("Input")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string actionMapName = "Player";
        [SerializeField] private string moveActionName = "Move";
        [SerializeField] private string confirmActionName = "Attack";
        [SerializeField] private string cancelActionName = "ToolWheel";
        [SerializeField, Range(0.1f, 1f)] private float directionThreshold = 0.55f;
        [SerializeField, Min(0.05f)] private float inputRepeatDelay = 0.16f;

        [Header("Tilemaps")]
        [SerializeField] private string soilTilemapName = "Soil Tilemap";
        [SerializeField] private string[] landTilemapNames = { "Soil Tilemap", "Grass Overlay Tilemap" };
        [SerializeField] private string waterTilemapName = "Water Tilemap";
        [SerializeField] private string weedsTilemapName = "Weeds Tilemap";
        [SerializeField] private string mineralsTilemapName = "Minerals Tilemap";

        [Header("Feedback")]
        [SerializeField] private Color validFeedbackColor = new(0.94f, 1f, 0.78f, 1f);
        [SerializeField] private Color invalidFeedbackColor = new(1f, 0.42f, 0.34f, 1f);
        [SerializeField, Min(0.02f)] private float feedbackCharacterSize = 0.11f;
        [SerializeField] private Vector2 feedbackSideOffset = new(0.75f, 0.62f);
        [SerializeField, Min(0f)] private float placementContactPadding = 0.08f;
        [SerializeField] private bool showSoilContactPreview = true;
        [SerializeField] private Color soilContactPreviewColor = new(1f, 0.9f, 0.24f, 0.72f);
        [SerializeField] private Color gapPreviewColor = new(0.28f, 0.72f, 1f, 0.58f);
        [SerializeField] private Color blockedPreviewColor = new(1f, 0.18f, 0.12f, 0.72f);

        private readonly List<SpriteRenderer> previewRenderers = new();
        private readonly HashSet<Vector3Int> occupiedBridgeCells = new();

        private InputActionMap actionMap;
        private InputAction moveAction;
        private InputAction confirmAction;
        private InputAction cancelAction;
        private bool enabledActionMap;
        private readonly List<Tilemap> landTilemaps = new();
        private Tilemap soilTilemap;
        private Tilemap waterTilemap;
        private Tilemap weedsTilemap;
        private Tilemap mineralsTilemap;
        private Transform previewRoot;
        private TextMesh feedbackText;
        private MeshRenderer feedbackRenderer;
        private Transform placedRoot;
        private CraftingRecipeDefinition activeRecipe;
        private WorldBuildableDefinition activeBuildable;
        private Vector2Int buildDirection = Vector2Int.down;
        private Vector3Int startCell;
        private int segmentCount = 1;
        private bool lockedPlayerForPlacement;
        private float nextAdjustTime;
        private int lastAdjustDirection;

        public bool IsPlacing => activeRecipe != null;

        private void Awake()
        {
            ResolveReferences();
            ResolveInputActions();
            ResolveTilemaps();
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
            CancelPlacement();

            if (enabledActionMap && actionMap != null)
                actionMap.Disable();

            enabledActionMap = false;
        }

        private void Update()
        {
            if (!IsPlacing)
                return;

            if (WasCancelPressedThisFrame())
            {
                CancelPlacement();
                return;
            }

            HandleLengthInput();

            if (WasConfirmPressedThisFrame())
                TryCommitPlacement();
        }

        public void Configure(
            Inventory targetInventory,
            TopDownPlayerController targetPlayer,
            InputActionAsset actions,
            string mapName,
            string moveAction,
            string confirmAction,
            string cancelAction,
            string soilMapName,
            string[] landMapNames,
            string waterMapName,
            string weedsMapName,
            string mineralsMapName)
        {
            inventory = targetInventory;
            playerController = targetPlayer;
            inputActions = actions;
            actionMapName = string.IsNullOrWhiteSpace(mapName) ? "Player" : mapName.Trim();
            moveActionName = string.IsNullOrWhiteSpace(moveAction) ? "Move" : moveAction.Trim();
            confirmActionName = string.IsNullOrWhiteSpace(confirmAction) ? "Attack" : confirmAction.Trim();
            cancelActionName = string.IsNullOrWhiteSpace(cancelAction) ? "ToolWheel" : cancelAction.Trim();
            soilTilemapName = string.IsNullOrWhiteSpace(soilMapName) ? "Soil Tilemap" : soilMapName.Trim();
            landTilemapNames = landMapNames != null && landMapNames.Length > 0
                ? landMapNames
                : new[] { soilTilemapName, "Grass Overlay Tilemap" };
            waterTilemapName = string.IsNullOrWhiteSpace(waterMapName) ? "Water Tilemap" : waterMapName.Trim();
            weedsTilemapName = string.IsNullOrWhiteSpace(weedsMapName) ? "Weeds Tilemap" : weedsMapName.Trim();
            mineralsTilemapName = string.IsNullOrWhiteSpace(mineralsMapName) ? "Minerals Tilemap" : mineralsMapName.Trim();

            ResolveInputActions();
            ResolveTilemaps();
        }

        public bool BeginPlacement(CraftingRecipeDefinition recipe)
        {
            if (recipe == null || recipe.RecipeType != CraftingRecipeType.World || recipe.WorldBuildable == null)
                return false;

            ResolveReferences();
            ResolveTilemaps();

            if (inventory == null || playerController == null || !recipe.CanCraft(inventory, 1))
                return false;

            if (IsPlacing)
                CancelPlacement();

            activeRecipe = recipe;
            activeBuildable = recipe.WorldBuildable;
            buildDirection = GetCardinalDirection(playerController.FacingDirection);
            startCell = GetPlayerCell() + new Vector3Int(buildDirection.x, buildDirection.y, 0);
            segmentCount = activeBuildable.MinSegments;
            nextAdjustTime = 0f;
            lastAdjustDirection = 0;

            LockPlayer();
            EnsurePreviewRoot();
            RefreshPreview();
            GameAudio.PlaySelection();
            return true;
        }

        public void CancelPlacement()
        {
            if (!IsPlacing)
                return;

            ClearPreview();
            activeRecipe = null;
            activeBuildable = null;
            UnlockPlayer();
            lastAdjustDirection = 0;
        }

        private void TryCommitPlacement()
        {
            if (!IsPlacing)
                return;

            PlacementValidation validation = ValidatePlacement();
            if (!validation.IsValid)
            {
                RefreshPreview();
                return;
            }

            if (!activeRecipe.TryConsumeRequirements(inventory, segmentCount))
            {
                RefreshPreview();
                return;
            }

            EnsurePlacedRoot();
            List<Vector3Int> placedCells = new(segmentCount);
            for (int i = 0; i < segmentCount; i++)
            {
                Vector3Int cell = GetSegmentCell(i);
                PlaceSegment(cell);
                placedCells.Add(cell);
            }

            RegisterBridgeCellsWithBoundaries(placedCells);
            GameAudio.PlaySelection();
            CancelPlacement();
        }

        private void HandleLengthInput()
        {
            Vector2 input = ReadMoveInput();
            if (input.sqrMagnitude < directionThreshold * directionThreshold)
            {
                lastAdjustDirection = 0;
                nextAdjustTime = 0f;
                return;
            }

            Vector2 normalized = input.normalized;
            Vector2 direction = new(buildDirection.x, buildDirection.y);
            float dot = Vector2.Dot(normalized, direction);
            int adjustDirection = dot > directionThreshold ? 1 : dot < -directionThreshold ? -1 : 0;
            if (adjustDirection == 0)
                return;

            float now = Time.unscaledTime;
            if (adjustDirection == lastAdjustDirection && now < nextAdjustTime)
                return;

            int nextCount = Mathf.Clamp(segmentCount + adjustDirection, activeBuildable.MinSegments, activeBuildable.MaxSegments);
            if (nextCount != segmentCount)
            {
                segmentCount = nextCount;
                RefreshPreview();
            }

            lastAdjustDirection = adjustDirection;
            nextAdjustTime = now + inputRepeatDelay;
        }

        private PlacementValidation ValidatePlacement()
        {
            if (activeRecipe == null || activeBuildable == null)
                return new PlacementValidation(false, false, "No active build.");

            if (soilTilemap == null)
                return new PlacementValidation(HasRequiredMaterials(segmentCount), false, "No Soil Tilemap found.");

            bool hasMaterials = HasRequiredMaterials(segmentCount);
            bool startHasSoil = false;
            bool endHasSoil = false;
            bool hasGapBetweenAnchors = false;

            for (int i = 0; i < segmentCount; i++)
            {
                Vector3Int cell = GetSegmentCell(i);
                Bounds segmentBounds = GetSegmentFootprintBounds(cell);
                bool segmentHasSoil = SegmentFootprintOverlapsSoil(cell);

                if (i == 0)
                    startHasSoil = segmentHasSoil;

                if (i == segmentCount - 1)
                    endHasSoil = segmentHasSoil;

                if (i > 0 && i < segmentCount - 1 && !segmentHasSoil)
                    hasGapBetweenAnchors = true;

                if (occupiedBridgeCells.Contains(cell))
                    return new PlacementValidation(hasMaterials, false, "Bridge already exists here.");

                if (BoundsOverlapsTilemap(weedsTilemap, segmentBounds) || BoundsOverlapsTilemap(mineralsTilemap, segmentBounds))
                    return new PlacementValidation(hasMaterials, false, "Blocked by weeds or minerals.");

                if (ChoppableTree.AnyOverlapsBuildBounds(segmentBounds))
                    return new PlacementValidation(hasMaterials, false, "Blocked by tree.");
            }

            if (!startHasSoil && !endHasSoil)
                return new PlacementValidation(hasMaterials, false, "Bridge must start and stop on soil.");

            if (!startHasSoil)
                return new PlacementValidation(hasMaterials, false, "Bridge start must overlap soil.");

            if (!endHasSoil)
                return new PlacementValidation(hasMaterials, false, "Bridge far end must overlap soil.");

            if (!hasGapBetweenAnchors)
                return new PlacementValidation(hasMaterials, false, "Bridge must cross a gap in the soil.");

            return new PlacementValidation(hasMaterials, true, hasMaterials ? string.Empty : "Not enough materials.");
        }

        private void RefreshPreview()
        {
            if (!IsPlacing || activeBuildable == null)
                return;

            EnsurePreviewRoot();
            EnsurePreviewRendererCount(segmentCount);

            PlacementValidation validation = ValidatePlacement();
            Sprite sprite = activeBuildable.GetSprite(buildDirection);

            for (int i = 0; i < previewRenderers.Count; i++)
            {
                SpriteRenderer renderer = previewRenderers[i];
                bool active = i < segmentCount;
                renderer.gameObject.SetActive(active);
                if (!active)
                    continue;

                Vector3Int cell = GetSegmentCell(i);
                renderer.sprite = sprite;
                renderer.color = GetPreviewColorForSegment(cell, validation);
                renderer.transform.position = GetCellVisualPosition(cell);
                renderer.sortingLayerName = "Default";
                renderer.sortingOrder = CalculateSortingOrder(GetCellCenter(cell).y) + activeBuildable.SortingOrderOffset;
            }

            RefreshFeedback(validation);
        }

        private void PlaceSegment(Vector3Int cell)
        {
            if (activeBuildable == null)
                return;

            GameObject segmentObject = new($"{activeBuildable.DisplayName} Segment");
            segmentObject.transform.SetParent(placedRoot, false);
            segmentObject.transform.position = GetCellVisualPosition(cell);

            SpriteRenderer renderer = segmentObject.AddComponent<SpriteRenderer>();
            renderer.sprite = activeBuildable.GetSprite(buildDirection);
            renderer.color = Color.white;
            renderer.sortingLayerName = "Default";
            renderer.spriteSortPoint = SpriteSortPoint.Pivot;
            renderer.sortingOrder = CalculateSortingOrder(GetCellCenter(cell).y) + activeBuildable.SortingOrderOffset;

            occupiedBridgeCells.Add(cell);
        }

        private static void RegisterBridgeCellsWithBoundaries(IReadOnlyList<Vector3Int> bridgeCells)
        {
            if (bridgeCells == null || bridgeCells.Count == 0)
                return;

            DrawnMapBoundaryCollider2D[] boundaries = FindObjectsByType<DrawnMapBoundaryCollider2D>(FindObjectsSortMode.None);
            for (int i = 0; i < boundaries.Length; i++)
            {
                if (boundaries[i] != null)
                    boundaries[i].RegisterRuntimeOccupiedCells(bridgeCells);
            }
        }

        private void EnsurePreviewRendererCount(int count)
        {
            while (previewRenderers.Count < count)
            {
                GameObject previewObject = new($"Preview Segment {previewRenderers.Count:00}");
                previewObject.transform.SetParent(previewRoot, false);
                SpriteRenderer renderer = previewObject.AddComponent<SpriteRenderer>();
                renderer.spriteSortPoint = SpriteSortPoint.Pivot;
                previewRenderers.Add(renderer);
            }
        }

        private void ClearPreview()
        {
            for (int i = 0; i < previewRenderers.Count; i++)
            {
                if (previewRenderers[i] != null)
                    previewRenderers[i].gameObject.SetActive(false);
            }

            if (feedbackText != null)
                feedbackText.gameObject.SetActive(false);
        }

        private void RefreshFeedback(PlacementValidation validation)
        {
            EnsureFeedbackText();
            if (feedbackText == null)
                return;

            feedbackText.gameObject.SetActive(true);
            feedbackText.text = BuildFeedbackMessage(validation);
            feedbackText.color = validation.IsValid ? validFeedbackColor : invalidFeedbackColor;
            feedbackText.characterSize = feedbackCharacterSize;
            feedbackText.fontSize = 32;
            feedbackText.anchor = TextAnchor.MiddleCenter;
            feedbackText.alignment = TextAlignment.Center;

            Vector3Int latestCell = GetSegmentCell(Mathf.Max(0, segmentCount - 1));
            feedbackText.transform.position = GetFeedbackPosition(latestCell);

            if (feedbackRenderer != null)
            {
                feedbackRenderer.sortingLayerName = "Default";
                feedbackRenderer.sortingOrder = CalculateSortingOrder(feedbackText.transform.position.y) + 300;
            }
        }

        private string BuildFeedbackMessage(PlacementValidation validation)
        {
            string materials = GetMaterialProgressText(segmentCount);
            string soilPattern = GetSoilContactPatternText();
            if (validation.IsValid || string.IsNullOrWhiteSpace(validation.Reason))
                return JoinFeedbackLines(materials, soilPattern);

            if (string.IsNullOrWhiteSpace(materials))
                return JoinFeedbackLines(soilPattern, validation.Reason);

            return JoinFeedbackLines(materials, soilPattern, validation.Reason);
        }

        private string GetMaterialProgressText(int multiplier)
        {
            if (activeRecipe == null || inventory == null)
                return string.Empty;

            List<string> lines = new();
            for (int i = 0; i < activeRecipe.Requirements.Count; i++)
            {
                CraftingIngredient ingredient = activeRecipe.Requirements[i];
                if (ingredient == null || !ingredient.IsValid)
                    continue;

                int available = ingredient.GetAvailableAmount(inventory);
                int required = ingredient.GetRequiredAmount(multiplier);
                lines.Add($"{ingredient.Item.DisplayName} {available}/{required}");
            }

            return string.Join("\n", lines);
        }

        private string GetSoilContactPatternText()
        {
            if (!showSoilContactPreview || soilTilemap == null || segmentCount <= 0)
                return string.Empty;

            List<string> contacts = new(segmentCount);
            for (int i = 0; i < segmentCount; i++)
                contacts.Add(SegmentFootprintOverlapsSoil(GetSegmentCell(i)) ? "S" : "_");

            return $"Soil: {string.Join(" ", contacts)}";
        }

        private static string JoinFeedbackLines(params string[] lines)
        {
            List<string> visibleLines = new();
            for (int i = 0; i < lines.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(lines[i]))
                    visibleLines.Add(lines[i]);
            }

            return string.Join("\n", visibleLines);
        }

        private bool HasRequiredMaterials(int multiplier)
        {
            if (activeRecipe == null || inventory == null)
                return false;

            for (int i = 0; i < activeRecipe.Requirements.Count; i++)
            {
                CraftingIngredient ingredient = activeRecipe.Requirements[i];
                if (ingredient != null && ingredient.IsValid && !ingredient.IsSatisfiedBy(inventory, multiplier))
                    return false;
            }

            return true;
        }

        private Color GetPreviewColorForSegment(Vector3Int cell, PlacementValidation validation)
        {
            if (activeBuildable == null)
                return Color.white;

            if (!showSoilContactPreview)
                return validation.IsValid ? activeBuildable.ValidPreviewColor : activeBuildable.InvalidPreviewColor;

            Bounds segmentBounds = GetSegmentFootprintBounds(cell);
            if (occupiedBridgeCells.Contains(cell)
                || BoundsOverlapsTilemap(weedsTilemap, segmentBounds)
                || BoundsOverlapsTilemap(mineralsTilemap, segmentBounds)
                || ChoppableTree.AnyOverlapsBuildBounds(segmentBounds))
                return blockedPreviewColor;

            return SegmentFootprintOverlapsSoil(cell) ? soilContactPreviewColor : gapPreviewColor;
        }

        private Vector3 GetFeedbackPosition(Vector3Int latestCell)
        {
            Vector3 position = GetCellCenter(latestCell);
            if (Mathf.Abs(buildDirection.x) > Mathf.Abs(buildDirection.y))
                return position + Vector3.up * feedbackSideOffset.y;

            return position + Vector3.right * feedbackSideOffset.x;
        }

        private void EnsureFeedbackText()
        {
            EnsurePreviewRoot();
            if (feedbackText != null)
                return;

            GameObject feedbackObject = new("Placement Feedback");
            feedbackObject.transform.SetParent(previewRoot, false);
            feedbackText = feedbackObject.AddComponent<TextMesh>();
            feedbackRenderer = feedbackObject.GetComponent<MeshRenderer>();
        }

        private Vector3Int GetSegmentCell(int index)
        {
            return startCell + new Vector3Int(buildDirection.x * index, buildDirection.y * index, 0);
        }

        private Vector3Int GetPlayerCell()
        {
            Vector3 playerPosition = playerController != null ? playerController.transform.position : transform.position;
            Tilemap referenceTilemap = GetReferenceTilemap();
            if (referenceTilemap != null)
                return referenceTilemap.WorldToCell(playerPosition);

            Grid grid = FindFirstObjectByType<Grid>();
            if (grid != null)
                return grid.WorldToCell(playerPosition);

            return new Vector3Int(Mathf.FloorToInt(playerPosition.x), Mathf.FloorToInt(playerPosition.y), 0);
        }

        private Vector3 GetCellVisualPosition(Vector3Int cell)
        {
            Tilemap referenceTilemap = GetReferenceTilemap();
            if (referenceTilemap != null)
                return referenceTilemap.GetCellCenterWorld(cell);

            Grid grid = FindFirstObjectByType<Grid>();
            if (grid != null)
                return grid.GetCellCenterWorld(cell);

            return new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);
        }

        private Vector3 GetCellCenter(Vector3Int cell)
        {
            Tilemap referenceTilemap = GetReferenceTilemap();
            if (referenceTilemap != null)
                return referenceTilemap.GetCellCenterWorld(cell);

            Grid grid = FindFirstObjectByType<Grid>();
            if (grid != null)
                return grid.GetCellCenterWorld(cell);

            return new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);
        }

        private Bounds GetCellBounds(Vector3Int cell)
        {
            Vector3 size = Vector3.one;
            Tilemap referenceTilemap = GetReferenceTilemap();
            if (referenceTilemap != null && referenceTilemap.layoutGrid != null)
            {
                Vector3 cellSize = referenceTilemap.layoutGrid.cellSize;
                size = new Vector3(Mathf.Abs(cellSize.x), Mathf.Abs(cellSize.y), 0.1f);
            }

            return new Bounds(GetCellCenter(cell), size);
        }

        private Bounds GetSegmentFootprintBounds(Vector3Int cell)
        {
            return GetSegmentFootprintBounds(cell, true);
        }

        private Bounds GetSegmentFootprintBounds(Vector3Int cell, bool expandForContact)
        {
            // Placement validity uses the logical grid footprint, not visual sprite overhang.
            Bounds bounds = GetCellBounds(cell);
            if (expandForContact)
                bounds.Expand(new Vector3(placementContactPadding * 2f, placementContactPadding * 2f, 0f));

            return bounds;
        }

        private bool SegmentFootprintOverlapsSoil(Vector3Int cell)
        {
            if (soilTilemap == null)
                return false;

            Bounds bounds = GetSegmentFootprintBounds(cell, false);
            return BoundsOverlapsTilemap(soilTilemap, bounds);
        }

        private bool BoundsOverlapsTilemap(Tilemap tilemap, Bounds bounds)
        {
            return BoundsOverlapsTilemap(tilemap, bounds, 0f);
        }

        private bool BoundsOverlapsTilemap(Tilemap tilemap, Bounds bounds, float tilePadding)
        {
            if (tilemap == null)
                return false;

            Vector3 min = bounds.min;
            Vector3 max = bounds.max;
            Vector3Int minCell = tilemap.WorldToCell(min);
            Vector3Int maxCell = tilemap.WorldToCell(max);
            int minX = Mathf.Min(minCell.x, maxCell.x) - 1;
            int maxX = Mathf.Max(minCell.x, maxCell.x) + 1;
            int minY = Mathf.Min(minCell.y, maxCell.y) - 1;
            int maxY = Mathf.Max(minCell.y, maxCell.y) + 1;
            int minZ = tilemap.cellBounds.size.z > 0 ? tilemap.cellBounds.zMin : 0;
            int maxZ = tilemap.cellBounds.size.z > 0 ? tilemap.cellBounds.zMax - 1 : 0;

            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    for (int z = minZ; z <= maxZ; z++)
                    {
                        Vector3Int cell = new(x, y, z);
                        if (!tilemap.HasTile(cell))
                            continue;

                        Bounds tileBounds = GetTileCellBounds(tilemap, cell);
                        tileBounds.Expand(new Vector3(tilePadding * 2f, tilePadding * 2f, 0f));
                        if (!OverlapsWithArea2D(bounds, tileBounds))
                            continue;

                        return true;
                    }
                }
            }

            return false;
        }

        private Bounds GetTileCellBounds(Tilemap tilemap, Vector3Int cell)
        {
            Vector3 size = Vector3.one;
            if (tilemap != null && tilemap.layoutGrid != null)
            {
                Vector3 cellSize = tilemap.layoutGrid.cellSize;
                size = new Vector3(Mathf.Abs(cellSize.x), Mathf.Abs(cellSize.y), 0.1f);
            }

            return new Bounds(tilemap.GetCellCenterWorld(cell), size);
        }

        private static bool OverlapsWithArea2D(Bounds a, Bounds b)
        {
            return a.min.x < b.max.x
                && a.max.x > b.min.x
                && a.min.y < b.max.y
                && a.max.y > b.min.y;
        }

        private Tilemap GetReferenceTilemap()
        {
            if (soilTilemap != null)
                return soilTilemap;

            if (landTilemaps.Count > 0)
                return landTilemaps[0];

            return waterTilemap != null ? waterTilemap : null;
        }

        private Vector2 ReadMoveInput()
        {
            if (moveAction != null)
            {
                Vector2 value = moveAction.ReadValue<Vector2>();
                if (value.sqrMagnitude > 0.001f)
                    return value;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                Vector2 keyboardValue = Vector2.zero;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
                    keyboardValue.y += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
                    keyboardValue.y -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                    keyboardValue.x += 1f;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                    keyboardValue.x -= 1f;

                if (keyboardValue.sqrMagnitude > 0.001f)
                    return keyboardValue.normalized;
            }

            Gamepad gamepad = Gamepad.current;
            return gamepad != null ? gamepad.leftStick.ReadValue() : Vector2.zero;
        }

        private bool WasConfirmPressedThisFrame()
        {
            if (confirmAction != null && confirmAction.WasPressedThisFrame())
                return true;

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                return true;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
                return true;

            Gamepad gamepad = Gamepad.current;
            return gamepad != null && gamepad.buttonSouth.wasPressedThisFrame;
        }

        private bool WasCancelPressedThisFrame()
        {
            if (cancelAction != null && cancelAction.WasPressedThisFrame())
                return true;

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.wasPressedThisFrame)
                return true;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.backspaceKey.wasPressedThisFrame))
                return true;

            Gamepad gamepad = Gamepad.current;
            return gamepad != null && gamepad.buttonEast.wasPressedThisFrame;
        }

        private void LockPlayer()
        {
            if (playerController == null || playerController.IsMovementLocked)
                return;

            playerController.SetMovementLocked(true);
            lockedPlayerForPlacement = true;
        }

        private void UnlockPlayer()
        {
            if (playerController != null && lockedPlayerForPlacement)
                playerController.SetMovementLocked(false);

            lockedPlayerForPlacement = false;
        }

        private void EnsurePreviewRoot()
        {
            if (previewRoot != null)
                return;

            GameObject previewObject = new("World Build Preview");
            previewRoot = previewObject.transform;
        }

        private void EnsurePlacedRoot()
        {
            if (placedRoot != null)
                return;

            string rootName = activeBuildable != null ? activeBuildable.PlacedRootName : "World Builds";
            GameObject rootObject = GameObject.Find(rootName);
            if (rootObject == null)
                rootObject = new GameObject(rootName);

            placedRoot = rootObject.transform;
        }

        private void ResolveReferences()
        {
            if (inventory == null)
                inventory = Inventory.PlayerInventoryOrNull;

            if (playerController == null)
                playerController = FindFirstObjectByType<TopDownPlayerController>();
        }

        private void ResolveInputActions()
        {
            if (inputActions == null)
                return;

            actionMap = inputActions.FindActionMap(actionMapName, false);
            if (actionMap == null)
                return;

            moveAction = actionMap.FindAction(moveActionName, false);
            confirmAction = actionMap.FindAction(confirmActionName, false);
            cancelAction = actionMap.FindAction(cancelActionName, false);
        }

        private void ResolveTilemaps()
        {
            soilTilemap = FindTilemap(soilTilemapName);
            landTilemaps.Clear();
            AddLandTilemap(soilTilemap);

            string[] names = landTilemapNames ?? System.Array.Empty<string>();
            for (int i = 0; i < names.Length; i++)
                AddLandTilemap(FindTilemap(names[i]));

            waterTilemap = FindTilemap(waterTilemapName);
            weedsTilemap = FindTilemap(weedsTilemapName);
            mineralsTilemap = FindTilemap(mineralsTilemapName);
        }

        private void AddLandTilemap(Tilemap tilemap)
        {
            if (tilemap != null && !landTilemaps.Contains(tilemap))
                landTilemaps.Add(tilemap);
        }

        private static Tilemap FindTilemap(string tilemapName)
        {
            if (string.IsNullOrWhiteSpace(tilemapName))
                return null;

            Tilemap[] tilemaps = FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
            for (int i = 0; i < tilemaps.Length; i++)
            {
                if (tilemaps[i] != null && tilemaps[i].name == tilemapName)
                    return tilemaps[i];
            }

            return null;
        }

        private static Vector2Int GetCardinalDirection(Vector2 facing)
        {
            if (Mathf.Abs(facing.x) > Mathf.Abs(facing.y))
                return facing.x >= 0f ? Vector2Int.right : Vector2Int.left;

            return facing.y >= 0f ? Vector2Int.up : Vector2Int.down;
        }

        private static int CalculateSortingOrder(float feetY)
        {
            return 10000 - Mathf.RoundToInt(feetY * 100f);
        }
    }
}
