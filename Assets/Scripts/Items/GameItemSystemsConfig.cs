using UnityEngine;
using UnityEngine.InputSystem;
using MyProject.Crafting;
using MyProject.Player;
using MyProject.World;

namespace MyProject.Items
{
    [CreateAssetMenu(menuName = "Items/Game Item Systems Config", fileName = "Game Item Systems Config")]
    public sealed class GameItemSystemsConfig : ScriptableObject
    {
        [Header("Catalog")]
        [SerializeField] private ItemDefinition[] itemCatalog = System.Array.Empty<ItemDefinition>();

        [Header("Input")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string actionMapName = "Player";
        [SerializeField] private string inventoryToggleActionName = "Inventory";
        [SerializeField] private string weedActionName = "Attack";
        [SerializeField] private string toolPreviousActionName = "Previous";
        [SerializeField] private string toolNextActionName = "Next";
        [SerializeField] private string toolWheelActionName = "ToolWheel";

        [Header("Inventory")]
        [SerializeField, Min(1)] private int inventorySlotCount = 32;
        [SerializeField, Min(1)] private int inventoryColumns = 8;
        [SerializeField, Min(1)] private int inventoryVisibleRows = 4;
        [SerializeField] private Sprite inventoryPanelSprite;
        [SerializeField] private Sprite emptySlotSprite;
        [SerializeField] private Sprite filledSlotSprite;
        [SerializeField] private Font inventoryFont;

        [Header("Crafting")]
        [SerializeField] private string craftingToggleActionName = "Crafting";
        [SerializeField] private CraftingRecipeDefinition[] craftingRecipes = System.Array.Empty<CraftingRecipeDefinition>();
        [SerializeField] private Sprite craftingAvailableRequirementSlotSprite;
        [SerializeField] private Sprite craftingMissingRequirementSlotSprite;

        [Header("Tool Loadout")]
        [SerializeField, Range(1, PlayerToolLoadout.DefaultToolSlotCount)] private int toolSlotCount = PlayerToolLoadout.DefaultToolSlotCount;
        [SerializeField] private Sprite toolSlotSprite;
        [SerializeField] private Sprite lootRewardSlotSprite;

        [Header("Weeds")]
        [SerializeField] private HoeAnimationSet hoeAnimationSet;
        [SerializeField] private WeedDropTable weedDropTable;
        [SerializeField] private string weedTilemapName = "Weeds Tilemap";
        [SerializeField] private string legacyFoliageTilemapName = "Foliage Tilemap";
        [SerializeField] private string weedsLayerName = "Weeds";
        [SerializeField, Min(0.1f)] private float weedReach = 0.9f;
        [SerializeField, Min(0.05f)] private float weedSearchRadius = 0.55f;

        [Header("Logging")]
        [SerializeField] private string axeActionName = "Attack";
        [SerializeField] private AxeToolProfile[] axeToolProfiles = System.Array.Empty<AxeToolProfile>();
        [SerializeField] private TreeDefinition starterTreeDefinition;
        [SerializeField] private string treeContainerName = "Trees";
        [SerializeField] private Vector2[] starterTreePositions = System.Array.Empty<Vector2>();

        [Header("World Building")]
        [SerializeField] private string worldBuildMoveActionName = "Move";
        [SerializeField] private string worldBuildConfirmActionName = "Attack";
        [SerializeField] private string worldBuildCancelActionName = "ToolWheel";
        [SerializeField] private string soilTilemapName = "Soil Tilemap";
        [SerializeField] private string[] worldBuildLandTilemapNames = { "Soil Tilemap", "Grass Overlay Tilemap" };
        [SerializeField] private string waterTilemapName = "Water Tilemap";
        [SerializeField] private string mineralsTilemapName = "Minerals Tilemap";

        public ItemDefinition[] ItemCatalog => itemCatalog;
        public InputActionAsset InputActions => inputActions;
        public string ActionMapName => string.IsNullOrWhiteSpace(actionMapName) ? "Player" : actionMapName.Trim();
        public string InventoryToggleActionName => string.IsNullOrWhiteSpace(inventoryToggleActionName) ? "Inventory" : inventoryToggleActionName.Trim();
        public string WeedActionName => string.IsNullOrWhiteSpace(weedActionName) ? "Attack" : weedActionName.Trim();
        public string AxeActionName => string.IsNullOrWhiteSpace(axeActionName) ? WeedActionName : axeActionName.Trim();
        public string ToolPreviousActionName => string.IsNullOrWhiteSpace(toolPreviousActionName) ? "Previous" : toolPreviousActionName.Trim();
        public string ToolNextActionName => string.IsNullOrWhiteSpace(toolNextActionName) ? "Next" : toolNextActionName.Trim();
        public string ToolWheelActionName => string.IsNullOrWhiteSpace(toolWheelActionName) ? "ToolWheel" : toolWheelActionName.Trim();
        public int InventorySlotCount => Mathf.Max(1, inventorySlotCount);
        public int InventoryColumns => Mathf.Max(1, inventoryColumns);
        public int InventoryVisibleRows => Mathf.Max(1, inventoryVisibleRows);
        public Sprite InventoryPanelSprite => inventoryPanelSprite;
        public Sprite EmptySlotSprite => emptySlotSprite;
        public Sprite FilledSlotSprite => filledSlotSprite;
        public Font InventoryFont => inventoryFont;
        public string CraftingToggleActionName => string.IsNullOrWhiteSpace(craftingToggleActionName) ? "Crafting" : craftingToggleActionName.Trim();
        public CraftingRecipeDefinition[] CraftingRecipes => craftingRecipes ?? System.Array.Empty<CraftingRecipeDefinition>();
        public Sprite CraftingAvailableRequirementSlotSprite => craftingAvailableRequirementSlotSprite != null ? craftingAvailableRequirementSlotSprite : filledSlotSprite;
        public Sprite CraftingMissingRequirementSlotSprite => craftingMissingRequirementSlotSprite != null ? craftingMissingRequirementSlotSprite : emptySlotSprite;
        public int ToolSlotCount => Mathf.Clamp(toolSlotCount, 1, PlayerToolLoadout.DefaultToolSlotCount);
        public Sprite ToolSlotSprite => toolSlotSprite != null ? toolSlotSprite : emptySlotSprite;
        public Sprite LootRewardSlotSprite => lootRewardSlotSprite != null ? lootRewardSlotSprite : emptySlotSprite;
        public HoeAnimationSet HoeAnimationSet => hoeAnimationSet;
        public WeedDropTable WeedDropTable => weedDropTable;
        public string WeedTilemapName => string.IsNullOrWhiteSpace(weedTilemapName) ? "Weeds Tilemap" : weedTilemapName.Trim();
        public string LegacyFoliageTilemapName => string.IsNullOrWhiteSpace(legacyFoliageTilemapName) ? "Foliage Tilemap" : legacyFoliageTilemapName.Trim();
        public string WeedsLayerName => string.IsNullOrWhiteSpace(weedsLayerName) ? "Weeds" : weedsLayerName.Trim();
        public float WeedReach => Mathf.Max(0.1f, weedReach);
        public float WeedSearchRadius => Mathf.Max(0.05f, weedSearchRadius);
        public AxeToolProfile[] AxeToolProfiles => axeToolProfiles ?? System.Array.Empty<AxeToolProfile>();
        public TreeDefinition StarterTreeDefinition => starterTreeDefinition;
        public string TreeContainerName => string.IsNullOrWhiteSpace(treeContainerName) ? "Trees" : treeContainerName.Trim();
        public Vector2[] StarterTreePositions => starterTreePositions ?? System.Array.Empty<Vector2>();
        public string WorldBuildMoveActionName => string.IsNullOrWhiteSpace(worldBuildMoveActionName) ? "Move" : worldBuildMoveActionName.Trim();
        public string WorldBuildConfirmActionName => string.IsNullOrWhiteSpace(worldBuildConfirmActionName) ? "Attack" : worldBuildConfirmActionName.Trim();
        public string WorldBuildCancelActionName => string.IsNullOrWhiteSpace(worldBuildCancelActionName) ? "ToolWheel" : worldBuildCancelActionName.Trim();
        public string SoilTilemapName => string.IsNullOrWhiteSpace(soilTilemapName) ? "Soil Tilemap" : soilTilemapName.Trim();
        public string[] WorldBuildLandTilemapNames => worldBuildLandTilemapNames != null && worldBuildLandTilemapNames.Length > 0
            ? worldBuildLandTilemapNames
            : new[] { SoilTilemapName, "Grass Overlay Tilemap" };
        public string WaterTilemapName => string.IsNullOrWhiteSpace(waterTilemapName) ? "Water Tilemap" : waterTilemapName.Trim();
        public string MineralsTilemapName => string.IsNullOrWhiteSpace(mineralsTilemapName) ? "Minerals Tilemap" : mineralsTilemapName.Trim();
    }
}
