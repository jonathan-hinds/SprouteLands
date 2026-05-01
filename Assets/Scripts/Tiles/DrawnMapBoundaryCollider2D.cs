using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace MyProject.Tiles
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class DrawnMapBoundaryCollider2D : MonoBehaviour
    {
        [SerializeField] private Tilemap sourceTilemap;
        [SerializeField, Min(0.05f)] private float wallThickness = 0.25f;

        private const string BoundaryObjectName = "Map Boundary Edges";
        private static readonly string[] OldWallNames = { "Map Boundary North", "Map Boundary South", "Map Boundary East", "Map Boundary West" };
        private readonly HashSet<Vector3Int> runtimeOccupiedCells = new();
        private int lastEditorHash;

        private void Awake()
        {
            Rebuild();
        }

        private void OnEnable()
        {
            Rebuild();
        }

#if UNITY_EDITOR
        private void Update()
        {
            if (Application.isPlaying)
                return;

            int currentHash = CalculateTileHash();
            if (currentHash == lastEditorHash)
                return;

            Rebuild();
        }
#endif

        [ContextMenu("Rebuild Boundary Colliders")]
        public void Rebuild()
        {
            Tilemap tilemap = GetSourceTilemap();
            if (tilemap == null)
                return;

            Transform edgeRoot = GetOrCreateEdgeRoot();
            ClearOldColliders(edgeRoot.gameObject);
            RemoveOldBoxWalls();

            HashSet<Vector3Int> occupiedCells = GetOccupiedCells(tilemap);
            foreach (Vector3Int cell in runtimeOccupiedCells)
                occupiedCells.Add(cell);

            foreach (Vector3Int cell in occupiedCells)
                AddExposedCellEdges(tilemap, edgeRoot, occupiedCells, cell);

            if (Application.isPlaying)
                Physics2D.SyncTransforms();

            lastEditorHash = CalculateTileHash();
        }

        public void RegisterRuntimeOccupiedCells(IEnumerable<Vector3Int> cells)
        {
            if (cells == null)
                return;

            bool changed = false;
            foreach (Vector3Int cell in cells)
                changed |= runtimeOccupiedCells.Add(cell);

            if (changed)
                Rebuild();
        }

        public void ClearRuntimeOccupiedCells()
        {
            if (runtimeOccupiedCells.Count == 0)
                return;

            runtimeOccupiedCells.Clear();
            Rebuild();
        }

        private Tilemap GetSourceTilemap()
        {
            if (sourceTilemap != null)
                return sourceTilemap;

            foreach (Tilemap tilemap in GetComponentsInChildren<Tilemap>())
            {
                if (tilemap.name.Contains("Soil"))
                    return tilemap;
            }

            return null;
        }

        private Transform GetOrCreateEdgeRoot()
        {
            Transform edgeRoot = transform.Find(BoundaryObjectName);
            if (edgeRoot != null)
                return edgeRoot;

            GameObject edgeObject = new GameObject(BoundaryObjectName);
            edgeRoot = edgeObject.transform;
            edgeRoot.SetParent(transform, false);
            edgeRoot.localPosition = Vector3.zero;
            edgeRoot.localRotation = Quaternion.identity;
            edgeRoot.localScale = Vector3.one;
            return edgeRoot;
        }

        private HashSet<Vector3Int> GetOccupiedCells(Tilemap tilemap)
        {
            HashSet<Vector3Int> occupiedCells = new HashSet<Vector3Int>();
            foreach (Vector3Int cell in tilemap.cellBounds.allPositionsWithin)
            {
                if (tilemap.HasTile(cell))
                    occupiedCells.Add(cell);
            }

            return occupiedCells;
        }

        private void AddExposedCellEdges(Tilemap tilemap, Transform edgeRoot, HashSet<Vector3Int> occupiedCells, Vector3Int cell)
        {
            Vector3 bottomLeft = tilemap.CellToWorld(cell);
            Vector3 bottomRight = tilemap.CellToWorld(cell + Vector3Int.right);
            Vector3 topLeft = tilemap.CellToWorld(cell + Vector3Int.up);
            Vector3 topRight = tilemap.CellToWorld(cell + Vector3Int.right + Vector3Int.up);

            if (!occupiedCells.Contains(cell + Vector3Int.down))
                AddEdge(edgeRoot, bottomLeft, bottomRight);
            if (!occupiedCells.Contains(cell + Vector3Int.up))
                AddEdge(edgeRoot, topRight, topLeft);
            if (!occupiedCells.Contains(cell + Vector3Int.left))
                AddEdge(edgeRoot, topLeft, bottomLeft);
            if (!occupiedCells.Contains(cell + Vector3Int.right))
                AddEdge(edgeRoot, bottomRight, topRight);
        }

        private void AddEdge(Transform edgeRoot, Vector3 worldStart, Vector3 worldEnd)
        {
            EdgeCollider2D edge = edgeRoot.gameObject.AddComponent<EdgeCollider2D>();
            edge.edgeRadius = Mathf.Max(0f, wallThickness * 0.5f);
            edge.points = new[]
            {
                (Vector2)edgeRoot.InverseTransformPoint(worldStart),
                (Vector2)edgeRoot.InverseTransformPoint(worldEnd)
            };
        }

        private void ClearOldColliders(GameObject edgeObject)
        {
            foreach (EdgeCollider2D edge in edgeObject.GetComponents<EdgeCollider2D>())
            {
                edge.enabled = false;
                DestroyInEditMode(edge);
            }
        }

        private void RemoveOldBoxWalls()
        {
            foreach (string wallName in OldWallNames)
            {
                Transform wall = transform.Find(wallName);
                if (wall != null)
                    DestroyInEditMode(wall.gameObject);
            }
        }

        private int CalculateTileHash()
        {
            Tilemap tilemap = GetSourceTilemap();
            if (tilemap == null)
                return 0;

            unchecked
            {
                int hash = 17;
                foreach (Vector3Int cell in tilemap.cellBounds.allPositionsWithin)
                {
                    if (!tilemap.HasTile(cell))
                        continue;

                    hash = hash * 31 + cell.x;
                    hash = hash * 31 + cell.y;
                }

                foreach (Vector3Int cell in runtimeOccupiedCells)
                {
                    hash = hash * 31 + cell.x;
                    hash = hash * 31 + cell.y;
                }

                return hash;
            }
        }

        private static void DestroyInEditMode(Object target)
        {
            if (target == null)
                return;

            if (Application.isPlaying)
                Destroy(target);
            else
                DestroyImmediate(target);
        }
    }
}
