using System.Collections.Generic;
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
    public GameObject defaultTown;
    public GameObject defaultRoad;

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

    public int townAmount = 6;
    public List<Vector2Int> townPositions;
    public List<Vector2Int> roads;
    void GenerateStructures()
    {
        townPositions = new List<Vector2Int>();
        roads = new List<Vector2Int>();

        //insert towns into semi random places, one for each cardinal direction N NE E SE, etc
        while (townAmount > 0)
        {
            int rX = Random.Range(0, worldSize);
            int rY = Random.Range(0, worldSize);
            if (currentWorldBiomes[rX, rY] != WorldBiomeType.WATER && townPositions.IndexOf(new Vector2Int(rX, rY)) == -1)
            {
                currentWorldStructures[rX, rY] = WorldTileType.TOWN;
                townPositions.Add(new Vector2Int(rX, rY));
                townAmount--;
            }
        }

        //create some roads connecting towns
        foreach (Vector2Int pos in townPositions)
        {
            List<Vector2Int> orderedTowns = new List<Vector2Int>();
            Vector2Int closestTown = Vector2Int.one * 900;
            float currentTownDistance = (pos - closestTown).sqrMagnitude;
            foreach ( Vector2Int otherPos in townPositions )
            {
                if(otherPos != pos)
                {
                    float distanceToTest = (pos - otherPos).sqrMagnitude;
                    if (distanceToTest < currentTownDistance)
                    {
                        closestTown = otherPos;
                        currentTownDistance = distanceToTest;
                        orderedTowns.Insert(0, otherPos);
                    } else
                    {
                        orderedTowns.Add(otherPos);
                    }
                }
            }

            int numRoads = 2;
            while (numRoads > 0 && orderedTowns.Count > 0)
            {
                Vector2Int roadRef = pos - orderedTowns[0];
                if (roads.IndexOf(roadRef) == -1)
                {
                    roads.Add(roadRef);
                    roadRef = orderedTowns[0] - pos;
                    roads.Add(roadRef);
                    CreateRoad(pos, orderedTowns[0]);
                    numRoads--;
                }
                orderedTowns.RemoveAt(0);
            }
        }
        //rules for connecting: each town connects to 2 of it's closest towns and the closes crossroad
        //dungeons are placed randomnly, rule is at least 2 tiles away from towns, at least two dungeons per town created
        //each dungeon connects to the closest crossroad
        DrawWorld();
    }

    void CreateRoad(Vector2Int origin, Vector2Int target)
    {
        Vector2Int currentPos = origin;
        while (currentPos != target)
        {
            Vector2Int lastPos = currentPos;
            Vector2 tempPos = Vector2.MoveTowards(currentPos, target, 0.9f);
            Vector2 distanceCheck = tempPos - currentPos;
            currentPos = new Vector2Int(Mathf.RoundToInt(tempPos.x), Mathf.RoundToInt(tempPos.y));
            if (lastPos.x != currentPos.x && lastPos.y != currentPos.y) currentPos.x = lastPos.x;
            
            if (currentWorldStructures[currentPos.x, currentPos.y] != WorldTileType.TOWN)
            {
                currentWorldStructures[currentPos.x, currentPos.y] = WorldTileType.ROAD;
            }
        }
    }

    void DrawWorld()
    {
        for (int x = 0; x < worldSize; x++)
        {
            for (int y = 0; y < worldSize; y++)
            {
                if (currentWorldBiomes[x, y] == WorldBiomeType.PLAINS && currentWorldStructures[x, y] != WorldTileType.ROAD) {
                    GameObject go = Instantiate(defaultTile, transform);
                    go.transform.localPosition = new Vector3(x*2f, 0f, y*2f);
                };
                if (currentWorldStructures[x,y] == WorldTileType.TOWN)
                {
                    GameObject go = Instantiate(defaultTown, transform);
                    go.transform.localPosition = new Vector3(x * 2f, 1f, y * 2f);
                    go.transform.localScale = Vector3.one * 0.0005f;
                }
                if (currentWorldStructures[x, y] == WorldTileType.ROAD)
                {
                    GameObject go = Instantiate(defaultRoad, transform);
                    go.transform.localPosition = new Vector3(x * 2f, 0f, y * 2f);
                }
            }
        }
    }
}
