using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public enum ControllerTypes
{
    AUTO,
    MOUSE,
    XBOX,
    PS
}
public class Settings : MonoBehaviour
{

    public Vector2 mouseSensitivity = Vector2.one;
    public float virtualMouse = 1f;
    public Vector2 controllerSensitivity = new Vector2(1.2f, 0.9f);
    public Vector2 controllerDeadzone = new Vector2(0f, 0.1f);
    public int fullscreenModeId = 0;
    public int currentResolutionId = -1;
    public int currentRefreshRateId = 3;
    [HideInInspector]
    public Vector2Int[] resolutions = {
        new Vector2Int(800,600),
        new Vector2Int(1024,768),
        new Vector2Int(1280,720),
        new Vector2Int(1280,800),
        new Vector2Int(1366,768),
        new Vector2Int(1440,900),
        new Vector2Int(1600,900),
        new Vector2Int(1680,1050),
        new Vector2Int(1920,1080),
        new Vector2Int(1920,1200),
        new Vector2Int(2560,1440),
        new Vector2Int(3440,1440),
        new Vector2Int(3840,2160),
        new Vector2Int(7680,4320),

    };
    [HideInInspector]
    public int[] refreshRates =
    {
        30,
        40,
        45,
        60,
        90,
        120,
        144,
        160,
        240
    };

    public bool vsync = true;
    public int PixelateDownsamples = 1;
    public float spawnRangeModifier = 0.5f;
    public float objectViewModifier = 0.8f;
    public float creatureModifier = 1f;
    public int grassDistance = 200;
    public bool useControllerButtons = true;
    public ControllerTypes currentControllerTips = ControllerTypes.AUTO;
    public bool isUsingPlaystationController = false;
    public bool enableShadows = true;
    public bool forceCenterDot = true;
    public bool enableAdvanceAnimations = true;
    public bool disableNoise = true;
    public bool agressive_creatures = true;
    public bool dialog_slowdown = false;
    public float gamma = -0.5f;
    public float headbobbing = 1f;
    public bool invertControllerY = false;
    public bool useLowGrass = false;
    public float vol_master = 1f;
    public float vol_sfx = 1f;
    public float vol_bgm = 0.8f;
    public float fov = 60f;
    public float renderScale = 1f;
    public int VERTICAL_LINES_AMOUNT = 400;
    public string language = "EN";
    public bool disableFX = false;
    public static Settings _i;
    private int minimumLastVersion = 15;
    private int lastVersion = -1;

    const int defaultVerticalLines = 240;
    public static Settings Instance
    {
        get
        {
            if (_i == null)
            {
                _i = GameObject.FindObjectOfType<Settings>();
                if (_i == null)
                {
                    GameObject go = new GameObject();
                    _i = go.AddComponent<Settings>();
                    go.name = "Settings";
                }
                _i.GetSavedSettings();
                _i.UpdateResolution();
            }

            return _i;
        }
    }

    // Start is called before the first frame update
    void Start()
    {
        if (Instance != this)
        {
            Destroy(this.gameObject);
            return;
        }
        if (SaveManager.Instance.GetFloat("hasSavedConfigs") != 1f)
        {
            SetupDefaultValues();
        }
        GetSavedSettings();
        DontDestroyOnLoad(_i);
        Debug.Log(minimumLastVersion + " // " + lastVersion + " versions");
    }

    public void UpdateResolution()
    {
        FullScreenMode targetFullScreenMode = (FullScreenMode)fullscreenModeId;
        Vector2Int targetResolution;
        if(currentResolutionId > 0)
        {
            targetResolution = resolutions[currentResolutionId];
        } else
        {
            targetResolution = new Vector2Int(Display.main.systemWidth, Display.main.systemHeight);
        }
        
        RefreshRate targetRefreshRate = new RefreshRate() { numerator = (uint)refreshRates[currentRefreshRateId], denominator = 1 };
        Screen.SetResolution(targetResolution.x, targetResolution.y, targetFullScreenMode, targetRefreshRate);
        if (vsync)
        {
            QualitySettings.vSyncCount = 1;
        }
        else
        {
            QualitySettings.vSyncCount = 0;
        }
    }

    public void SetupDefaultValues()
    {
        Debug.Log("setting up default values");
        int screenHeight = Screen.height;
        forceCenterDot = true;
        mouseSensitivity = Vector2.one;
        virtualMouse = 1f;
        controllerSensitivity = new Vector2(1.4f, 0.6f);
        controllerDeadzone = new Vector2(0.15f, 0.2f);
        PixelateDownsamples = 0;
        spawnRangeModifier = 1.0f;
        objectViewModifier = 0.8f;
        creatureModifier = 1f;
        grassDistance = 200;
        useControllerButtons = false;
        isUsingPlaystationController = false;
        agressive_creatures = true;
        enableShadows = true;
        enableAdvanceAnimations = true;
        vol_master = 0.6f;
        vol_sfx = 1f;
        vol_bgm = 0.45f;
        VERTICAL_LINES_AMOUNT = defaultVerticalLines;
        gamma = 0f;
        headbobbing = 1f;
        fov = 60f;
        disableNoise = true;
        dialog_slowdown = false;
        disableFX = false;
        currentResolutionId = -1;
        currentRefreshRateId = 3;
        fullscreenModeId = (int)FullScreenMode.FullScreenWindow;
        vsync = true;
        useLowGrass = false;
        if (screenHeight <= 800) //gambiarra for steam deck (will change at some point)
        {
            currentControllerTips = ControllerTypes.XBOX;
            useControllerButtons = true;
            enableShadows = false;
            enableAdvanceAnimations = false;
            useLowGrass = true;
            spawnRangeModifier = 0.5f;
            objectViewModifier = 0.5f;
            creatureModifier = 0.75f;
            grassDistance = 0;
        }
        ClampAllValues();
        SaveSettings();
    }

    public void GetSavedSettings()
    {
        objectViewModifier = SaveManager.Instance.GetFloat("objectViewModifier");
        spawnRangeModifier = SaveManager.Instance.GetFloat("spawnRangeModifier");
        PixelateDownsamples = SaveManager.Instance.GetInt("pixelateamount");
        mouseSensitivity.x = SaveManager.Instance.GetFloat("mouseSensitivity.x");
        mouseSensitivity.y = SaveManager.Instance.GetFloat("mouseSensitivity.y");
        forceCenterDot = SaveManager.Instance.GetInt("forceCenterDot") == 1 ? true : false;
        virtualMouse = SaveManager.Instance.GetFloat("virtualMouse");
        controllerSensitivity.x = SaveManager.Instance.GetFloat("controllerSensitivity.x");
        controllerSensitivity.y = SaveManager.Instance.GetFloat("controllerSensitivity.y");
        controllerDeadzone.x = SaveManager.Instance.GetFloat("controllerDeadzone.x");
        controllerDeadzone.y = SaveManager.Instance.GetFloat("controllerDeadzone.y");
        useControllerButtons = SaveManager.Instance.GetInt("useControllerButtons") == 0 ? false : true;
        currentControllerTips = (ControllerTypes) SaveManager.Instance.GetInt("currentControllerTips");
        isUsingPlaystationController = SaveManager.Instance.GetInt("isUsingPlaystationController") == 0 ? false : true;
        enableShadows = SaveManager.Instance.GetInt("enableShadows") == 0 ? false : true;
        enableAdvanceAnimations = SaveManager.Instance.GetInt("enableAdvanceAnimations") == 0 ? false : true;
        useLowGrass = SaveManager.Instance.GetInt("useLowGrass") == 0 ? false : true;
        disableNoise = SaveManager.Instance.GetInt("disableNoise") == 0 ? false : true;
        vsync = SaveManager.Instance.GetInt("vsync") == 0 ? false : true;
        creatureModifier = SaveManager.Instance.GetFloat("creatureModifier");
        gamma = SaveManager.Instance.GetFloat("gamma");
        headbobbing = SaveManager.Instance.GetFloat("headbobbing");
        vol_master = SaveManager.Instance.GetFloat("vol_master");
        vol_sfx = SaveManager.Instance.GetFloat("vol_sfx");
        vol_bgm = SaveManager.Instance.GetFloat("vol_bgm");
        renderScale = SaveManager.Instance.GetFloat("renderScale");
        VERTICAL_LINES_AMOUNT = (int) SaveManager.Instance.GetFloat("VERTICAL_LINES_AMOUNT");
        grassDistance = Mathf.RoundToInt(SaveManager.Instance.GetFloat("grassDistance"));
        fov = Mathf.RoundToInt(SaveManager.Instance.GetFloat("fov"));
        language = SaveManager.Instance.GetString("language");
        invertControllerY = SaveManager.Instance.GetInt("invertControllerY") == 0 ? false : true;
        agressive_creatures = SaveManager.Instance.GetInt("agressive_creatures") == 0 ? false : true;
        dialog_slowdown = SaveManager.Instance.GetInt("dialog_slowdown") == 0 ? false : true;
        disableFX = SaveManager.Instance.GetInt("disableFX") == 0 ? false : true;
        if (fov == 0f) fov = 50f;
        currentResolutionId = SaveManager.Instance.GetInt("currentResolutionId");
        currentRefreshRateId = SaveManager.Instance.GetInt("currentRefreshRateId");
        fullscreenModeId = SaveManager.Instance.GetInt("fullscreenModeId");
        lastVersion = SaveManager.Instance.GetInt("minimumLastVersion");
        
        ClampAllValues();
        ParseControllerTips();
        if (!CheckMinimumRunVersion(lastVersion))
        {
            SetupDefaultValues();
            lastVersion = minimumLastVersion;
        }
    }

    public bool CheckMinimumRunVersion(int _last)
    {
        return _last == minimumLastVersion;
    }

    public void ParseControllerTips()
    {
        switch (currentControllerTips)
        {
            case ControllerTypes.XBOX:
                useControllerButtons = true;
                isUsingPlaystationController = false;
                break;
            case ControllerTypes.PS:
                useControllerButtons = true;
                isUsingPlaystationController = true;
                break;
            case ControllerTypes.MOUSE:
                useControllerButtons = false;
                isUsingPlaystationController = false;
                break;
        }
    }

    public void SaveSettings()
    {
        ParseControllerTips();
        SaveManager.Instance.SetFloat("hasSavedConfigs", 1f);
        SaveManager.Instance.SetFloat("objectViewModifier", objectViewModifier);
        SaveManager.Instance.SetFloat("spawnRangeModifier", spawnRangeModifier);
        SaveManager.Instance.SetInt("pixelateamount", PixelateDownsamples);
        SaveManager.Instance.SetFloat("mouseSensitivity.x", mouseSensitivity.x);
        SaveManager.Instance.SetFloat("mouseSensitivity.y", mouseSensitivity.y);
        SaveManager.Instance.SetFloat("virtualMouse", virtualMouse);
        SaveManager.Instance.SetFloat("controllerSensitivity.x", controllerSensitivity.x);
        SaveManager.Instance.SetFloat("controllerSensitivity.y", controllerSensitivity.y);
        SaveManager.Instance.SetFloat("controllerDeadzone.x", controllerDeadzone.x);
        SaveManager.Instance.SetFloat("controllerDeadzone.y", controllerDeadzone.y);
        SaveManager.Instance.SetInt("useControllerButtons", useControllerButtons ? 1 : 0);
        SaveManager.Instance.SetInt("currentControllerTips", (int)currentControllerTips);
        SaveManager.Instance.SetInt("isUsingPlaystationController", isUsingPlaystationController ? 1 : 0);
        SaveManager.Instance.SetInt("enableShadows", enableShadows ? 1 : 0);
        SaveManager.Instance.SetInt("useLowGrass", useLowGrass ? 1 : 0);
        SaveManager.Instance.SetInt("enableAdvanceAnimations", enableAdvanceAnimations ? 1 : 0);
        SaveManager.Instance.SetInt("disableNoise", disableNoise ? 1 : 0);
        SaveManager.Instance.SetFloat("creatureModifier", creatureModifier);
        SaveManager.Instance.SetInt("forceCenterDot", forceCenterDot ? 1 : 0); 
        SaveManager.Instance.SetFloat("grassDistance", grassDistance);
        SaveManager.Instance.SetFloat("vol_master", vol_master);
        SaveManager.Instance.SetFloat("vol_sfx", vol_sfx);
        SaveManager.Instance.SetFloat("vol_bgm", vol_bgm);
        SaveManager.Instance.SetFloat("renderScale", renderScale);
        SaveManager.Instance.SetFloat("VERTICAL_LINES_AMOUNT", VERTICAL_LINES_AMOUNT);
        SaveManager.Instance.SetFloat("fov", fov);
        SaveManager.Instance.SetFloat("gamma", gamma);
        SaveManager.Instance.SetFloat("headbobbing", headbobbing);
        SaveManager.Instance.SetString("language", language);
        SaveManager.Instance.SetInt("fullscreenModeId", fullscreenModeId);
        SaveManager.Instance.SetInt("currentResolutionId", currentResolutionId);
        SaveManager.Instance.SetInt("currentRefreshRateId", currentRefreshRateId);
        SaveManager.Instance.SetInt("invertControllerY", invertControllerY ? 1 : 0);
        SaveManager.Instance.SetInt("agressive_creatures", agressive_creatures ? 1 : 0);
        SaveManager.Instance.SetInt("dialog_slowdown", dialog_slowdown ? 1 : 0);
        SaveManager.Instance.SetInt("disableFX", disableFX ? 1 : 0);
        SaveManager.Instance.SetInt("vsync", vsync ? 1 : 0);
        if (SaveManager.Instance.generalData == null) SaveManager.Instance.GetGeneralData();
        SaveManager.Instance.SetInt("minimumLastVersion", minimumLastVersion);
        SaveManager.Instance.generalData.lastSettingsVersion = minimumLastVersion;
    }

    public string GetActionValueString(OptionsActions action)
    {
        string pageText = "";
        switch (action)
        {
            case OptionsActions.FULLSCREEN:
                pageText += "    " + LC._i.getString(((FullScreenMode)Settings.Instance.fullscreenModeId).ToString());
                break;
            case OptionsActions.RESOLUTION:
                if (Settings.Instance.currentResolutionId < 0)
                {
                    pageText += "  " + "AUTO";
                }
                else
                {
                    Vector2Int currentRes = Settings.Instance.resolutions[Settings.Instance.currentResolutionId];
                    pageText += "  " + (currentRes.x).ToString() + "x" + (currentRes.y).ToString();
                }

                break;
            case OptionsActions.REFRESHRATE:
                int currentRef = Settings.Instance.refreshRates[Settings.Instance.currentRefreshRateId];
                pageText += "    " + currentRef.ToString();
                break;
            case OptionsActions.VSYNC:
                pageText += "    " + LC._i.getString(Settings.Instance.vsync.ToString());
                break;
            case OptionsActions.DRAW_DISTANCE:
                pageText += "    " + Settings.Instance.spawnRangeModifier.ToString("0.00");
                break;
            case OptionsActions.PIXELATEAMOUNT:
                pageText += "    " + Settings.Instance.PixelateDownsamples.ToString("0");
                break;

            case OptionsActions.VERTICAL_LINES_AMOUNT:
                pageText += "    " + Settings.Instance.VERTICAL_LINES_AMOUNT.ToString("0.00");
                break;
            case OptionsActions.RENDER_SCALE:
                pageText += "    " + Settings.Instance.renderScale.ToString("0.0000");
                break;
            case OptionsActions.GAMMA:
                pageText += "    " + Settings.Instance.gamma.ToString("0.000");
                break;
            case OptionsActions.HEADBOBBING:
                pageText += "    " + Settings.Instance.headbobbing.ToString("0.00");
                break;
            case OptionsActions.CONTROLLER_UI:
                pageText += "    " + LC._i.getString(Settings.Instance.useControllerButtons.ToString());
                break;
            case OptionsActions.CONTROLLER_TYPE:
                pageText += "    " + LC._i.getString(Settings.Instance.currentControllerTips.ToString());
                break;
            case OptionsActions.INVERT_CONTROLLER_Y:
                pageText += "    " + LC._i.getString(Settings.Instance.invertControllerY.ToString());
                break;
            case OptionsActions.ENABLE_SHADOWS:
                pageText += "    " + LC._i.getString(Settings.Instance.enableShadows.ToString());
                break;
            case OptionsActions.ADVANCED_ANIMATIONS:
                pageText += "    " + LC._i.getString(Settings.Instance.enableAdvanceAnimations.ToString());
                break;
            case OptionsActions.DISABLE_NOISE:
                pageText += "    " + LC._i.getString(Settings.Instance.disableNoise.ToString());
                break;
            case OptionsActions.CENTERDOT:
                pageText += "    " + LC._i.getString(Settings.Instance.forceCenterDot.ToString());
                break;
            case OptionsActions.DIALOG_SLOWDOWN:
                pageText += "    " + LC._i.getString(Settings.Instance.dialog_slowdown.ToString());
                break;
            case OptionsActions.DISABLEFX:
                pageText += "    " + LC._i.getString(Settings.Instance.disableFX.ToString());
                break;
            case OptionsActions.FOV:
                pageText += "    " + Settings.Instance.fov;
                break;
            case OptionsActions.CREATURE_POPULATION:
                pageText += "    " + Settings.Instance.creatureModifier.ToString("0.00");
                break;
            case OptionsActions.OBJECTVIEWMODIFIER:
                pageText += "    " + Settings.Instance.objectViewModifier.ToString("0.00");
                break;
            case OptionsActions.MOUSEX:
                pageText += "    " + Settings.Instance.mouseSensitivity.x.ToString("0.00");
                break;
            case OptionsActions.MOUSEY:
                pageText += "    " + Settings.Instance.mouseSensitivity.y.ToString("0.00");
                break;
            case OptionsActions.VIRTUAL_MOUSE:
                pageText += "    " + Settings.Instance.virtualMouse.ToString("0.00");
                break;
            case OptionsActions.CONTROLLER_X:
                pageText += "    " + Settings.Instance.controllerSensitivity.x.ToString("0.00");
                break;
            case OptionsActions.CONTROLLER_Y:
                pageText += "    " + Settings.Instance.controllerSensitivity.y.ToString("0.00");
                break;
            case OptionsActions.DEADZONE_X:
                pageText += "    " + Settings.Instance.controllerDeadzone.x.ToString("0.00");
                break;
            case OptionsActions.DEADZONE_Y:
                pageText += "    " + Settings.Instance.controllerDeadzone.y.ToString("0.00");
                break;
            case OptionsActions.GRASS_DISTANCE:
                pageText += "    " + Settings.Instance.grassDistance.ToString();
                break;
            case OptionsActions.LOW_GRASS:
                pageText += "    " + LC._i.getString(Settings.Instance.useLowGrass.ToString());
                break;
            case OptionsActions.VOL_MASTER:
                pageText += "    " + Settings.Instance.vol_master.ToString("0.00");
                break;
            case OptionsActions.VOL_BGM:
                pageText += "    " + Settings.Instance.vol_bgm.ToString("0.00");
                break;
            case OptionsActions.VOL_SFX:
                pageText += "    " + Settings.Instance.vol_sfx.ToString("0.00");
                break;
            case OptionsActions.LANGUAGE:
                pageText += "    " + LC._i.getString(Settings.Instance.language);
                break;
            case OptionsActions.AGRESSIVE_CREATURES:
                pageText += "    " + LC._i.getString(Settings.Instance.agressive_creatures.ToString());
                break;
        }
        return pageText;
    }
    public void ChangeValues(float _amount, OptionsValues currAction)
    {
        switch (currAction.action)
        {
            case OptionsActions.DRAW_DISTANCE:
                spawnRangeModifier += _amount * 0.25f;
                break;
            case OptionsActions.PIXELATEAMOUNT:
                PixelateDownsamples += Mathf.RoundToInt(_amount);
                break;
            case OptionsActions.VERTICAL_LINES_AMOUNT:
                VERTICAL_LINES_AMOUNT += Mathf.RoundToInt(_amount * 10);
                break;
            case OptionsActions.RENDER_SCALE:
                renderScale += _amount * 0.025f;
                break;
            case OptionsActions.GAMMA:
                gamma += _amount * 0.005f;
                break;
            case OptionsActions.HEADBOBBING:
                headbobbing += _amount * 0.1f;
                break;
            case OptionsActions.CREATURE_POPULATION:
                creatureModifier += _amount * 0.05f;
                break;
            case OptionsActions.OBJECTVIEWMODIFIER:
                objectViewModifier += _amount * 0.05f;
                break;
            case OptionsActions.MOUSEX:
                mouseSensitivity.x += _amount * 0.1f;
                break;
            case OptionsActions.MOUSEY:
                mouseSensitivity.y += _amount * 0.1f;
                break;
            case OptionsActions.VIRTUAL_MOUSE:
                virtualMouse += _amount * 0.1f;
                break;
            case OptionsActions.CONTROLLER_X:
                controllerSensitivity.x += _amount * 0.1f;
                break;
            case OptionsActions.CONTROLLER_Y:
                controllerSensitivity.y += _amount * 0.1f;
                break;
            case OptionsActions.DEADZONE_X:
                controllerDeadzone.x += _amount * 0.01f;
                break;
            case OptionsActions.DEADZONE_Y:
                controllerDeadzone.y += _amount * 0.01f;
                break;
            case OptionsActions.FOV:
                fov += _amount * 1f;
                break;
            case OptionsActions.GRASS_DISTANCE:
                grassDistance += Mathf.RoundToInt(_amount * 10);
                break;
            case OptionsActions.LOW_GRASS:
                useLowGrass = !useLowGrass;
                break;
            case OptionsActions.VOL_MASTER:
                vol_master += _amount * 0.05f;
                SoundManager.Instance.UpdateAmbientVolume();
                SoundManager.Instance.UpdateOSTVolume();
                break;
            case OptionsActions.VOL_BGM:
                vol_bgm += _amount * 0.05f;
                SoundManager.Instance.UpdateOSTVolume();
                break;
            case OptionsActions.VOL_SFX:
                vol_sfx += _amount * 0.05f;
                SoundManager.Instance.UpdateAmbientVolume();
                break;
            case OptionsActions.VSYNC:
                vsync = !vsync;
                break;
            case OptionsActions.ENABLE_SHADOWS:
                enableShadows = !enableShadows;
                break;
            case OptionsActions.CONTROLLER_UI:
                useControllerButtons = !useControllerButtons;
                break;
            case OptionsActions.CONTROLLER_TYPE:
                currentControllerTips += Mathf.RoundToInt(_amount);
                if ((int)currentControllerTips >= System.Enum.GetValues(typeof(ControllerTypes)).Length) currentControllerTips = ControllerTypes.AUTO;
                if ((int)currentControllerTips < 0) currentControllerTips = ControllerTypes.PS;
                break;
            case OptionsActions.INVERT_CONTROLLER_Y:
                invertControllerY = !invertControllerY;
                break;
            case OptionsActions.ADVANCED_ANIMATIONS:
                enableAdvanceAnimations = !enableAdvanceAnimations;
                break;
            case OptionsActions.DISABLE_NOISE:
                disableNoise = !disableNoise;
                break;
            case OptionsActions.RESOLUTION:
                currentResolutionId += (int)(Mathf.Sign(_amount) * 1);
                currentResolutionId = Mathf.Clamp(currentResolutionId, -1, resolutions.Length - 1); //-1 is AUTO resolution
                CancelInvoke();
                Invoke(nameof(UpdateResolution), 1f);
                break;
            case OptionsActions.REFRESHRATE:
                currentRefreshRateId += (int)(Mathf.Sign(_amount) * 1);
                currentRefreshRateId = Mathf.Clamp(currentRefreshRateId, 0, refreshRates.Length - 1);
                Invoke(nameof(UpdateResolution), 0.5f);
                break;
            case OptionsActions.FULLSCREEN:
                fullscreenModeId += (int)(Mathf.Sign(_amount) * 1);
                fullscreenModeId = Mathf.Clamp(fullscreenModeId, 0, FullScreenMode.GetNames(typeof(FullScreenMode)).Length - 1);
                UpdateResolution();
                break;
            case OptionsActions.CENTERDOT:
                Settings.Instance.forceCenterDot = !Settings.Instance.forceCenterDot;
                break;
            case OptionsActions.DIALOG_SLOWDOWN:
                Settings.Instance.dialog_slowdown = !Settings.Instance.dialog_slowdown;
                break;
            case OptionsActions.DISABLEFX:
                Settings.Instance.disableFX = !Settings.Instance.disableFX;
                break;
                
            case OptionsActions.LANGUAGE:
                LC._i.ChangeLanguage();
                Settings.Instance.language = LC._i.langService.gameLang.ToString();
                Settings.Instance.SaveSettings();
                break;
            case OptionsActions.AGRESSIVE_CREATURES:
                agressive_creatures = !agressive_creatures;
                SaveSettings();
                break;
        }
        ClampValues(currAction.action);
        SaveSettings();
    }

    public void ClampAllValues()
    {
        foreach (OptionsActions option in System.Enum.GetValues(typeof(OptionsActions)))
        {
            ClampValues(option);
        }
    }

    public void ClampValues(OptionsActions action)
    {
        switch (action)
        {
            case OptionsActions.FOV:
                fov = Mathf.Clamp(fov, 40, 120);
                SaveSettings();
                break;
            case OptionsActions.DRAW_DISTANCE:
                spawnRangeModifier = Mathf.Clamp(spawnRangeModifier, 0.25f, 2f);
                SaveSettings();
                break;
                
            case OptionsActions.PIXELATEAMOUNT:
                PixelateDownsamples = (int)Mathf.Clamp(PixelateDownsamples, 0, 16f);
                SaveSettings();
                break;
            case OptionsActions.VERTICAL_LINES_AMOUNT:
                VERTICAL_LINES_AMOUNT = (int)Mathf.Clamp(VERTICAL_LINES_AMOUNT, 40, Screen.currentResolution.height);
                renderScale = (float)((float)VERTICAL_LINES_AMOUNT / (float)Screen.currentResolution.height);
                SaveSettings();
                break;
            case OptionsActions.RENDER_SCALE:
                renderScale = Mathf.Clamp(renderScale, 0.0025f, 2.00f);
                break;
            case OptionsActions.GAMMA:
                gamma = Mathf.Clamp(gamma, -1f, 1f);
                break;
            case OptionsActions.HEADBOBBING:
                headbobbing = Mathf.Clamp(headbobbing, 0f, 1.25f);
                break;
            case OptionsActions.OBJECTVIEWMODIFIER:
                objectViewModifier = Mathf.Clamp(objectViewModifier, 0.5f, 1.5f);
                SaveSettings();
                break;
            case OptionsActions.CREATURE_POPULATION:
                creatureModifier = Mathf.Clamp(creatureModifier, 0.25f, 2.00f);
                SaveSettings();
                break;
            case OptionsActions.MOUSEX:
                mouseSensitivity.x = Mathf.Clamp(mouseSensitivity.x, 0.1f, 3.0f);
                break;
            case OptionsActions.MOUSEY:
                mouseSensitivity.y = Mathf.Clamp(mouseSensitivity.y, 0.1f, 3.0f);
                break;
            case OptionsActions.VIRTUAL_MOUSE:
                virtualMouse = Mathf.Clamp(virtualMouse, 0.01f, 3.0f);
                break;
            case OptionsActions.CONTROLLER_X:
                controllerSensitivity.x = Mathf.Clamp(controllerSensitivity.x, 0.1f, 3.0f);
                break;
            case OptionsActions.CONTROLLER_Y:
                controllerSensitivity.y = Mathf.Clamp(controllerSensitivity.y, 0.1f, 3.0f);
                break;
            case OptionsActions.DEADZONE_X:
                controllerDeadzone.x = Mathf.Clamp(controllerDeadzone.x, 0.00f, 0.9f);
                break;
            case OptionsActions.DEADZONE_Y:
                controllerDeadzone.y = Mathf.Clamp(controllerDeadzone.y, 0.00f, 0.9f);
                break;
            case OptionsActions.GRASS_DISTANCE:
                grassDistance = Mathf.RoundToInt(Mathf.Clamp(grassDistance, 0, 1000));
                break;
            case OptionsActions.VOL_MASTER:
                vol_master = Mathf.Clamp(vol_master, 0, 1);
                break;
            case OptionsActions.VOL_BGM:
                vol_bgm = Mathf.Clamp(vol_bgm, 0, 1);
                break;
            case OptionsActions.VOL_SFX:
                vol_sfx = Mathf.Clamp(vol_sfx, 0, 1);
                break;
        }


        float gammaValue = Settings.Instance.gamma - 0.05f;
        //Shader.SetGlobalVector("_BrightnessOffset", new Vector4(gammaValue, gammaValue, gammaValue, 0f));

        SaveSettings();
    }



}
