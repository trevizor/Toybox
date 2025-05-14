using System.Collections;
using System.Collections.Generic;
using Rewired;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum RewardTypes
{
    NONE = 0,
    OTHER = 1,
    BOTANIC_CARD = 2
}

public class GameManager : MonoBehaviour
{
    static GameManager mInstance;


    private static bool HasInit = false;
    public bool justOpenedGame = true;
    public bool isDebug = false;
    public bool isDemo = false;
    public int currentSeed;
    public string currentSceneTitle;
    public int seedModifier = 0;
    public bool enableSFX = true;
    public bool enableBGM = true;
    public string[] objectives;
    public string debugString = "";
    public string currentPlanetName = "";
    public int targetFrameRate = 60;
    public Texture2D currentWorldMap;
    public bool isPaused = false;
    public int randomDialogTriggered = 0;
    public PlayerManager player;
    public DialogManager dialogManager;
    public WorldBiomeType[,] currentWorldBiomes;
    public WorldTileType[,] currentWorldStructures;

    public Vector2Int currentPlayerTilePosition = Vector2Int.zero;
    public Direction playerLastTravelDirection = Direction.N;


    public static GameManager Instance
    {
        get
        {
            if (mInstance == null)
            {
                GameObject go = new GameObject("GameManager Instance");
                mInstance = go.AddComponent<GameManager>();
                mInstance.currentSeed = 0;
                mInstance.Setup();
                if (Application.isEditor)
                {
                    mInstance.isDebug = false;
                }
                mInstance.isDemo = false;
            }
            return mInstance;
        }
    }

    private void Start()
    {
        if (GameManager.Instance != this)
        {
            Destroy(this.gameObject);
        }
    }

    public void LoadAreaMap(int x, int y, Direction origin)
    {
        currentPlayerTilePosition.x = x;
        currentPlayerTilePosition.y = y;
        playerLastTravelDirection = origin;
        SceneManager.LoadScene("WorldChunk");
    }

    void Setup()
    {
        SceneManager.sceneLoaded += this.OnLevelFinishedLoading;
        Application.targetFrameRate = targetFrameRate;
        if (currentSeed == -1)
        {
            currentSeed = Random.Range(0, 9999);
            PlayerPrefs.SetInt("lastSeed", -1);
        }

        if (!HasInit)
        {
            HasInit = true;
        }
        DontDestroyOnLoad(this);
        //isDebug = true;
    }

    public void UpdateLastSeed()
    {
        
    }

    public void SetChunkSeed(int x, int y, int modifier = 0)
    {
        int targetSeed = GameManager.Instance.currentSeed + x * 3 + y * 2 + modifier;
        Random.InitState(targetSeed);
    }

    public void SetOffsetSeed()
    {
        GameManager.Instance.seedModifier += 331;
        Random.InitState(GameManager.Instance.seedModifier + GameManager.Instance.currentSeed);
    }
    public void SetPlanetSeed()
    {
        Random.InitState(GameManager.Instance.currentSeed);
    }

    RenderTexture tempTargetImage;
    int tempSeed;
    string tempscene;
    public void SaveScreenShot(RenderTexture _targetImage, int seed, string _scene)
    {
        tempTargetImage = _targetImage;
        tempSeed = seed;
        tempscene = _scene;
        saveScreenshot = true;
    }

    public void SaveImageFile(Texture2D _targetImage, string _filename)
    {
        var dirPath = Application.dataPath + "/PostCards";
        if (!System.IO.Directory.Exists(dirPath))
        {
            System.IO.Directory.CreateDirectory(dirPath);
        }
        byte[] bytes;
        Texture2D tex;
        tex = new Texture2D(_targetImage.width, _targetImage.height, TextureFormat.ARGB4444, false, true);
        tex.ReadPixels(new Rect(0, 0, _targetImage.width, _targetImage.height), 0, 0);
        Color[] texturePixels = tex.GetPixels();
        tex.SetPixels(texturePixels);
        tex.Apply(false, false);
        bytes = tex.EncodeToPNG();
        string fullfilename = dirPath + "/" + _filename + "_" + Random.Range(0, 100000) + ".png";
        System.IO.File.WriteAllBytes(fullfilename, bytes);
        Debug.Log("Saved: " + fullfilename);
        //hudController.AddOSDMessage("Postcard created: " + fullfilename);
        saveScreenshot = false;
    }

    private void SavePostcardFile()
    {
        var dirPath = Application.dataPath + "/PostCards";
        if (!System.IO.Directory.Exists(dirPath))
        {
            System.IO.Directory.CreateDirectory(dirPath);
        }
        byte[] bytes;
        Texture2D tex;
        tex = new Texture2D(tempTargetImage.width, tempTargetImage.height, TextureFormat.ARGB4444, false, true);
        var oldRt = RenderTexture.active;
        RenderTexture.active = tempTargetImage;
        tex.ReadPixels(new Rect(0, 0, tempTargetImage.width, tempTargetImage.height), 0, 0);
        Color[] texturePixels = tex.GetPixels();
        for (int c = 0; c < texturePixels.Length; c++)
        {
            Color col = texturePixels[c];
            col.a = 1;
            col.r += 0.04f;
            col.g += 0.04f;
            col.b += 0.04f;
            texturePixels[c] = col;
        }

        tex.SetPixels(texturePixels);
        tex.Apply(false, false);

        RenderTexture.active = oldRt;
        bytes = tex.EncodeToPNG();
        string fullfilename = dirPath + "/" + tempscene.Replace("_", "").ToUpper() + "_" + tempSeed.ToString() + "_" + Random.Range(0, 100000) + ".png";
        System.IO.File.WriteAllBytes(fullfilename, bytes);
        Debug.Log("Saved: " + fullfilename);
        //hudController.AddOSDMessage("Postcard created: " + fullfilename);
        saveScreenshot = false;
    }

    private bool saveScreenshot = false;
    public void LateUpdate()
    {
        if (saveScreenshot) SavePostcardFile();
    }

    public void UpdateSeed(int _seed)
    {
        currentSeed = _seed;
    }

    public void OnLevelFinishedLoading(Scene scene, LoadSceneMode mode)
    {
        
    }

}
