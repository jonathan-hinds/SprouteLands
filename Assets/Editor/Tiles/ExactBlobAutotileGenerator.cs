using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class ExactBlobAutotileGenerator
{
    private const string ReferenceTexturePath = "Assets/Sprites/Tiles/Dirt Ground/Bitmask references 2.png";
    private const int ExpectedGridColumns = 11;
    private const int ExpectedGridRows = 5;
    private const int ExpectedRuleCount = 47;
    private const float GridPixelLuminanceThreshold = 0.58f;
    private const float FilledPixelLuminanceThreshold = 0.9f;
    private const float SampleInsetFraction = 0.15f;
    private const float FilledSampleThreshold = 0.4f;

    private static readonly TileTarget[] TileTargets =
    {
        new TileTarget(
            "Assets/Tiles/GrassGroundRuleTile.asset",
            "Assets/Sprites/Tiles/Gradd Ground/Grass_Tile_layers2.png",
            new[]
            {
                new Vector2Int(1, 1),
                new Vector2Int(0, 5),
                new Vector2Int(1, 5),
                new Vector2Int(2, 5),
                new Vector2Int(3, 5),
                new Vector2Int(4, 5),
                new Vector2Int(0, 6),
                new Vector2Int(1, 6),
                new Vector2Int(2, 6),
                new Vector2Int(3, 6),
                new Vector2Int(4, 6),
            }),
        new TileTarget(
            "Assets/Tiles/SoilGroundRuleTile.asset",
            "Assets/Sprites/Tiles/Dirt Ground/Soil_Ground_HiIls_Tiles.png",
            new[]
            {
                new Vector2Int(1, 1),
                new Vector2Int(0, 5),
                new Vector2Int(1, 5),
                new Vector2Int(2, 5),
                new Vector2Int(3, 5),
                new Vector2Int(4, 5),
                new Vector2Int(0, 6),
                new Vector2Int(1, 6),
                new Vector2Int(2, 6),
                new Vector2Int(3, 6),
                new Vector2Int(4, 6),
            }),
    };

    [MenuItem("Tools/Tilemap/Regenerate Exact Blob Tiles")]
    private static void RegenerateTiles()
    {
        var referenceTexture = LoadTextureFromDisk(ReferenceTexturePath);
        try
        {
            var referenceCells = ParseReferenceCells(referenceTexture);
            foreach (var target in TileTargets)
            {
                UpdateTileAsset(target, referenceCells);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Regenerated exact blob autotile assets from the reference bitmask sheet.");
        }
        catch (Exception exception)
        {
            Debug.LogError($"Failed to regenerate exact blob autotile assets: {exception.Message}");
            throw;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(referenceTexture);
        }
    }

    private static void UpdateTileAsset(TileTarget target, IReadOnlyList<ReferenceCell> referenceCells)
    {
        var tile = AssetDatabase.LoadAssetAtPath<ExactBlobAutotile>(target.AssetPath);
        if (tile == null)
        {
            throw new InvalidOperationException(
                $"Expected an {nameof(ExactBlobAutotile)} asset at '{target.AssetPath}'.");
        }

        var sprites = LoadSpriteGrid(target.SpriteSheetPath);
        var entries = new ExactBlobAutotile.MaskSpriteEntry[referenceCells.Count];
        for (var i = 0; i < referenceCells.Count; i++)
        {
            var cell = referenceCells[i];
            if (!sprites.TryGetValue((cell.Column, cell.Row), out var sprite))
            {
                throw new InvalidDataException(
                    $"Missing sprite at column {cell.Column}, row {cell.Row} in '{target.SpriteSheetPath}'.");
            }

            entries[i] = new ExactBlobAutotile.MaskSpriteEntry
            {
                mask = cell.Mask,
                sprites = cell.Mask == 255
                    ? LoadVariationSprites(sprites, target.FillVariationCoordinates)
                    : new[] { sprite },
            };
        }

        tile.SetMaskSprites(entries, Tile.ColliderType.None);
        EditorUtility.SetDirty(tile);
    }

    private static Sprite[] LoadVariationSprites(
        Dictionary<(int column, int row), Sprite> sprites,
        IReadOnlyList<Vector2Int> coordinates)
    {
        var variations = new Sprite[coordinates.Count];
        for (var i = 0; i < coordinates.Count; i++)
        {
            var coordinate = coordinates[i];
            if (!sprites.TryGetValue((coordinate.x, coordinate.y), out var sprite))
            {
                throw new InvalidDataException(
                    $"Missing fill variation sprite at column {coordinate.x}, row {coordinate.y}.");
            }

            variations[i] = sprite;
        }

        return variations;
    }

    private static Dictionary<(int column, int row), Sprite> LoadSpriteGrid(string spriteSheetPath)
    {
        var sprites = AssetDatabase.LoadAllAssetsAtPath(spriteSheetPath)
            .OfType<Sprite>()
            .OrderByDescending(sprite => sprite.rect.y)
            .ThenBy(sprite => sprite.rect.x)
            .ToArray();

        if (sprites.Length < ExpectedGridColumns * ExpectedGridRows)
        {
            throw new InvalidDataException(
                $"Expected at least {ExpectedGridColumns * ExpectedGridRows} sprites in '{spriteSheetPath}', found {sprites.Length}.");
        }

        var grid = new Dictionary<(int column, int row), Sprite>(sprites.Length);
        for (var i = 0; i < sprites.Length; i++)
        {
            var row = i / ExpectedGridColumns;
            var column = i % ExpectedGridColumns;
            grid[(column, row)] = sprites[i];
        }

        return grid;
    }

    private static List<ReferenceCell> ParseReferenceCells(Texture2D referenceTexture)
    {
        var columnLines = FindGridLines(referenceTexture, vertical: true);
        var rowLines = FindGridLines(referenceTexture, vertical: false)
            .OrderByDescending(line => line)
            .ToList();

        if (columnLines.Count != ExpectedGridColumns + 1)
        {
            throw new InvalidDataException(
                $"Expected {ExpectedGridColumns + 1} vertical grid lines, found {columnLines.Count}.");
        }

        if (rowLines.Count != ExpectedGridRows + 1)
        {
            throw new InvalidDataException(
                $"Expected {ExpectedGridRows + 1} horizontal grid lines, found {rowLines.Count}.");
        }

        var cells = new List<ReferenceCell>(ExpectedRuleCount);
        var seenMasks = new HashSet<int>();

        for (var row = 0; row < ExpectedGridRows; row++)
        {
            var top = rowLines[row] - 1;
            var bottom = rowLines[row + 1] + 1;
            for (var column = 0; column < ExpectedGridColumns; column++)
            {
                var left = columnLines[column] + 1;
                var right = columnLines[column + 1] - 1;

                var occupancy = SampleOccupancy(referenceTexture, left, right, bottom, top);
                if (!occupancy.CenterFilled)
                {
                    if (occupancy.FilledSamples == 0)
                    {
                        continue;
                    }

                    throw new InvalidDataException(
                        $"Reference cell at column {column}, row {row} contains an invalid mask.");
                }

                var mask = BuildMask(occupancy.Grid);
                if (!seenMasks.Add(mask))
                {
                    throw new InvalidDataException($"Duplicate mask {mask} found in the reference sheet.");
                }

                cells.Add(new ReferenceCell(column, row, mask));
            }
        }

        if (cells.Count != ExpectedRuleCount)
        {
            throw new InvalidDataException(
                $"Expected {ExpectedRuleCount} valid blob masks, found {cells.Count}.");
        }

        return cells;
    }

    private static OccupancySample SampleOccupancy(
        Texture2D texture,
        int left,
        int right,
        int bottom,
        int top)
    {
        var grid = new bool[3, 3];
        var filledSamples = 0;

        var width = right - left + 1;
        var height = top - bottom + 1;
        var cellWidth = width / 3f;
        var cellHeight = height / 3f;

        for (var row = 0; row < 3; row++)
        {
            for (var column = 0; column < 3; column++)
            {
                var sampleLeft = Mathf.Clamp(
                    Mathf.RoundToInt(left + column * cellWidth + cellWidth * SampleInsetFraction),
                    left,
                    right);
                var sampleRight = Mathf.Clamp(
                    Mathf.RoundToInt(left + (column + 1) * cellWidth - cellWidth * SampleInsetFraction),
                    left,
                    right);
                var sampleTop = Mathf.Clamp(
                    Mathf.RoundToInt(top - row * cellHeight - cellHeight * SampleInsetFraction),
                    bottom,
                    top);
                var sampleBottom = Mathf.Clamp(
                    Mathf.RoundToInt(top - (row + 1) * cellHeight + cellHeight * SampleInsetFraction),
                    bottom,
                    top);

                var filled = GetFilledRatio(texture, sampleLeft, sampleRight, sampleBottom, sampleTop) >= FilledSampleThreshold;
                grid[row, column] = filled;
                if (filled)
                {
                    filledSamples++;
                }
            }
        }

        return new OccupancySample(grid, filledSamples);
    }

    private static float GetFilledRatio(Texture2D texture, int left, int right, int bottom, int top)
    {
        var total = 0;
        var filled = 0;
        for (var y = bottom; y <= top; y++)
        {
            for (var x = left; x <= right; x++)
            {
                total++;
                if (GetLuminance(texture.GetPixel(x, y)) >= FilledPixelLuminanceThreshold)
                {
                    filled++;
                }
            }
        }

        return total == 0 ? 0f : (float)filled / total;
    }

    private static int BuildMask(bool[,] grid)
    {
        var mask = 0;
        if (grid[0, 1]) mask |= 1 << 0;
        if (grid[0, 2]) mask |= 1 << 1;
        if (grid[1, 2]) mask |= 1 << 2;
        if (grid[2, 2]) mask |= 1 << 3;
        if (grid[2, 1]) mask |= 1 << 4;
        if (grid[2, 0]) mask |= 1 << 5;
        if (grid[1, 0]) mask |= 1 << 6;
        if (grid[0, 0]) mask |= 1 << 7;
        return mask;
    }

    private static List<int> FindGridLines(Texture2D texture, bool vertical)
    {
        var primaryLength = vertical ? texture.width : texture.height;
        var secondaryLength = vertical ? texture.height : texture.width;
        var threshold = Mathf.CeilToInt(secondaryLength * 0.33f);

        var candidates = new List<int>();
        for (var primary = 0; primary < primaryLength; primary++)
        {
            var darkPixels = 0;
            for (var secondary = 0; secondary < secondaryLength; secondary++)
            {
                var pixel = vertical ? texture.GetPixel(primary, secondary) : texture.GetPixel(secondary, primary);
                if (GetLuminance(pixel) < GridPixelLuminanceThreshold)
                {
                    darkPixels++;
                }
            }

            if (darkPixels >= threshold)
            {
                candidates.Add(primary);
            }
        }

        return CollapseRuns(candidates);
    }

    private static List<int> CollapseRuns(List<int> candidates)
    {
        var collapsed = new List<int>();
        if (candidates.Count == 0)
        {
            return collapsed;
        }

        var start = candidates[0];
        var previous = start;
        for (var i = 1; i < candidates.Count; i++)
        {
            var current = candidates[i];
            if (current == previous + 1)
            {
                previous = current;
                continue;
            }

            collapsed.Add(Mathf.RoundToInt((start + previous) * 0.5f));
            start = current;
            previous = current;
        }

        collapsed.Add(Mathf.RoundToInt((start + previous) * 0.5f));
        return collapsed;
    }

    private static float GetLuminance(Color color)
    {
        return (0.2126f * color.r) + (0.7152f * color.g) + (0.0722f * color.b);
    }

    private static Texture2D LoadTextureFromDisk(string assetPath)
    {
        var absolutePath = Path.Combine(Directory.GetCurrentDirectory(), assetPath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(absolutePath))
        {
            throw new FileNotFoundException($"Could not find reference texture at '{assetPath}'.");
        }

        var bytes = File.ReadAllBytes(absolutePath);
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
        };

        if (!ImageConversion.LoadImage(texture, bytes))
        {
            throw new InvalidDataException($"Could not decode reference texture at '{assetPath}'.");
        }

        return texture;
    }

    private readonly struct TileTarget
    {
        public TileTarget(
            string assetPath,
            string spriteSheetPath,
            IReadOnlyList<Vector2Int> fillVariationCoordinates)
        {
            AssetPath = assetPath;
            SpriteSheetPath = spriteSheetPath;
            FillVariationCoordinates = fillVariationCoordinates;
        }

        public string AssetPath { get; }
        public string SpriteSheetPath { get; }
        public IReadOnlyList<Vector2Int> FillVariationCoordinates { get; }
    }

    private readonly struct ReferenceCell
    {
        public ReferenceCell(int column, int row, int mask)
        {
            Column = column;
            Row = row;
            Mask = mask;
        }

        public int Column { get; }
        public int Row { get; }
        public int Mask { get; }
    }

    private readonly struct OccupancySample
    {
        public OccupancySample(bool[,] grid, int filledSamples)
        {
            Grid = grid;
            FilledSamples = filledSamples;
        }

        public bool[,] Grid { get; }
        public int FilledSamples { get; }
        public bool CenterFilled => Grid[1, 1];
    }
}
