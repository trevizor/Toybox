using System.Collections.Generic;
using UnityEngine;


public enum Direction
{
    N = 0,
    NE = 1,
    E = 2,
    SE = 3,
    S = 4,
    SW = 5,
    W = 6,
    NW = 7,
    U = 8,
    UN = 9,
    UNE = 10,
    UE = 11,
    USE = 12,
    US = 13,
    USW = 14,
    UW = 15,
    UNW = 16,
    D = 17,
    DN = 18,
    DNE = 19,
    DE = 20,
    DSE = 21,
    DS = 22,
    DSW = 23,
    DW = 24,
    DNW = 25,
}
public enum KeycardColor
{
    NONE,
    K_RED,
    K_BLUE,
    K_GREEN,
    K_ORANGE,
    K_PERM_TUT,
    K_PERM_M_0,
    K_PERM_DEBUG,
    K_PERM_REACTORPATH,
    K_PERM_BIOLAB,
    K_PERM_CRYOCHAMBERS,
    K_PERM_WORKSHOP,
    K_PERM_LAUNCHBAY,
    K_PERM_BRIDGE,
    K_PERM_ENGINE,
    K_PERM_LIVING_QUARTERS,
    K_LOCKED,
}

public enum OptionsActions
{
    NEW_GAME,
    CONTINUE,
    OPTIONS,
    RANDOM_PLANET,
    DEBUG_PLANET,
    QUIT,
    FULLSCREEN,
    DRAW_DISTANCE,
    CONTROLLER_UI,
    BACK,
    DEBUG_FIND_BUILDING,
    DEBUG_FIND_CREATURE,
    REST,
    RETURN_TO_SHIP,
    RETURN_TO_POD,
    GIVE_DATA,
    COMPLETE_CURRENT_MISSION,
    PIXELATEAMOUNT,
    OBJECTVIEWMODIFIER,
    MOUSEX,
    MOUSEY,
    CONTROLLER_X,
    CONTROLLER_Y,
    DEADZONE_X,
    DEADZONE_Y,
    INVERT_CONTROLLER_Y,
    VIDEO_SETTINGS,
    CONTROL_SETTINGS,
    SOUND_SETTINGS,
    LANGUAGE,
    BACK_TO_SETTINGS,
    GRASS_DISTANCE,
    CREATURE_POPULATION,
    VOL_MASTER,
    VOL_SFX,
    VOL_BGM,
    RESET_SETTINGS,
    RENDER_SCALE,
    RESTART,
    RANDOM_SEED,
    TOGGLE_LOGO,
    LOAD_AS_TUTORIAL,
    ENABLE_SHADOWS,
    STARTING_LANGUAGE_US,
    STARTING_LANGUAGE_PTBR,
    USE_LBANDAGE,
    USE_MBANDAGE,
    USE_HBANDAGE,
    QUICK_SAVE,
    OPEN_FAST_TRAVEL,
    RETURN_TO_SHIP_POPUP,
    FOV,
    ADVANCED_ANIMATIONS,
    LOAD_PROFILE,
    DELETE_PROFILE,
    DISABLE_NOISE,
    GAMMA,
    HEADBOBBING,
    RESOLUTION,
    REFRESHRATE,
    VSYNC,
    VIRTUAL_MOUSE,
    CENTERDOT,
    VERTICAL_LINES_AMOUNT,
    CONTROL_REBIND,
    AGRESSIVE_CREATURES,
    PERFORMANCE_OPTIONS,
    VIEW_LOG,
    VIEW_PROJECTS,
    INVERT_Y_MOUSE,
    LOW_GRASS,
    DIALOG_SLOWDOWN,
    CONTROLLER_TYPE,
    OPEN_CREDITS,
    VIEW_UPGRADES,
    CHIP_MANAGER,
    DISABLEFX
}
public class OptionsValues
{
    public string translation;
    public OptionsActions action;
    public OptionsValues(string _translation, OptionsActions _action)
    {
        translation = _translation;
        action = _action;
    }
}

[System.Serializable]
public enum ResourceType
{
    None = -1,
    Fiber = 0,
    Micrometal = 1,
    ComplexCloth = 2,
    Microchip = 3,
    AdvancedCloth = 4,
    Stabilizers = 5,
    Battery = 6,
    LightBandage = 7,
    MediumBandage = 8,
    HeavyBandage = 9,
    MotherBoard = 10,
    Microfiber = 11,
    DNA = 12,
    TravelPack = 13,
    EncryptedData = 14,
    Heatsink = 15,
    Conductor = 16,
    Receiver = 17,
    MobileTransmitter = 18,
    OpticalCable = 19,
    DigitalKeys = 20,
}

public class ResourceTypeData
{
    public ResourceType type;
    public int amount = 0;
}

public enum Collectables
{
    None = 0,
    Relic = 1
}

public enum ObjectiveList
{
    M_NONE = 0,
    M_FIND_FACILITY = 10,
    M_ON_HOLD = 500,
    M_FINISHED_GAME = 1000,
}

public class Globals : MonoBehaviour
{
    static Globals mInstance;
    public static Globals Instance
    {
        get
        {
            if (mInstance == null)
            {
                mInstance = GameObject.FindFirstObjectByType<Globals>();
                if (mInstance == null)
                {
                    GameObject go = Resources.Load("RPGGlobals") as GameObject;
                    go = GameObject.Instantiate(go);
                    mInstance = GameObject.FindFirstObjectByType<Globals>();
                    mInstance.Start();
                }
            }
            return mInstance;
        }
    }

    [HideInInspector]
    public Vector3Int[] directions;
    [HideInInspector]
    public Vector2Int[] directions2D;


    public Material roadMaterial;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (Globals.Instance != this)
        {
            Destroy(this.gameObject);
            return;
        }
        SetupGlobals();
    }

    void SetupGlobals()
    {
        //Setups globals

        directions = new Vector3Int[System.Enum.GetValues(typeof(Direction)).Length];
        directions[(int)Direction.N] = new Vector3Int(0, 0, -1);
        directions[(int)Direction.NE] = new Vector3Int(1, 0, -1);
        directions[(int)Direction.E] = new Vector3Int(1, 0, 0);
        directions[(int)Direction.SE] = new Vector3Int(1, 0, 1);
        directions[(int)Direction.S] = new Vector3Int(0, 0, 1);
        directions[(int)Direction.SW] = new Vector3Int(-1, 0, 1);
        directions[(int)Direction.W] = new Vector3Int(-1, 0, 0);
        directions[(int)Direction.NW] = new Vector3Int(-1, 0, -1);
        directions[(int)Direction.U] = new Vector3Int(0, 1, 0);
        directions[(int)Direction.UN] = new Vector3Int(0, 1, -1);
        directions[(int)Direction.UNE] = new Vector3Int(1, 1, -1);
        directions[(int)Direction.UE] = new Vector3Int(1, 1, 0);
        directions[(int)Direction.USE] = new Vector3Int(1, 1, 1);
        directions[(int)Direction.US] = new Vector3Int(0, 1, 1);
        directions[(int)Direction.USW] = new Vector3Int(-1, 1, 1);
        directions[(int)Direction.UW] = new Vector3Int(-1, 1, 0);
        directions[(int)Direction.UNW] = new Vector3Int(-1, 1, -1);
        directions[(int)Direction.D] = new Vector3Int(0, -1, 0);
        directions[(int)Direction.DN] = new Vector3Int(0, -1, -1);
        directions[(int)Direction.DNE] = new Vector3Int(1, -1, -1);
        directions[(int)Direction.DE] = new Vector3Int(1, -1, 0);
        directions[(int)Direction.DSE] = new Vector3Int(1, -1, 1);
        directions[(int)Direction.DS] = new Vector3Int(0, -1, 1);
        directions[(int)Direction.DSW] = new Vector3Int(-1, -1, 1);
        directions[(int)Direction.DW] = new Vector3Int(-1, -1, 0);
        directions[(int)Direction.DNW] = new Vector3Int(-1, -1, -1);


        directions2D = new Vector2Int[8];
        directions2D[(int)Direction.N] = new Vector2Int(0, -1);
        directions2D[(int)Direction.NE] = new Vector2Int(1, -1);
        directions2D[(int)Direction.E] = new Vector2Int(1, 0);
        directions2D[(int)Direction.SE] = new Vector2Int(1, 1);
        directions2D[(int)Direction.S] = new Vector2Int(0, 1);
        directions2D[(int)Direction.SW] = new Vector2Int(-1, 1);
        directions2D[(int)Direction.W] = new Vector2Int(-1, 0);
        directions2D[(int)Direction.NW] = new Vector2Int(-1, -1);

    }

    public double GetUTCMiliseconds()
    {
        System.TimeSpan ts = new System.TimeSpan(System.DateTime.UtcNow.Ticks);
        double ms = ts.TotalMilliseconds;
        return ms;
    }
    public double GetUTCSeconds()
    {
        System.TimeSpan ts = new System.TimeSpan(System.DateTime.UtcNow.Ticks);
        double ms = (ts.TotalMilliseconds / 1000);
        return ms;
    }
    public static Texture2D RotateTexture(Texture2D originalTexture, int amount)
    {
        Texture2D newTexture = RotateTexture(originalTexture, true);
        amount--;
        while (amount > 0)
        {
            newTexture = RotateTexture(newTexture, true);
            amount--;
        }
        return newTexture;
    }

    public static Texture2D RotateTexture(Texture2D originalTexture, bool clockwise)
    {
        Color32[] original = originalTexture.GetPixels32();
        Color32[] rotated = new Color32[original.Length];
        int w = originalTexture.width;
        int h = originalTexture.height;

        int iRotated, iOriginal;

        for (int j = 0; j < h; ++j)
        {
            for (int i = 0; i < w; ++i)
            {
                iRotated = (i + 1) * h - j - 1;
                iOriginal = clockwise ? original.Length - 1 - (j * w + i) : j * w + i;
                rotated[iRotated] = original[iOriginal];
            }
        }

        Texture2D rotatedTexture = new Texture2D(h, w);
        rotatedTexture.SetPixels32(rotated);
        rotatedTexture.Apply(false, false);
        return rotatedTexture;
    }

    public static Texture2D DuplicateTexture(Texture2D source)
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


    public Vector2 DegreeToVector2Direction(float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Sin(radians), Mathf.Cos(radians));
    }
    public int GetPressedNumber()
    {
        if (Input.anyKeyDown)
        {
            for (int number = 0; number <= 9; number++)
            {
                if (Input.GetKeyDown(number.ToString()))
                    return number;
                if (Input.GetKeyDown("[" + number.ToString() + "]"))
                    return number;
            }
        }
        return -1;
    }

    public float SQRCameraDistance(Transform _transform)
    {
        Vector2 cameraHorPos = new Vector2(Camera.main.transform.position.x, Camera.main.transform.position.z);
        Vector2 transfHorPos = new Vector2(_transform.position.x, _transform.position.z);
        return (cameraHorPos - transfHorPos).sqrMagnitude;
    }

    public float HorizontalSQRMagnitude(Vector3 _vector3)
    {
        Vector2 newVec = new Vector2(_vector3.x, _vector3.z);
        return newVec.sqrMagnitude;
    }

    public float HorizontalMagnitude(Vector3 _vector3)
    {
        Vector2 newVec = new Vector2(_vector3.x, _vector3.z);
        return newVec.magnitude;
    }

    public float HorizontalSpeed(Vector3 speed)
    {
        float x = Mathf.Abs(speed.x);
        float z = Mathf.Abs(speed.z);
        return x + z;
    }

    public Vector2 RotateVector2(Vector2 v, float delta)
    {
        delta = delta * Mathf.Deg2Rad;
        return new Vector2(
            v.x * Mathf.Cos(delta) - v.y * Mathf.Sin(delta),
            v.x * Mathf.Sin(delta) + v.y * Mathf.Cos(delta)
        );
    }

}
