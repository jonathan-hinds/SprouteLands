using MyProject.Player;
using MyProject.UI;
using MyProject.World;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace MyProject.Items
{
    public static class GameItemSystemsBootstrap
    {
        private const string ConfigResourcePath = "GameItemSystemsConfig";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            GameItemSystemsConfig config = Resources.Load<GameItemSystemsConfig>(ConfigResourcePath);
            if (config == null)
            {
                Debug.LogWarning($"Item systems bootstrap skipped. Missing Resources/{ConfigResourcePath}.asset.");
                return;
            }

            TopDownPlayerController player = Object.FindFirstObjectByType<TopDownPlayerController>();
            if (player == null)
            {
                Debug.LogWarning("Item systems bootstrap skipped. No TopDownPlayerController was found in the scene.");
                return;
            }

            Inventory inventory = player.GetComponent<Inventory>();
            if (inventory == null)
                inventory = player.gameObject.AddComponent<Inventory>();

            inventory.Configure(config.InventorySlotCount);

            PlayerHoeAnimator hoeAnimator = player.GetComponent<PlayerHoeAnimator>();
            if (hoeAnimator == null)
                hoeAnimator = player.gameObject.AddComponent<PlayerHoeAnimator>();

            hoeAnimator.Configure(config.HoeAnimationSet);

            WeedTilemap weedTilemap = EnsureWeedTilemap(config);
            EnsurePlayerWeedTool(player, weedTilemap, hoeAnimator, config);
            EnsureInventoryUi(player, inventory, config);
        }

        private static WeedTilemap EnsureWeedTilemap(GameItemSystemsConfig config)
        {
            Tilemap tilemap = FindTilemap(config.WeedTilemapName);
            if (tilemap == null)
                tilemap = FindTilemap(config.LegacyFoliageTilemapName);

            if (tilemap == null)
                return null;

            tilemap.gameObject.name = config.WeedTilemapName;

            int weedsLayer = LayerMask.NameToLayer(config.WeedsLayerName);
            if (weedsLayer >= 0)
                tilemap.gameObject.layer = weedsLayer;

            WeedTilemap weedTilemap = tilemap.GetComponent<WeedTilemap>();
            if (weedTilemap == null)
                weedTilemap = tilemap.gameObject.AddComponent<WeedTilemap>();

            weedTilemap.Configure(config.WeedDropTable);
            return weedTilemap;
        }

        private static Tilemap FindTilemap(string tilemapName)
        {
            if (string.IsNullOrWhiteSpace(tilemapName))
                return null;

            Tilemap[] tilemaps = Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
            for (int i = 0; i < tilemaps.Length; i++)
            {
                if (tilemaps[i] != null && tilemaps[i].name == tilemapName)
                    return tilemaps[i];
            }

            return null;
        }

        private static void EnsurePlayerWeedTool(
            TopDownPlayerController player,
            WeedTilemap weedTilemap,
            PlayerHoeAnimator hoeAnimator,
            GameItemSystemsConfig config)
        {
            PlayerWeedTool weedTool = player.GetComponent<PlayerWeedTool>();
            if (weedTool == null)
                weedTool = player.gameObject.AddComponent<PlayerWeedTool>();

            weedTool.Configure(
                config.InputActions,
                config.ActionMapName,
                config.WeedActionName,
                weedTilemap,
                hoeAnimator,
                config.WeedReach,
                config.WeedSearchRadius);
        }

        private static void EnsureInventoryUi(
            TopDownPlayerController player,
            Inventory inventory,
            GameItemSystemsConfig config)
        {
            InventoryUIController inventoryUi = Object.FindFirstObjectByType<InventoryUIController>();
            if (inventoryUi == null)
            {
                GameObject uiObject = new GameObject("Inventory UI");
                inventoryUi = uiObject.AddComponent<InventoryUIController>();
            }

            inventoryUi.Configure(
                inventory,
                player,
                config.InputActions,
                config.ActionMapName,
                config.InventoryToggleActionName,
                config.InventoryPanelSprite,
                config.EmptySlotSprite,
                config.FilledSlotSprite,
                config.InventoryFont,
                config.InventoryColumns,
                config.InventoryVisibleRows);
        }
    }
}
