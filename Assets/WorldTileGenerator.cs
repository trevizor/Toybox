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

    public Texture2D[] possibleHeightMaps;
    public Texture2D[] possibleRoads;
    public Texture2D heightMap;
    public Texture2D roadMap;

    public bool[] hasExit;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        GameManager.Instance.currentSeed = Random.Range(0, 9999);
        Random.InitState(GameManager.Instance.currentSeed);
        hasExit = new bool[8];
        
        //these values must come from the global map
        hasExit[(int)Direction.N] = Random.Range(0f, 1f) > 0.5f;
        hasExit[(int)Direction.E] = Random.Range(0f, 1f) > 0.5f;
        hasExit[(int)Direction.S] = Random.Range(0f, 1f) > 0.5f;
        hasExit[(int)Direction.W] = Random.Range(0f, 1f) > 0.5f;
        int targetheightMap = Random.Range(0, possibleHeightMaps.Length);
        heightMap = DuplicateTexture(possibleHeightMaps[targetheightMap]);
        int rotateAmount = Random.Range(0, 4);
        heightMap = Globals.RotateTexture(heightMap, rotateAmount);
        heightMap = IncreaseTerrainHeight(heightMap);

        if (hasExit[(int)Direction.N])
        {
            int targetRoad = Random.Range(0, possibleRoads.Length);
            roadMap = DuplicateTexture(possibleRoads[targetRoad]);
            CompileTerrain();
        }
        Debug.Log("end rotate");
        if (hasExit[(int)Direction.E])
        {
            int targetRoad = Random.Range(0, possibleRoads.Length);
            roadMap = DuplicateTexture(possibleRoads[targetRoad]);
            roadMap = Globals.RotateTexture(roadMap, 1);
            CompileTerrain();
        }
        Debug.Log("end rotate");
        if (hasExit[(int)Direction.S])
        {
            int targetRoad = Random.Range(0, possibleRoads.Length);
            roadMap = DuplicateTexture(possibleRoads[targetRoad]);
            roadMap = Globals.RotateTexture(roadMap, 2);
            CompileTerrain();
        }
        Debug.Log("end rotate");
        if (hasExit[(int)Direction.W])
        {
            int targetRoad = Random.Range(0, possibleRoads.Length);
            roadMap = DuplicateTexture(possibleRoads[targetRoad]);
            roadMap = Globals.RotateTexture(roadMap, 3);
            CompileTerrain();
        }
        Debug.Log("end rotate");
        transform.position = new Vector3(-(tileWidth * gridWith)/2f, 0f, -(tileWidth* gridWith)/ 2f);
        Generate();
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
    }

    public Texture2D DuplicateTexture(Texture2D source)
    {
        RenderTexture renderTex = RenderTexture.GetTemporary(
                    source.width,
                    source.height,
                    0,
                    RenderTextureFormat.ARGB32,
                    RenderTextureReadWrite.Default);

        Graphics.Blit(source, renderTex);
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = renderTex;
        Texture2D readableText = new Texture2D(source.width, source.height, TextureFormat.ARGB32, false);
        readableText.ignoreMipmapLimit = source.ignoreMipmapLimit;
        readableText.filterMode = source.filterMode;
        readableText.wrapMode = source.wrapMode;
        readableText.name = source.name;
        readableText.ReadPixels(new Rect(0, 0, renderTex.width, renderTex.height), 0, 0);
        readableText.Apply();
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(renderTex);
        return readableText;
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
