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

            PlayerToolLoadout toolLoadout = EnsurePlayerToolLoadout(player, inventory, config);
            PlayerToolSpriteAnimator toolAnimator = EnsurePlayerToolAnimator(player);
            LoggingMinigameUIController loggingMinigameUi = EnsureLoggingMinigameUi(config);
            WeedTilemap weedTilemap = EnsureWeedTilemap(config);
            EnsurePlayerWeedTool(player, weedTilemap, hoeAnimator, toolLoadout, config);
            EnsurePlayerAxeTool(player, toolLoadout, toolAnimator, loggingMinigameUi, config);
            EnsureStarterTrees(config);
            EnsureInventoryUi(player, inventory, config);
            WorldBuildPlacementController worldBuildPlacement = EnsureWorldBuildPlacementController(player, inventory, config);
            EnsureCraftingUi(player, inventory, worldBuildPlacement, config);
            EnsureToolHotbarUi(inventory, toolLoadout, config);
            EnsureToolWheelUi(inventory, toolLoadout, config);
            EnsureLootRewardBannerUi(config);
        }

        private static PlayerToolLoadout EnsurePlayerToolLoadout(
            TopDownPlayerController player,
            Inventory inventory,
            GameItemSystemsConfig config)
        {
            PlayerToolLoadout toolLoadout = player.GetComponent<PlayerToolLoadout>();
            if (toolLoadout == null)
                toolLoadout = player.gameObject.AddComponent<PlayerToolLoadout>();

            toolLoadout.Configure(
                inventory,
                player,
                config.InputActions,
                config.ActionMapName,
                config.ToolPreviousActionName,
                config.ToolNextActionName,
                config.ToolWheelActionName,
                config.ToolSlotCount);

            return toolLoadout;
        }

        private static PlayerToolSpriteAnimator EnsurePlayerToolAnimator(TopDownPlayerController player)
        {
            PlayerToolSpriteAnimator toolAnimator = player.GetComponent<PlayerToolSpriteAnimator>();
            if (toolAnimator == null)
                toolAnimator = player.gameObject.AddComponent<PlayerToolSpriteAnimator>();

            return toolAnimator;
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
            PlayerToolLoadout toolLoadout,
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
                toolLoadout,
                config.WeedReach,
                config.WeedSearchRadius);
        }

        private static void EnsurePlayerAxeTool(
            TopDownPlayerController player,
            PlayerToolLoadout toolLoadout,
            PlayerToolSpriteAnimator toolAnimator,
            LoggingMinigameUIController loggingMinigameUi,
            GameItemSystemsConfig config)
        {
            PlayerAxeTool axeTool = player.GetComponent<PlayerAxeTool>();
            if (axeTool == null)
                axeTool = player.gameObject.AddComponent<PlayerAxeTool>();

            axeTool.Configure(
                config.InputActions,
                config.ActionMapName,
                config.AxeActionName,
                toolLoadout,
                toolAnimator,
                loggingMinigameUi,
                config.AxeToolProfiles);
        }

        private static LoggingMinigameUIController EnsureLoggingMinigameUi(GameItemSystemsConfig config)
        {
            LoggingMinigameUIController minigameUi = Object.FindFirstObjectByType<LoggingMinigameUIController>();
            if (minigameUi == null)
            {
                GameObject uiObject = new GameObject("Logging Minigame UI");
                minigameUi = uiObject.AddComponent<LoggingMinigameUIController>();
            }

            minigameUi.Configure(config.InputActions, config.ActionMapName, config.AxeActionName);
            return minigameUi;
        }

        private static void EnsureStarterTrees(GameItemSystemsConfig config)
        {
            if (config.StarterTreeDefinition == null || config.StarterTreePositions.Length == 0)
                return;

            if (Object.FindFirstObjectByType<ChoppableTree>() != null)
                return;

            GameObject container = GameObject.Find(config.TreeContainerName);
            if (container == null)
                container = new GameObject(config.TreeContainerName);

            Vector2[] positions = config.StarterTreePositions;
            for (int i = 0; i < positions.Length; i++)
                ChoppableTree.Spawn(config.StarterTreeDefinition, positions[i], container.transform);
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
                config.InventoryVisibleRows,
                config.ToolSlotCount);
        }

        private static WorldBuildPlacementController EnsureWorldBuildPlacementController(
            TopDownPlayerController player,
            Inventory inventory,
            GameItemSystemsConfig config)
        {
            WorldBuildPlacementController placementController = Object.FindFirstObjectByType<WorldBuildPlacementController>();
            if (placementController == null)
            {
                GameObject placementObject = new GameObject("World Build Placement");
                placementController = placementObject.AddComponent<WorldBuildPlacementController>();
            }

            placementController.Configure(
                inventory,
                player,
                config.InputActions,
                config.ActionMapName,
                config.WorldBuildMoveActionName,
                config.WorldBuildConfirmActionName,
                config.WorldBuildCancelActionName,
                config.SoilTilemapName,
                config.WorldBuildLandTilemapNames,
                config.WaterTilemapName,
                config.WeedTilemapName,
                config.MineralsTilemapName);

            return placementController;
        }

        private static void EnsureCraftingUi(
            TopDownPlayerController player,
            Inventory inventory,
            WorldBuildPlacementController worldBuildPlacement,
            GameItemSystemsConfig config)
        {
            CraftingUIController craftingUi = Object.FindFirstObjectByType<CraftingUIController>();
            if (craftingUi == null)
            {
                GameObject uiObject = new GameObject("Crafting UI");
                craftingUi = uiObject.AddComponent<CraftingUIController>();
            }

            craftingUi.Configure(
                inventory,
                player,
                worldBuildPlacement,
                config.InputActions,
                config.ActionMapName,
                config.CraftingToggleActionName,
                config.InventoryPanelSprite,
                config.FilledSlotSprite,
                config.CraftingAvailableRequirementSlotSprite,
                config.CraftingMissingRequirementSlotSprite,
                config.InventoryFont,
                config.CraftingRecipes);
        }

        private static void EnsureToolHotbarUi(
            Inventory inventory,
            PlayerToolLoadout toolLoadout,
            GameItemSystemsConfig config)
        {
            ToolHotbarUIController hotbarUi = Object.FindFirstObjectByType<ToolHotbarUIController>();
            if (hotbarUi == null)
            {
                GameObject uiObject = new GameObject("Tool Hotbar UI");
                hotbarUi = uiObject.AddComponent<ToolHotbarUIController>();
            }

            hotbarUi.Configure(inventory, toolLoadout, config.ToolSlotSprite, config.InventoryFont);
        }

        private static void EnsureToolWheelUi(
            Inventory inventory,
            PlayerToolLoadout toolLoadout,
            GameItemSystemsConfig config)
        {
            ToolWheelUIController wheelUi = Object.FindFirstObjectByType<ToolWheelUIController>();
            if (wheelUi == null)
            {
                GameObject uiObject = new GameObject("Tool Wheel UI");
                wheelUi = uiObject.AddComponent<ToolWheelUIController>();
            }

            wheelUi.Configure(inventory, toolLoadout, config.ToolSlotSprite, config.InventoryFont);
        }

        private static void EnsureLootRewardBannerUi(GameItemSystemsConfig config)
        {
            LootRewardBannerUIController rewardBannerUi = Object.FindFirstObjectByType<LootRewardBannerUIController>();
            if (rewardBannerUi == null)
            {
                GameObject uiObject = new GameObject("Loot Reward Banner UI");
                rewardBannerUi = uiObject.AddComponent<LootRewardBannerUIController>();
            }

            rewardBannerUi.Configure(config.LootRewardSlotSprite, config.InventoryFont);
        }
    }
}
