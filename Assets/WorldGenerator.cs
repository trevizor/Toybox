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
    public GameObject PlayerPin;
    public GameObject wordMap;

    public Texture2D[] possibleIslandShapes;
    public Texture2D[] biomeShapes;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        currentWorldBiomes = new WorldBiomeType[64, 64];
        currentWorldStructures = new WorldTileType[64, 64];
        if(GameManager.Instance.currentWorldBiomes == null)
        {
            Invoke(nameof(GenerateBiomes), 0.1f);
        } else
        {
            currentWorldBiomes = GameManager.Instance.currentWorldBiomes;
            currentWorldStructures = GameManager.Instance.currentWorldStructures;
            Invoke(nameof(DrawWorld), 0.05f);
        }
        
    }


    void GenerateBiomes()
    {
        //Random.InitState(666777);
        GameManager.Instance.currentSeed = Random.Range(999, 99999);
        Random.InitState(GameManager.Instance.currentSeed);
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


        CullRoads();
        DrawWorld();
        UpdateGameManagerData();
    }


    void UpdateGameManagerData()
    {
        GameManager.Instance.currentWorldBiomes = currentWorldBiomes;
        GameManager.Instance.currentWorldStructures = currentWorldStructures;
    }

    void CullRoads()
    {


        Vector2Int[] directionToCheck = new Vector2Int[]
        {
            Globals.Instance.directions2D[(int)Direction.N],
            Globals.Instance.directions2D[(int)Direction.S],
            Globals.Instance.directions2D[(int)Direction.E],
            Globals.Instance.directions2D[(int)Direction.W],
            Globals.Instance.directions2D[(int)Direction.NE],
            Globals.Instance.directions2D[(int)Direction.SE],
            Globals.Instance.directions2D[(int)Direction.NW],
            Globals.Instance.directions2D[(int)Direction.SW],
        };

        Vector2Int[] directionTo4WayCheck = new Vector2Int[]
        {
            Globals.Instance.directions2D[(int)Direction.N],
            Globals.Instance.directions2D[(int)Direction.S],
            Globals.Instance.directions2D[(int)Direction.E],
            Globals.Instance.directions2D[(int)Direction.W],
        };

        //culling roads with too many borders
        for (int x = 0; x < worldSize; x++)
        {
            for (int y = 0; y < worldSize; y++)
            {
                if (currentWorldStructures[x, y] == WorldTileType.ROAD) {
                    int roadNeighbors = 0;
                    foreach (Vector2Int dir in directionToCheck)
                    {
                        Vector2Int targetDir = new Vector2Int(x + dir.x, y+dir.y);
                        Vector2Int originDir = targetDir;
                        targetDir.x = Mathf.Clamp(targetDir.x, 0, worldSize - 1);
                        targetDir.y = Mathf.Clamp(targetDir.y, 0, worldSize - 1);
                        if(targetDir == originDir) //was not clamped so it's a valid position
                        {
                            WorldTileType curTile = currentWorldStructures[targetDir.x, targetDir.y];
                            if (curTile == WorldTileType.ROAD)
                            {
                                roadNeighbors++;
                            }
                            if (curTile == WorldTileType.TOWN)
                            {
                                roadNeighbors--;
                            }
                        }
                    }
                    if (roadNeighbors > 6)
                    {
                        Debug.Log("culled road");
                        currentWorldStructures[x, y] = WorldTileType.EMPTY;
                    }
                }
            }
        }


        //culling roads with no connections
        for (int x = 0; x < worldSize; x++)
        {
            for (int y = 0; y < worldSize; y++)
            {
                if (currentWorldStructures[x, y] == WorldTileType.ROAD)
                {
                    int roadNeighbors = 0;
                    foreach (Vector2Int dir in directionTo4WayCheck)
                    {
                        Vector2Int targetDir = new Vector2Int(x + dir.x, y + dir.y);
                        Vector2Int originDir = targetDir;
                        targetDir.x = Mathf.Clamp(targetDir.x, 0, worldSize - 1);
                        targetDir.y = Mathf.Clamp(targetDir.y, 0, worldSize - 1);
                        if (targetDir == originDir) //was not clamped so it's a valid position
                        {
                            WorldTileType curTile = currentWorldStructures[targetDir.x, targetDir.y];
                            if (curTile == WorldTileType.ROAD || curTile == WorldTileType.TOWN)
                            {
                                roadNeighbors++;
                            }
                        }
                    }

                    if (roadNeighbors == 0)
                    {
                        Debug.Log("culled disconected road");
                        currentWorldStructures[x, y] = WorldTileType.EMPTY;
                    }
                }
            }
        }
    }

    void CreateRoad(Vector2Int origin, Vector2Int target)
    {
        bool changeX = false;
        Vector2Int currentPos = origin;
        while (currentPos != target)
        {
            Vector2Int lastPos = currentPos;
            Vector2 tempPos = Vector2.MoveTowards(currentPos, target, 1f);
            Vector2 distanceCheck = tempPos - currentPos;
            currentPos = new Vector2Int(Mathf.RoundToInt(tempPos.x), Mathf.RoundToInt(tempPos.y));
            if (lastPos.x != currentPos.x && lastPos.y != currentPos.y)
            {
                if (changeX)
                {
                    currentPos.x = lastPos.x;
                } else
                {
                    currentPos.y = lastPos.y;
                }
                changeX = !changeX;
                
            }

            if (currentWorldStructures[currentPos.x, currentPos.y] == WorldTileType.ROAD) //we've connected to another road, so that's enough
            {
                currentPos = target;
            }

            if (currentWorldStructures[currentPos.x, currentPos.y] != WorldTileType.TOWN)
            {
                currentWorldStructures[currentPos.x, currentPos.y] = WorldTileType.ROAD;
            }
        }
    }

    void DrawWorld()
    {
        if (wordMap)
        {
            for (int x = 0; x < worldSize; x++)
            {
                for (int y = 0; y < worldSize; y++)
                {
                    GameObject go = null;
                    int actualY = worldSize - y;
                    if (currentWorldBiomes[x, y] == WorldBiomeType.PLAINS && currentWorldStructures[x, y] != WorldTileType.ROAD)
                    {
                        go = Instantiate(defaultTile, wordMap.transform);
                        go.transform.localPosition = new Vector3(x * 2f, 0f, actualY * 2f);
                    };
                    if (currentWorldStructures[x, y] == WorldTileType.TOWN)
                    {
                        go = Instantiate(defaultTown, wordMap.transform);
                        go.transform.localPosition = new Vector3(x * 2f, 1f, actualY * 2f);
                        go.transform.localScale = Vector3.one * 0.0005f;
                    }
                    if (currentWorldStructures[x, y] == WorldTileType.ROAD)
                    {
                        go = Instantiate(defaultRoad, wordMap.transform);
                        go.transform.localPosition = new Vector3(x * 2f, 0f, actualY * 2f);
                    }
                    if (GameManager.Instance.currentPlayerTilePosition == new Vector2Int(x,y))
                    {
                        go = Instantiate(PlayerPin, wordMap.transform);
                        go.transform.localPosition = new Vector3(x * 2f, 0f, actualY * 2f);
                        go.transform.localScale = Vector3.one * 0.0005f;
                    }
                    if (go != null)
                    {
                        go.name = "TILE[" + x + "," + y + "]";
                        WorldTileClickTeleport teleporter = go.AddComponent<WorldTileClickTeleport>();
                        teleporter.targetX = x;
                        teleporter.targetY = y;
                    }
                }
            }
        }
    }
}
