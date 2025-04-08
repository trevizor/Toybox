using UnityEngine;

public class WorldTileGenerator : MonoBehaviour
{
    float tileWidth = 2f;
    float tileHeight = 1f;

    int gridWith = 64;
    int gridHeight = 32;

    public int[][,] worldLayers;
    public WorldTile[][,] worldTiles;

    public WorldTile prefabWorldTile;


    public Texture2D heightMap;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        transform.position = new Vector3(-(tileWidth * gridWith)/2f, 0f, -(tileWidth* gridWith)/ 2f);
        Generate();
    }


    void Generate()
    {
        //creating empty arrays
        worldLayers = new int[gridHeight][,];
        for (int y = 0; y<gridHeight;y++)
        {
            int[,] worldGrid = new int[gridWith, gridWith];
            worldLayers[y] = worldGrid;
        }
        worldTiles = new WorldTile[gridHeight][,];
        for (int y = 0; y < gridHeight; y++)
        {
            WorldTile[,] worldTilesGrid = new WorldTile[gridWith, gridWith];
            worldTiles[y] = worldTilesGrid;
        }


        //populating array
        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWith; x++)
            {
                for (int z = 0; z < gridWith; z++)
                {
                    //this value should be combined by multiple terrain layers
                    int value = 0;
                    if (y < heightMap.GetPixel(x, z).grayscale * 32) value = 1;
                    worldLayers[y][x, z] = value;
                }
            }
        }


        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWith; x++)
            {
                for (int z = 0; z < gridWith; z++)
                {
                    //this value should be combined by multiple terrain layers
                    worldTiles[y][x, z] = SpawnTile(x,y,z);
                }
            }
        }
    }


    public WorldTile SpawnTile(int x, int y, int z)
    {
        if (CheckIfSpawnable(x, y, z))
        {
            WorldTile obj = Instantiate<WorldTile>(prefabWorldTile, this.transform);
            obj.transform.localPosition = new Vector3(x * tileWidth, y * tileHeight, z * tileWidth);
            return obj;
        }
        return null;
    }

    public bool CheckIfSpawnable(int x, int y, int z)
    {
        if (worldLayers[y][x, z] == 0)
        {
            return false;
        }
        else
        {
            if (x == 0 || x == gridWith - 1) return true;
            if (z == 0 || z == gridWith - 1) return true;
            if (worldLayers[y][x - 1, z] == 0) return true;
            if (worldLayers[y][x + 1, z] == 0) return true;
            if (worldLayers[y][x, z - 1] == 0) return true;
            if (worldLayers[y][x, z + 1] == 0) return true;
            if (y < gridHeight-1 && worldLayers[y + 1][x, z] == 0) return true;
            if (y > 0 && worldLayers[y - 1][x, z] == 0) return true;
        }
        
        return false;
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
