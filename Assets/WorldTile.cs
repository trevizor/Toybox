using UnityEngine;

public enum TerrainTileType
{
    DEFAULT = 0,
    GRASS = 1,
    ROAD = 2,
}

public class WorldTile : MonoBehaviour
{
    public TerrainTileType TileType = 0;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public MeshRenderer topFace;
    public MeshRenderer sideFaces;


    private void Start()
    {
        switch (TileType)
        {
            case TerrainTileType.ROAD:
                topFace.material = Globals.Instance.roadMaterial;
                break;
        }
    }

}
