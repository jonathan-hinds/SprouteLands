using System.Collections.Generic;
using System.IO;
using System.Linq;
using MyProject.Rendering;
using MyProject.Tiles;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

namespace MyProject.Editor.Tiles
{
    internal static class DecorationWorldSetup
    {
        private const string SpriteSheetPath = "Assets/Sprites/Tiles/Decoration/Mushrooms, Flowers, Stones.png";
        private const string FoliageTilesFolder = "Assets/Tiles/Decorations/Foliage";
        private const string MineralTilesFolder = "Assets/Tiles/Decorations/Minerals";
        private const string FoliagePalettePath = "Assets/TilePalettes/Foliage.prefab";
        private const string MineralsPalettePath = "Assets/TilePalettes/Minerals.prefab";
        private const string PlayerSpritesFolder = "Assets/Sprites/Player";
        private const string WeedsTilemapName = "Weeds Tilemap";
        private const string LegacyFoliageTilemapName = "Foliage Tilemap";
        private const string WeedsLayerName = "Weeds";
        private const float PlayerFrameSizePixels = 48f;
        private const float PlayerFootPivotYInFramePixels = 16.5f;

        private static readonly HashSet<int> MineralSpriteIndices = new HashSet<int>
        {
            7, 8, 9, 10, 11, 12
        };

        [DidReloadScripts]
        private static void RepairGeneratedAssetsAfterReload()
        {
            EditorApplication.delayCall += () =>
            {
                if (NeedsPaletteRegistration(FoliagePalettePath) ||
                    NeedsPaletteRegistration(MineralsPalettePath) ||
                    NeedsGeneratedTileRefresh() ||
                    NeedsSceneSetupRefresh())
                {
                    RunSetup();
                }
            };
        }

        [MenuItem("Tools/World/Setup Decoration Layers and Palettes")]
        private static void RunSetup()
        {
            if (!File.Exists(SpriteSheetPath))
            {
                Debug.LogWarning($"Decoration setup skipped. Missing sprite sheet: {SpriteSheetPath}");
                return;
            }

            ConfigureSpriteSheet();
            ConfigurePlayerSpriteSheets();
            EnsureFolders();

            List<Sprite> sprites = AssetDatabase.LoadAllAssetsAtPath(SpriteSheetPath)
                .OfType<Sprite>()
                .OrderBy(GetSpriteIndex)
                .ToList();

            if (sprites.Count == 0)
            {
                Debug.LogWarning($"Decoration setup skipped. No sliced sprites found in {SpriteSheetPath}.");
                return;
            }

            List<TileBase> foliageTiles = new List<TileBase>();
            List<TileBase> mineralTiles = new List<TileBase>();

            foreach (Sprite sprite in sprites)
            {
                int index = GetSpriteIndex(sprite);
                if (MineralSpriteIndices.Contains(index))
                    mineralTiles.Add(CreateOrUpdateMineralTile(sprite, index));
                else
                    foliageTiles.Add(CreateOrUpdateFoliageTile(sprite, index));
            }

            DeleteStaleGeneratedTiles(FoliageTilesFolder, "Foliage_", foliageTiles);
            DeleteStaleGeneratedTiles(MineralTilesFolder, "Mineral_", mineralTiles);

            CreateOrUpdatePalette("Foliage", FoliagePalettePath, foliageTiles);
            CreateOrUpdatePalette("Minerals", MineralsPalettePath, mineralTiles);
            ConfigureScene(foliageTiles, mineralTiles);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Decoration setup complete. Foliage tiles: {foliageTiles.Count}, mineral tiles: {mineralTiles.Count}.");
        }

        private static void ConfigureSpriteSheet()
        {
            TextureImporter importer = AssetImporter.GetAtPath(SpriteSheetPath) as TextureImporter;
            if (importer == null)
                return;

            bool changed = false;
            if (!Mathf.Approximately(importer.spritePixelsPerUnit, 16f))
            {
                importer.spritePixelsPerUnit = 16f;
                changed = true;
            }

            if (importer.filterMode != FilterMode.Point)
            {
                importer.filterMode = FilterMode.Point;
                changed = true;
            }

            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                changed = true;
            }

            if (importer.spriteImportMode != SpriteImportMode.Multiple)
            {
                importer.spriteImportMode = SpriteImportMode.Multiple;
                changed = true;
            }

            changed |= ConfigureSpritePivots(importer, _ => new Vector2(0.5f, 0f));

            if (changed)
            {
                EditorUtility.SetDirty(importer);
                importer.SaveAndReimport();
                AssetDatabase.ImportAsset(SpriteSheetPath, ImportAssetOptions.ForceUpdate);
            }
        }

        private static void ConfigurePlayerSpriteSheets()
        {
            if (!AssetDatabase.IsValidFolder(PlayerSpritesFolder))
                return;

            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { PlayerSpritesFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                    continue;

                if (ConfigurePlayerSpriteSheet(importer, path))
                {
                    EditorUtility.SetDirty(importer);
                    importer.SaveAndReimport();
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
            }
        }

        private static bool ConfigurePlayerSpriteSheet(TextureImporter importer, string path)
        {
            bool changed = false;

            if (!Mathf.Approximately(importer.spritePixelsPerUnit, 16f))
            {
                importer.spritePixelsPerUnit = 16f;
                changed = true;
            }

            if (importer.filterMode != FilterMode.Point)
            {
                importer.filterMode = FilterMode.Point;
                changed = true;
            }

            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                changed = true;
            }

            if (importer.spriteImportMode != SpriteImportMode.Multiple)
            {
                importer.spriteImportMode = SpriteImportMode.Multiple;
                changed = true;
            }

            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
                return changed;

            SpriteDataProviderFactories factories = new SpriteDataProviderFactories();
            factories.Init();

            ISpriteEditorDataProvider dataProvider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null)
                return changed;

            dataProvider.InitSpriteEditorDataProvider();
            SpriteRect[] spriteRects = dataProvider.GetSpriteRects() ?? new SpriteRect[0];

            string baseName = Path.GetFileNameWithoutExtension(path);
            int columns = Mathf.Max(1, Mathf.FloorToInt(texture.width / PlayerFrameSizePixels));
            int rows = Mathf.Max(1, Mathf.FloorToInt(texture.height / PlayerFrameSizePixels));
            int expectedFrames = columns * rows;
            Vector2 framePivot = new Vector2(0.5f, Mathf.Clamp01(PlayerFootPivotYInFramePixels / PlayerFrameSizePixels));
            SpriteRect[] configuredSprites = new SpriteRect[expectedFrames];

            for (int i = 0; i < expectedFrames; i++)
            {
                SpriteRect sprite = i < spriteRects.Length ? spriteRects[i] : new SpriteRect { spriteID = GUID.Generate() };
                int frameIndex = i;
                int x = frameIndex % columns;
                int y = frameIndex / columns;
                Rect frameRect = new Rect(x * PlayerFrameSizePixels, y * PlayerFrameSizePixels, PlayerFrameSizePixels, PlayerFrameSizePixels);
                string frameName = $"{baseName}_{frameIndex}";

                if (sprite.name == frameName &&
                    sprite.alignment == SpriteAlignment.Custom &&
                    Approximately(sprite.pivot, framePivot) &&
                    Approximately(sprite.rect, frameRect))
                {
                    configuredSprites[i] = sprite;
                    continue;
                }

                sprite.name = frameName;
                sprite.alignment = SpriteAlignment.Custom;
                sprite.pivot = framePivot;
                sprite.rect = frameRect;
                configuredSprites[i] = sprite;
                changed = true;
            }

            if (spriteRects.Length != configuredSprites.Length)
                changed = true;

            if (changed)
            {
                dataProvider.SetSpriteRects(configuredSprites);
                dataProvider.Apply();
                EditorUtility.SetDirty(importer);
            }

            return changed;
        }

        private static bool ConfigureSpritePivots(TextureImporter importer, System.Func<SpriteRect, Vector2> getPivot)
        {
            SpriteDataProviderFactories factories = new SpriteDataProviderFactories();
            factories.Init();

            ISpriteEditorDataProvider dataProvider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null)
                return false;

            dataProvider.InitSpriteEditorDataProvider();
            SpriteRect[] spriteRects = dataProvider.GetSpriteRects();
            bool changed = false;

            for (int i = 0; i < spriteRects.Length; i++)
            {
                SpriteRect sprite = spriteRects[i];
                Vector2 pivot = getPivot(sprite);
                if (sprite.alignment == SpriteAlignment.Custom && Approximately(sprite.pivot, pivot))
                    continue;

                sprite.alignment = SpriteAlignment.Custom;
                sprite.pivot = pivot;
                spriteRects[i] = sprite;
                changed = true;
            }

            if (changed)
            {
                dataProvider.SetSpriteRects(spriteRects);
                dataProvider.Apply();
                EditorUtility.SetDirty(importer);
            }

            return changed;
        }

        private static bool Approximately(Vector2 a, Vector2 b)
        {
            return Mathf.Approximately(a.x, b.x) && Mathf.Approximately(a.y, b.y);
        }

        private static bool Approximately(Rect a, Rect b)
        {
            return Mathf.Approximately(a.x, b.x) &&
                   Mathf.Approximately(a.y, b.y) &&
                   Mathf.Approximately(a.width, b.width) &&
                   Mathf.Approximately(a.height, b.height);
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Tiles", "Decorations");
            EnsureFolder("Assets/Tiles/Decorations", "Foliage");
            EnsureFolder("Assets/Tiles/Decorations", "Minerals");
            EnsureFolder("Assets", "TilePalettes");
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, child);
        }

        private static WindSwayTile CreateOrUpdateFoliageTile(Sprite sprite, int index)
        {
            string path = $"{FoliageTilesFolder}/Foliage_{index:00}.asset";
            WindSwayTile tile = AssetDatabase.LoadAssetAtPath<WindSwayTile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<WindSwayTile>();
                AssetDatabase.CreateAsset(tile, path);
            }

            float phase = Mathf.Repeat(index * 0.137f, 1f);
            tile.Configure(sprite, 0.1f, 0.018f, 0.28f, phase);
            return tile;
        }

        private static Tile CreateOrUpdateMineralTile(Sprite sprite, int index)
        {
            string path = $"{MineralTilesFolder}/Mineral_{index:00}.asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, path);
            }

            tile.sprite = sprite;
            tile.color = Color.white;
            tile.transform = Matrix4x4.identity;
            tile.gameObject = null;
            tile.flags = TileFlags.LockColor;
            tile.colliderType = Tile.ColliderType.Sprite;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static void CreateOrUpdatePalette(string paletteName, string path, IReadOnlyList<TileBase> tiles)
        {
            GameObject paletteAsset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (NeedsPaletteRegistration(path))
            {
                if (paletteAsset != null)
                    AssetDatabase.DeleteAsset(path);

                string folderPath = Path.GetDirectoryName(path)?.Replace('\\', '/') ?? "Assets/TilePalettes";
                paletteAsset = GridPaletteUtility.CreateNewPalette(
                    folderPath,
                    paletteName,
                    GridLayout.CellLayout.Rectangle,
                    GridPalette.CellSizing.Manual,
                    Vector3.one,
                    GridLayout.CellSwizzle.XYZ);

                string generatedPath = AssetDatabase.GetAssetPath(paletteAsset);
                if (generatedPath != path)
                    AssetDatabase.MoveAsset(generatedPath, path);
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            Tilemap tilemap = root.GetComponentInChildren<Tilemap>();
            if (tilemap == null)
            {
                GameObject layer = new GameObject("Layer1");
                layer.transform.SetParent(root.transform, false);
                tilemap = layer.AddComponent<Tilemap>();
                layer.AddComponent<TilemapRenderer>();
            }

            TilemapRenderer renderer = tilemap.GetComponent<TilemapRenderer>();
            if (renderer == null)
                renderer = tilemap.gameObject.AddComponent<TilemapRenderer>();

            renderer.mode = TilemapRenderer.Mode.Chunk;
            tilemap.tileAnchor = new Vector3(0.5f, 0f, 0f);
            tilemap.ClearAllTiles();

            const int columns = 8;
            for (int i = 0; i < tiles.Count; i++)
            {
                Vector3Int cell = new Vector3Int(i % columns, -(i / columns), 0);
                tilemap.SetTile(cell, tiles[i]);
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void DeleteStaleGeneratedTiles(string folderPath, string prefix, IReadOnlyList<TileBase> currentTiles)
        {
            HashSet<string> currentPaths = currentTiles
                .Select(AssetDatabase.GetAssetPath)
                .Where(assetPath => !string.IsNullOrEmpty(assetPath))
                .ToHashSet();

            foreach (string guid in AssetDatabase.FindAssets("t:TileBase", new[] { folderPath }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string fileName = Path.GetFileNameWithoutExtension(path);
                if (!fileName.StartsWith(prefix) || currentPaths.Contains(path))
                    continue;

                AssetDatabase.DeleteAsset(path);
            }
        }

        private static void ConfigureScene(IReadOnlyList<TileBase> foliageTiles, IReadOnlyList<TileBase> mineralTiles)
        {
            GraphicsSettings.transparencySortMode = TransparencySortMode.CustomAxis;
            GraphicsSettings.transparencySortAxis = Vector3.down;

            UnityEngine.Camera mainCamera = UnityEngine.Camera.main;
            if (mainCamera != null)
            {
                mainCamera.transparencySortMode = TransparencySortMode.CustomAxis;
                mainCamera.transparencySortAxis = Vector3.down;
                EditorUtility.SetDirty(mainCamera);
            }

            Grid world = Object.FindFirstObjectByType<Grid>();
            if (world == null)
            {
                GameObject worldObject = new GameObject("World");
                world = worldObject.AddComponent<Grid>();
            }

            Tilemap foliage = EnsureTilemap(world.transform, WeedsTilemapName, 10, true, LegacyFoliageTilemapName);
            Tilemap minerals = EnsureTilemap(world.transform, "Minerals Tilemap", 10, false);

            int weedsLayer = LayerMask.NameToLayer(WeedsLayerName);
            if (weedsLayer >= 0)
                foliage.gameObject.layer = weedsLayer;

            EnsurePlayerSorting();
            EnsureMineralCollision(minerals);
            EnsureMapBoundary(world.gameObject);

            EditorUtility.SetDirty(foliage);
            EditorUtility.SetDirty(minerals);
            EditorSceneManager.MarkSceneDirty(world.gameObject.scene);
            EditorSceneManager.SaveScene(world.gameObject.scene);
        }

        private static Tilemap EnsureTilemap(Transform parent, string name, int sortingOrder, bool wind, string legacyName = null)
        {
            Transform existing = parent.Find(name);
            if (existing == null && !string.IsNullOrWhiteSpace(legacyName))
                existing = parent.Find(legacyName);

            GameObject tilemapObject = existing != null ? existing.gameObject : new GameObject(name);
            tilemapObject.name = name;
            tilemapObject.transform.SetParent(parent, false);

            Tilemap tilemap = tilemapObject.GetComponent<Tilemap>();
            if (tilemap == null)
                tilemap = tilemapObject.AddComponent<Tilemap>();

            TilemapRenderer renderer = tilemapObject.GetComponent<TilemapRenderer>();
            if (renderer == null)
                renderer = tilemapObject.AddComponent<TilemapRenderer>();

            tilemap.tileAnchor = new Vector3(0.5f, 0f, 0f);
            renderer.mode = TilemapRenderer.Mode.Individual;
            renderer.enabled = true;
            renderer.sortingLayerName = "Default";
            renderer.sortingOrder = sortingOrder;

            CleanupLegacyGeneratedSprites(tilemapObject.transform);
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(tilemapObject);

            FoliageWindAnimator windAnimator = tilemapObject.GetComponent<FoliageWindAnimator>();
            if (windAnimator != null)
                Object.DestroyImmediate(windAnimator);

            YSortedDecorationTilemapRenderer sortedRenderer = tilemapObject.GetComponent<YSortedDecorationTilemapRenderer>();
            if (sortedRenderer == null)
                sortedRenderer = tilemapObject.AddComponent<YSortedDecorationTilemapRenderer>();

            sortedRenderer.Configure(wind, "Default", 10000, 100);
            EditorUtility.SetDirty(sortedRenderer);

            EditorUtility.SetDirty(tilemapObject);
            return tilemap;
        }

        private static void CleanupLegacyGeneratedSprites(Transform tilemapTransform)
        {
            for (int i = tilemapTransform.childCount - 1; i >= 0; i--)
            {
                Transform child = tilemapTransform.GetChild(i);
                if (child.name == "Y Sorted Decoration Sprites")
                    Object.DestroyImmediate(child.gameObject);
            }
        }

        private static void EnsurePlayerSorting()
        {
            SpriteRenderer playerRenderer = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                .FirstOrDefault(renderer => renderer.gameObject.name == "Player");

            if (playerRenderer == null)
                return;

            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(playerRenderer.gameObject);
            playerRenderer.sortingLayerName = "Default";
            playerRenderer.sortingOrder = 10;
            playerRenderer.spriteSortPoint = SpriteSortPoint.Pivot;

            YSortRenderer ySort = playerRenderer.GetComponent<YSortRenderer>();
            if (ySort == null)
                ySort = playerRenderer.gameObject.AddComponent<YSortRenderer>();

            ySort.Configure("Default", 10000, 100, 0f);
            EditorUtility.SetDirty(ySort);
            EditorUtility.SetDirty(playerRenderer);
        }

        private static void EnsureMineralCollision(Tilemap minerals)
        {
            Rigidbody2D body = minerals.GetComponent<Rigidbody2D>();
            if (body == null)
                body = minerals.gameObject.AddComponent<Rigidbody2D>();

            body.bodyType = RigidbodyType2D.Static;

            TilemapCollider2D tilemapCollider = minerals.GetComponent<TilemapCollider2D>();
            if (tilemapCollider == null)
                tilemapCollider = minerals.gameObject.AddComponent<TilemapCollider2D>();

            tilemapCollider.usedByComposite = true;

            CompositeCollider2D composite = minerals.GetComponent<CompositeCollider2D>();
            if (composite == null)
                composite = minerals.gameObject.AddComponent<CompositeCollider2D>();

            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            composite.generationType = CompositeCollider2D.GenerationType.Synchronous;

            EditorUtility.SetDirty(body);
            EditorUtility.SetDirty(tilemapCollider);
            EditorUtility.SetDirty(composite);
        }

        private static void EnsureMapBoundary(GameObject world)
        {
            DrawnMapBoundaryCollider2D boundary = world.GetComponent<DrawnMapBoundaryCollider2D>();
            if (boundary == null)
                boundary = world.AddComponent<DrawnMapBoundaryCollider2D>();

            Tilemap sourceTilemap = world.GetComponentsInChildren<Tilemap>()
                .FirstOrDefault(tilemap => tilemap.name.Contains("Soil"));

            SerializedObject serializedBoundary = new SerializedObject(boundary);
            SerializedProperty sourceProperty = serializedBoundary.FindProperty("sourceTilemap");
            sourceProperty.objectReferenceValue = sourceTilemap;

            serializedBoundary.ApplyModifiedProperties();
            boundary.Rebuild();
            EditorUtility.SetDirty(boundary);
        }

        private static int GetSpriteIndex(Object sprite)
        {
            string name = sprite.name;
            int underscoreIndex = name.LastIndexOf('_');
            return underscoreIndex >= 0 && int.TryParse(name.Substring(underscoreIndex + 1), out int index) ? index : int.MaxValue;
        }

        private static bool NeedsPaletteRegistration(string path)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(path) == null ||
                   AssetDatabase.LoadAssetAtPath<GridPalette>(path) == null;
        }

        private static bool NeedsGeneratedTileRefresh()
        {
            for (int index = 7; index <= 12; index++)
            {
                if (!File.Exists($"{MineralTilesFolder}/Mineral_{index:00}.asset"))
                    return true;
            }

            foreach (string mineralPath in Directory.GetFiles(MineralTilesFolder, "Mineral_*.asset"))
            {
                int index = GetGeneratedTileIndex(mineralPath);
                if (index >= 0 && !MineralSpriteIndices.Contains(index))
                    return true;
            }

            foreach (string foliagePath in Directory.GetFiles(FoliageTilesFolder, "Foliage_*.asset"))
            {
                int index = GetGeneratedTileIndex(foliagePath);
                if (MineralSpriteIndices.Contains(index))
                    return true;
            }

            return false;
        }

        private static bool NeedsSceneSetupRefresh()
        {
            Tilemap[] tilemaps = Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
            Tilemap foliage = tilemaps.FirstOrDefault(tilemap => tilemap.name == WeedsTilemapName || tilemap.name == LegacyFoliageTilemapName);
            Tilemap minerals = tilemaps.FirstOrDefault(tilemap => tilemap.name == "Minerals Tilemap");

            if (NeedsDecorationTilemapRefresh(foliage, true) || NeedsDecorationTilemapRefresh(minerals, false))
                return true;

            SpriteRenderer playerRenderer = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                .FirstOrDefault(renderer => renderer.gameObject.name == "Player");

            return playerRenderer != null &&
                   (playerRenderer.sortingOrder != 10 ||
                    playerRenderer.sortingLayerName != "Default" ||
                    playerRenderer.spriteSortPoint != SpriteSortPoint.Pivot ||
                    playerRenderer.GetComponent<YSortRenderer>() == null);
        }

        private static bool NeedsDecorationTilemapRefresh(Tilemap tilemap, bool wind)
        {
            if (tilemap == null)
                return true;

            TilemapRenderer renderer = tilemap.GetComponent<TilemapRenderer>();
            YSortedDecorationTilemapRenderer sortedRenderer = tilemap.GetComponent<YSortedDecorationTilemapRenderer>();
            if (renderer == null ||
                sortedRenderer == null ||
                renderer.mode != TilemapRenderer.Mode.Individual ||
                renderer.sortingLayerName != "Default" ||
                renderer.sortingOrder != 10 ||
                tilemap.tileAnchor != new Vector3(0.5f, 0f, 0f))
            {
                return true;
            }

            return false;
        }

        private static int GetGeneratedTileIndex(string path)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            int underscoreIndex = name.LastIndexOf('_');
            return underscoreIndex >= 0 && int.TryParse(name.Substring(underscoreIndex + 1), out int index) ? index : -1;
        }
    }
}
