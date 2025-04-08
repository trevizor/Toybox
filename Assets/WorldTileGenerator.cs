using UnityEngine;

public class WorldTileGenerator : MonoBehaviour
{
    float tileWidth = 2f;
    float tileHeight = 1f;

    int gridWith = 64;
    int gridHeight = 32;

    public int[][,] worldLayers;
    public int[,] worldLayerGrid;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        transform.position = new Vector3(-(tileWidth * gridWith)/2f, 0f, -(tileWidth* gridWith)/ 2f);
        Generate();
    }


    void Generate()
    {
        worldLayers = new int[gridHeight][,];
        for (int y = 0; y<gridHeight;y++)
        {
            int[,] worldGrid = new int[gridWith, gridWith];
            worldLayers[y] = worldGrid;
        }

        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWith; x++)
            {
                for (int z = 0; z < gridWith; z++)
                {
                    worldLayers[y][x, z] = y;
                }
            }
        }

        //todo: get heightmap and set 1 or 0 based on it
        Debug.Log("that went well!");


    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
