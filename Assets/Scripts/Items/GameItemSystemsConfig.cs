using UnityEngine;
using UnityEngine.InputSystem;
using MyProject.Player;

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

        [Header("Inventory")]
        [SerializeField, Min(1)] private int inventorySlotCount = 32;
        [SerializeField, Min(1)] private int inventoryColumns = 8;
        [SerializeField, Min(1)] private int inventoryVisibleRows = 4;
        [SerializeField] private Sprite inventoryPanelSprite;
        [SerializeField] private Sprite emptySlotSprite;
        [SerializeField] private Sprite filledSlotSprite;
        [SerializeField] private Font inventoryFont;

        [Header("Weeds")]
        [SerializeField] private HoeAnimationSet hoeAnimationSet;
        [SerializeField] private WeedDropTable weedDropTable;
        [SerializeField] private string weedTilemapName = "Weeds Tilemap";
        [SerializeField] private string legacyFoliageTilemapName = "Foliage Tilemap";
        [SerializeField] private string weedsLayerName = "Weeds";
        [SerializeField, Min(0.1f)] private float weedReach = 0.9f;
        [SerializeField, Min(0.05f)] private float weedSearchRadius = 0.55f;

        public ItemDefinition[] ItemCatalog => itemCatalog;
        public InputActionAsset InputActions => inputActions;
        public string ActionMapName => string.IsNullOrWhiteSpace(actionMapName) ? "Player" : actionMapName.Trim();
        public string InventoryToggleActionName => string.IsNullOrWhiteSpace(inventoryToggleActionName) ? "Inventory" : inventoryToggleActionName.Trim();
        public string WeedActionName => string.IsNullOrWhiteSpace(weedActionName) ? "Attack" : weedActionName.Trim();
        public int InventorySlotCount => Mathf.Max(1, inventorySlotCount);
        public int InventoryColumns => Mathf.Max(1, inventoryColumns);
        public int InventoryVisibleRows => Mathf.Max(1, inventoryVisibleRows);
        public Sprite InventoryPanelSprite => inventoryPanelSprite;
        public Sprite EmptySlotSprite => emptySlotSprite;
        public Sprite FilledSlotSprite => filledSlotSprite;
        public Font InventoryFont => inventoryFont;
        public HoeAnimationSet HoeAnimationSet => hoeAnimationSet;
        public WeedDropTable WeedDropTable => weedDropTable;
        public string WeedTilemapName => string.IsNullOrWhiteSpace(weedTilemapName) ? "Weeds Tilemap" : weedTilemapName.Trim();
        public string LegacyFoliageTilemapName => string.IsNullOrWhiteSpace(legacyFoliageTilemapName) ? "Foliage Tilemap" : legacyFoliageTilemapName.Trim();
        public string WeedsLayerName => string.IsNullOrWhiteSpace(weedsLayerName) ? "Weeds" : weedsLayerName.Trim();
        public float WeedReach => Mathf.Max(0.1f, weedReach);
        public float WeedSearchRadius => Mathf.Max(0.05f, weedSearchRadius);
    }
}
