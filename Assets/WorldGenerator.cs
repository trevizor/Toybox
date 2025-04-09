using UnityEngine;

public enum WorldBiomeType
{
    WATER = 0,
    PLAINS = 1,
    FOREST = 2,
    MOUNTAIN = 3,
    DESERT = 4,
    TUNDRA = 5
}

public enum WorldTileType
{
    EMPTY = 0,
    ROAD = 1,
    TOWN = 2,
    DUNGEON = 3,
    CROSSROADS = 4
}


public class WorldGenerator : MonoBehaviour
{
    public int worldSize = 64;
    public WorldBiomeType[,] currentWorldBiomes;
    public WorldTileType[,] currentWorldStructures;
    public GameObject defaultTile;

    public Texture2D[] possibleIslandShapes;
    public Texture2D[] biomeShapes;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        currentWorldBiomes = new WorldBiomeType[64, 64];
        currentWorldStructures = new WorldTileType[64, 64];

        GenerateBiomes();
    }


    void GenerateBiomes()
    {
        Texture2D currentIslandShape = possibleIslandShapes[Random.Range(0, possibleIslandShapes.Length)];
        currentIslandShape = Globals.DuplicateTexture(currentIslandShape);

        for (int x = 0; x<worldSize; x++)
        {
            for (int y = 0; y < worldSize; y++)
            {
                if(currentIslandShape.GetPixel(x, y).grayscale > 0.5f)
                {
                    currentWorldBiomes[x, y] = WorldBiomeType.PLAINS;
                } else
                {
                    currentWorldBiomes[x, y] = WorldBiomeType.WATER;
                }
            }
        }
        //1: load some images and create the island shape an put water around
        //TODO: load biome images for reference, apply them to island shape.
        GenerateStructures();
    }

    void GenerateStructures()
    {
        //insert towns into semi random places, one for each cardinal direction N NE E SE, etc

        //create some roads connecting towns
        //rules for connecting: each town connects to 2 of it's closest towns and the closes crossroad
        //dungeons are placed randomnly, rule is at least 2 tiles away from towns, at least two dungeons per town created
        //each dungeon connects to the closest crossroad
        DrawWorld();
    }

    void DrawWorld()
    {
        for (int x = 0; x < worldSize; x++)
        {
            for (int y = 0; y < worldSize; y++)
            {
                if (currentWorldBiomes[x, y] == WorldBiomeType.PLAINS) {
                    GameObject go = Instantiate(defaultTile, transform);
                    go.transform.localPosition = new Vector3(x*2f, 0f, y*2f);
                };
            }
        }
    }
}
