using System.Collections.Generic;
using MyProject.Items;
using MyProject.Tiles;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace MyProject.World
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Tilemap))]
    public sealed class WeedTilemap : MonoBehaviour
    {
        [SerializeField] private WeedDropTable dropTable;
        [SerializeField, Min(0f)] private float dropSpreadRadius = 1.15f;

        private readonly List<ItemDrop> dropBuffer = new();
        private Tilemap tilemap;
        private YSortedDecorationTilemapRenderer sortedRenderer;

        private void Awake()
        {
            CacheComponents();
        }

        private void OnValidate()
        {
            dropSpreadRadius = Mathf.Max(0f, dropSpreadRadius);
        }

        public void Configure(WeedDropTable table)
        {
            dropTable = table;
            CacheComponents();
        }

        public bool TryBreakClosest(Vector2 targetWorldPosition, float radius)
        {
            CacheComponents();

            if (tilemap == null)
                return false;

            return TryFindClosestCell(targetWorldPosition, radius, out Vector3Int bestCell) && BreakCell(bestCell);
        }

        public bool HasWeedNear(Vector2 targetWorldPosition, float radius)
        {
            CacheComponents();
            return tilemap != null && TryFindClosestCell(targetWorldPosition, radius, out _);
        }

        private bool TryFindClosestCell(Vector2 targetWorldPosition, float radius, out Vector3Int bestCell)
        {
            bestCell = default;

            float radiusSquared = radius * radius;
            Vector3Int center = tilemap.WorldToCell(targetWorldPosition);
            int searchCells = Mathf.Max(1, Mathf.CeilToInt(radius / Mathf.Max(0.01f, tilemap.layoutGrid.cellSize.x)) + 1);
            float bestDistanceSquared = float.PositiveInfinity;
            bool found = false;

            for (int y = -searchCells; y <= searchCells; y++)
            {
                for (int x = -searchCells; x <= searchCells; x++)
                {
                    Vector3Int cell = new Vector3Int(center.x + x, center.y + y, center.z);
                    if (!tilemap.HasTile(cell))
                        continue;

                    Vector2 cellWorldPosition = GetCellWorldPosition(cell);
                    float distanceSquared = ((Vector2)targetWorldPosition - cellWorldPosition).sqrMagnitude;
                    if (distanceSquared > radiusSquared || distanceSquared >= bestDistanceSquared)
                        continue;

                    bestCell = cell;
                    bestDistanceSquared = distanceSquared;
                    found = true;
                }
            }

            return found;
        }

        private bool BreakCell(Vector3Int cell)
        {
            Sprite sprite = tilemap.GetSprite(cell);
            if (sprite == null)
                return false;

            Color color = tilemap.GetColor(cell);
            Vector3 worldPosition = GetCellWorldPosition(cell);
            int sortingOrder = CalculateSortingOrder(worldPosition.y);

            tilemap.SetTile(cell, null);
            tilemap.RefreshTile(cell);

            if (sortedRenderer != null)
                sortedRenderer.Rebuild();

            WeedBreakEffect.Spawn(sprite, color, worldPosition, sortingOrder);
            SpawnDrops(worldPosition);
            return true;
        }

        private void SpawnDrops(Vector3 worldPosition)
        {
            if (dropTable == null)
                return;

            dropTable.Roll(dropBuffer);
            float angleOffset = Random.Range(0f, 360f);
            int validDropIndex = 0;
            for (int i = 0; i < dropBuffer.Count; i++)
            {
                ItemDrop drop = dropBuffer[i];
                if (!drop.IsValid)
                    continue;

                float angle = angleOffset + validDropIndex * (360f / Mathf.Max(1, dropBuffer.Count)) + Random.Range(-26f, 26f);
                float distance = Random.Range(dropSpreadRadius * 0.55f, dropSpreadRadius);
                Vector2 direction = Quaternion.Euler(0f, 0f, angle) * Vector2.right;
                Vector2 offset = direction * distance;
                offset.y = Mathf.Max(offset.y, -0.15f);
                ItemPickupWorld.Spawn(drop.Item, drop.Amount, worldPosition + Vector3.up * 0.1f, offset);
                validDropIndex++;
            }
        }

        private Vector3 GetCellWorldPosition(Vector3Int cell)
        {
            return tilemap.CellToWorld(cell) + tilemap.tileAnchor;
        }

        private void CacheComponents()
        {
            if (tilemap == null)
                tilemap = GetComponent<Tilemap>();

            if (sortedRenderer == null)
                sortedRenderer = GetComponent<YSortedDecorationTilemapRenderer>();
        }

        private static int CalculateSortingOrder(float feetY)
        {
            return 10000 - Mathf.RoundToInt(feetY * 100f);
        }
    }
}
