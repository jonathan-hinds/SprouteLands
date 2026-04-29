using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "ExactBlobAutotile", menuName = "Tiles/Exact Blob Autotile")]
public sealed class ExactBlobAutotile : TileBase
{
    [Serializable]
    public struct MaskSpriteEntry
    {
        [Range(0, 255)]
        public int mask;

        public Sprite sprite;
    }

    [SerializeField] private Tile.ColliderType m_ColliderType = Tile.ColliderType.None;
    [SerializeField] private MaskSpriteEntry[] m_MaskSprites = Array.Empty<MaskSpriteEntry>();

    [NonSerialized] private Dictionary<int, Sprite> m_Lookup;

    public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
    {
        var sprite = GetSpriteForMask(BuildMask(position, tilemap));

        tileData.sprite = sprite;
        tileData.gameObject = null;
        tileData.transform = Matrix4x4.identity;
        tileData.color = Color.white;
        tileData.flags = TileFlags.LockColor | TileFlags.LockTransform;
        tileData.colliderType = sprite == null ? Tile.ColliderType.None : m_ColliderType;
    }

    public override void RefreshTile(Vector3Int position, ITilemap tilemap)
    {
        for (var y = -1; y <= 1; y++)
        {
            for (var x = -1; x <= 1; x++)
            {
                tilemap.RefreshTile(position + new Vector3Int(x, y, 0));
            }
        }
    }

    private void OnValidate()
    {
        m_Lookup = null;
    }

    private Sprite GetSpriteForMask(int mask)
    {
        EnsureLookup();
        m_Lookup.TryGetValue(mask, out var sprite);
        return sprite;
    }

    private void EnsureLookup()
    {
        if (m_Lookup != null)
        {
            return;
        }

        m_Lookup = new Dictionary<int, Sprite>(m_MaskSprites?.Length ?? 0);
        if (m_MaskSprites == null)
        {
            return;
        }

        foreach (var entry in m_MaskSprites)
        {
            if (entry.sprite == null)
            {
                continue;
            }

            m_Lookup[entry.mask & 0xFF] = entry.sprite;
        }
    }

    private int BuildMask(Vector3Int position, ITilemap tilemap)
    {
        var north = HasSameTile(tilemap, position + Vector3Int.up);
        var east = HasSameTile(tilemap, position + Vector3Int.right);
        var south = HasSameTile(tilemap, position + Vector3Int.down);
        var west = HasSameTile(tilemap, position + Vector3Int.left);

        var northEast = north && east && HasSameTile(tilemap, position + new Vector3Int(1, 1, 0));
        var southEast = south && east && HasSameTile(tilemap, position + new Vector3Int(1, -1, 0));
        var southWest = south && west && HasSameTile(tilemap, position + new Vector3Int(-1, -1, 0));
        var northWest = north && west && HasSameTile(tilemap, position + new Vector3Int(-1, 1, 0));

        var mask = 0;
        if (north) mask |= 1 << 0;
        if (northEast) mask |= 1 << 1;
        if (east) mask |= 1 << 2;
        if (southEast) mask |= 1 << 3;
        if (south) mask |= 1 << 4;
        if (southWest) mask |= 1 << 5;
        if (west) mask |= 1 << 6;
        if (northWest) mask |= 1 << 7;
        return mask;
    }

    private bool HasSameTile(ITilemap tilemap, Vector3Int position)
    {
        return tilemap.GetTile(position) == this;
    }

#if UNITY_EDITOR
    public void SetMaskSprites(MaskSpriteEntry[] entries, Tile.ColliderType colliderType)
    {
        m_MaskSprites = entries ?? Array.Empty<MaskSpriteEntry>();
        m_ColliderType = colliderType;
        m_Lookup = null;
    }
#endif
}
