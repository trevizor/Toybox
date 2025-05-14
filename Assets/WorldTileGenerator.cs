using MightyAndPowerfulGames.MAPGrid;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class WorldTileGenerator : MonoBehaviour
{
    public ARPGControl player;
    public MAPGrid_Master mapGrid;
    public Terrain terrain;
    float tileWidth = 2f;
    float tileHeight = 1f;

    int gridWith = 64;
    int gridHeight = 32;

    public int[][,] worldLayers;
    public WorldTile[][,] worldTiles;

    public WorldTile prefabWorldTile;
    public MAPGrid_TilemapChunk chunk;
    public List<Vector3Int> grassTiles = new List<Vector3Int>();
    public List<Vector3Int> topTiles = new List<Vector3Int>();
    public Texture2D[] possibleHeightMaps;
    public List<Texture2D> possibleRoads;
    public Texture2D heightMap;
    public Texture2D roadMap;
    


    public bool[] hasExit;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        hasExit = new bool[8];
        
        if(GameManager.Instance.currentWorldStructures == null)
        {
            GameManager.Instance.currentSeed = Random.Range(0, 9999);
            Random.InitState(GameManager.Instance.currentSeed);
            //these values must come from the global map
            hasExit[(int)Direction.N] = Random.Range(0f, 1f) > 0.5f;
            hasExit[(int)Direction.E] = Random.Range(0f, 1f) > 0.5f;
            hasExit[(int)Direction.S] = Random.Range(0f, 1f) > 0.5f;
            hasExit[(int)Direction.W] = Random.Range(0f, 1f) > 0.5f;
        } else
        {
            int targetSeed = GameManager.Instance.currentSeed + GameManager.Instance.currentPlayerTilePosition.x + GameManager.Instance.currentPlayerTilePosition.y;
            Random.InitState(targetSeed);
            Debug.Log("Loading tile: " + GameManager.Instance.currentPlayerTilePosition);
            hasExit[(int)Direction.N] = CheckNeightbor(Direction.N);
            hasExit[(int)Direction.E] = CheckNeightbor(Direction.E);
            hasExit[(int)Direction.S] = CheckNeightbor(Direction.S);
            hasExit[(int)Direction.W] = CheckNeightbor(Direction.W);
        }
        



        int targetheightMap = Random.Range(0, possibleHeightMaps.Length);
        heightMap = Globals.DuplicateTexture(possibleHeightMaps[targetheightMap]);
        int rotateAmount = Random.Range(0, 4);
        heightMap = Globals.RotateTexture(heightMap, rotateAmount);
        heightMap = IncreaseTerrainHeight(heightMap);

        if (hasExit[(int)Direction.N])
        {
            int targetRoad = Random.Range(0, possibleRoads.Count);
            roadMap = Globals.DuplicateTexture(possibleRoads[targetRoad]);
            possibleRoads.RemoveAt(targetRoad);
            CompileTerrain();
        }
        
        if (hasExit[(int)Direction.E])
        {
            int targetRoad = Random.Range(0, possibleRoads.Count);
            roadMap = Globals.DuplicateTexture(possibleRoads[targetRoad]);
            possibleRoads.RemoveAt(targetRoad);
            roadMap = Globals.RotateTexture(roadMap, 1);
            CompileTerrain();
        }
        
        if (hasExit[(int)Direction.S])
        {
            int targetRoad = Random.Range(0, possibleRoads.Count);
            roadMap = Globals.DuplicateTexture(possibleRoads[targetRoad]);
            possibleRoads.RemoveAt(targetRoad);
            roadMap = Globals.RotateTexture(roadMap, 2);
            CompileTerrain();
        }
        
        if (hasExit[(int)Direction.W])
        {
            int targetRoad = Random.Range(0, possibleRoads.Count);
            roadMap = Globals.DuplicateTexture(possibleRoads[targetRoad]);
            possibleRoads.RemoveAt(targetRoad);
            roadMap = Globals.RotateTexture(roadMap, 3);
            CompileTerrain();
        }
        
        transform.position = new Vector3(-(tileWidth * gridWith)/2f, 0f, -(tileWidth* gridWith)/ 2f);
        GenerateTerrain();
        //GenerateTiles();
        CalculatePlayerSpawn();
    }

    public void GenerateTerrain()
    {
        int terrainWidth = heightMap.width;
        float[,] heights = new float[terrainWidth, terrainWidth];
        for (int x = 0; x<terrainWidth; x++)
        {
            for (int y = 0; y<terrainWidth; y++)
            {
                heights[x,y] = heightMap.GetPixel(x,y).grayscale;
            }
        }
        terrain.terrainData.SetHeights(0,0, heights);
        
    }

    public void CalculatePlayerSpawn()
    {
        Vector3Int currentCheckPos = new Vector3Int(0,0,0);
        Vector3Int checkDirection = Vector3Int.zero;
        int spawnOffset = 5;
        switch (GameManager.Instance.playerLastTravelDirection)
        {
            case Direction.N:
                currentCheckPos.z = spawnOffset;
                checkDirection = new Vector3Int(1,0,0);
                break;
            case Direction.S:
                currentCheckPos.z = gridWith - spawnOffset;
                checkDirection = new Vector3Int(1, 0, 0);
                break;
            case Direction.E:
                currentCheckPos.x = gridWith - spawnOffset;
                checkDirection = new Vector3Int(0, 0, 1);
                break;
            case Direction.W:
                currentCheckPos.x = spawnOffset;
                checkDirection = new Vector3Int(0, 0, 1);
                break;
        }

        List<Vector3Int> possibleSpawnPositions = new List<Vector3Int>();

        for (int i = 0; i<gridWith- spawnOffset; i++)
        {
            if (worldTiles[currentCheckPos.y+1][currentCheckPos.x, currentCheckPos.z] == null)
            {
                if (worldTiles[currentCheckPos.y][currentCheckPos.x, currentCheckPos.z] != null &&
                    worldTiles[currentCheckPos.y][currentCheckPos.x, currentCheckPos.z].TileType == TerrainTileType.ROAD)
                {
                    possibleSpawnPositions.Add(currentCheckPos);
                }
            }
            currentCheckPos += checkDirection;
        }

        if (possibleSpawnPositions.Count > 0)
        {
            Vector3Int targetPosition = possibleSpawnPositions[Random.Range(0, possibleSpawnPositions.Count)];
            WorldTile spawnObj = worldTiles[targetPosition.y][targetPosition.x, targetPosition.z];
            Debug.Log("move player to position:");
            Debug.Log(targetPosition);
            player.transform.position = spawnObj.transform.position + Vector3.up; //maybe?
        }
    }

    Texture2D IncreaseTerrainHeight(Texture2D target)
    {
        Texture2D newTexture = target;
        Color[] texturePixels = newTexture.GetPixels();
        Color amountToAdd = Color.white * (1f / gridHeight);
        for (int c = 0; c < texturePixels.Length; c++)
        {
            Color col = texturePixels[c];
            if (col.grayscale < amountToAdd.grayscale) col += amountToAdd;
            texturePixels[c] = col;
        }
        newTexture.SetPixels(texturePixels);
        newTexture.Apply(true, false);
        return newTexture;
    }


    bool CheckNeightbor(Direction _dir)
    {
        Vector2Int dir = Globals.Instance.directions2D[(int)_dir];
        int x = GameManager.Instance.currentPlayerTilePosition.x;
        int y = GameManager.Instance.currentPlayerTilePosition.y;
        int worldSize = 64;
        Vector2Int targetDir = new Vector2Int(x + dir.x, y + dir.y);
        Vector2Int originDir = targetDir;
        targetDir.x = Mathf.Clamp(targetDir.x, 0, worldSize - 1);
        targetDir.y = Mathf.Clamp(targetDir.y, 0, worldSize - 1);
        bool hasExit = false;
        if (originDir == targetDir)
        {
            WorldTileType targetCheckTile = GameManager.Instance.currentWorldStructures[targetDir.x, targetDir.y];
            switch (targetCheckTile)
            {
                case WorldTileType.ROAD:
                case WorldTileType.TOWN:
                case WorldTileType.DUNGEON:
                case WorldTileType.CROSSROADS:
                    hasExit = true;
                    break;
                default:
                    hasExit = false;
                    break;
            }
        }
        return hasExit;
    }

    void CompileTerrain()
    {
        Texture2D newTexture = heightMap;
        Color[] texturePixels = newTexture.GetPixels();
        Color[] roadPixel = roadMap.GetPixels();
        for (int c = 0; c < texturePixels.Length; c++)
        {
            Color col = texturePixels[c];
            Color roadCol = roadPixel[c];
            if (col.grayscale > roadCol.grayscale) col = roadCol;
            texturePixels[c] = col;
        }
        newTexture.SetPixels(texturePixels);
        newTexture.Apply(true, false);
        heightMap = newTexture;
    }



    void GenerateTiles()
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
                    if (y <= Mathf.FloorToInt(heightMap.GetPixel(x, z).grayscale * 32)) value = 1;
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
        
        /*chunk = mapGrid.thisTilemap.chunkMap[0, 0, 0];
        chunk.placedTilesInChunk = grassTiles;
        chunk.hasChanged = true;
        mapGrid.thisTilemap.chunkMap[0, 0, 0] = chunk;
        mapGrid.TryPlaceTile(Vector3.zero, Vector3.zero, out tile);*/

        mapGrid.RebuildPendingChunks(false);
    }

    MAPGrid_PlacedTile tile;
    public WorldTile SpawnTile(int x, int y, int z)
    {
        WorldTile obj = new WorldTile();
        if (CheckIfSpawnable(x, y, z))
        {
            Vector3 targetPosition = new Vector3(x * tileWidth, y * tileHeight, z * tileWidth);
            if (y == 0 && worldLayers[1][x, z] == 0 && worldLayers[2][x, z] == 0) { //double check because for roads the rules are different
                obj = Instantiate<WorldTile>(prefabWorldTile, this.transform);
                obj.transform.localPosition = targetPosition;
                obj.TileType = TerrainTileType.ROAD;
                return obj;
            } else
            {
                obj.TileType = TerrainTileType.GRASS;
            }
            targetPosition += transform.position + Vector3.up * 0.5f;
            if (obj.TileType == TerrainTileType.GRASS)
            {
                grassTiles.Add(new Vector3Int(x, y, z));
                mapGrid.TryPlaceTile(targetPosition, Vector3.zero, out tile);
                targetPosition -= Vector3.up * 0.75f;
                mapGrid.TryPlaceTile(targetPosition, Vector3.zero, out tile);
                targetPosition -= Vector3.up * 0.25f;
                mapGrid.TryPlaceTile(targetPosition, Vector3.zero, out tile);
            }
            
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
            
            if(worldLayers[y+1][x, y] == 0)
            {
                topTiles.Add(new Vector3Int(x, y, z));
                return true;
            }
            if (x == 0 || x == gridWith - 1) return true;
            if (z == 0 || z == gridWith - 1) return true;
            

            Vector2Int curDir = new Vector2Int(x,z);
            Vector2Int[] dirToCheck = new Vector2Int[] { new Vector2Int(0,0) };
            dirToCheck = Globals.Instance.directions2D.Concat(dirToCheck).ToArray();
            foreach (Vector2Int dir in dirToCheck)
            {
                Vector2Int checkDir = curDir + dir;
                //for (int checkY = -1; checkY <= 1; checkY++)
                //for (int checkY = 0; checkY <= 1; checkY++)
                //{
                    int testY = y;
                    checkDir.x = Mathf.Clamp(checkDir.x, 0, gridWith-1);
                    checkDir.y = Mathf.Clamp(checkDir.y, 0, gridWith - 1);
                    if (testY <= gridHeight && testY >= 0)
                    {
                        if (worldLayers[testY][checkDir.x, checkDir.y] == 0) return true;
                    }
                //}
            }
            

            /*
            if (worldLayers[y][x - 1, z - 1] == 0) return true;
            if (worldLayers[y][x + 1, z] == 0) return true;
            if (worldLayers[y][x, z - 1] == 0) return true;
            if (worldLayers[y][x, z + 1] == 0) return true;
            */

            if (y < gridHeight - 1) {
                if(worldLayers[y + 1][x, z] == 0) return true;
                if (worldLayers[y + 1][x - 1, z] == 0) return true;
                if (worldLayers[y + 1][x + 1, z] == 0) return true;
                if (worldLayers[y + 1][x, z - 1] == 0) return true;
                if (worldLayers[y + 1][x, z + 1] == 0) return true;
            }
            if (y > 0)
            {
                if (worldLayers[y - 1][x, z] == 0) return true;
                if (worldLayers[y - 1][x - 1, z] == 0) return true;
                if (worldLayers[y - 1][x + 1, z] == 0) return true;
                if (worldLayers[y - 1][x, z - 1] == 0) return true;
                if (worldLayers[y - 1][x, z + 1] == 0) return true;
            }
        }
        
        return false;
    }

}
