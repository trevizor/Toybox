using System.Collections;
using System.Collections.Generic;
using Rewired;
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Steamworks;

public class SaveManager : MonoBehaviour
{
    static SaveManager mInstance;

    public int currentProfileId = 0;
    public List<string> temporary_tags = new List<string>();
    public string currentMissionTag = "";
    public PlayerProgress currentPlayerProgress;
    public GeneralData generalData;
    private string profileDataPath;
    public bool tempDisableSave = false;
    public bool disableSavePosition = false;
    private double lastLoadedTime;
    private bool hasInit = false;

    public static SaveManager Instance
    {
        get
        {
            if (mInstance == null)
            {
                SaveManager instance = FindObjectOfType<SaveManager>();
                GameObject go = null;
                if (instance) go = instance.gameObject;
                if (!go)
                {
                    go = new GameObject("SaveManager Instance");
                    mInstance = go.AddComponent<SaveManager>();
                } else
                {
                    go.name = "SaveManager Instance";
                    mInstance = instance;
                }
                mInstance.Awake();
            }
            return mInstance;
        }
    }

    public void Awake()
    {
        if (hasInit) return;
        if(SaveManager.Instance != null){
            if(SaveManager.Instance != this){
                Destroy(this.gameObject);
                return;
            }
        }
        mInstance.profileDataPath = mInstance.GenerateDataPath();
        mInstance.GetGeneralData();
        mInstance.currentProfileId = mInstance.generalData.lastProfileId;
        mInstance.currentPlayerProgress = mInstance.GetPlayerProgress();
        hasInit = true;
        DontDestroyOnLoad(this);
    }

    public uint SteamUserId;
    public string GenerateDataPath()
    {
        uint tempSteamUserId = 42;
        try
        {
            SteamUserId = SteamClient.SteamId.AccountId;
        }
        catch
        {
            //Debug.Log("no steam id");
            SteamUserId = tempSteamUserId;
        }

        string dirPath = Application.persistentDataPath + "/" + SteamUserId;
        if (!System.IO.Directory.Exists(dirPath))
        {
            System.IO.Directory.CreateDirectory(dirPath);
        }

        dirPath += "/" + currentProfileId;
        if (!System.IO.Directory.Exists(dirPath))
        {
            System.IO.Directory.CreateDirectory(dirPath);
        }
        dirPath = dirPath + "/planets";
        if (!System.IO.Directory.Exists(dirPath))
        {
            System.IO.Directory.CreateDirectory(dirPath);
        }
        profileDataPath = Application.persistentDataPath + "/" + SteamUserId;
        return profileDataPath;
    }

    public void AddUnfinishedProjectToQueue(string _name)
    {
        if (currentPlayerProgress == null) return;
        _name = _name.ToUpper();
        if (currentPlayerProgress.pending_science_projects.IndexOf(_name) == -1)
        {
            currentPlayerProgress.pending_science_projects.Add(_name);
            currentPlayerProgress.pending_science_projects = currentPlayerProgress.pending_science_projects.Distinct().ToList();
            SavePlayerProgress(currentPlayerProgress.isOnPlanet);
        }
    }
    
    public void SaveKnownBuilding(string _name)
    {
        _name = _name.ToUpper();
        if(currentPlayerProgress.known_buildings.IndexOf(_name) == -1)
        {
            currentPlayerProgress.known_buildings.Add(_name);
        }
    }

    public void CompleteScienceProject(string _name)
    {
        if (currentPlayerProgress == null) return;
        _name = _name.ToUpper();
        currentPlayerProgress.pending_science_projects.Remove(_name);
        SavePlayerProgress(currentPlayerProgress.isOnPlanet);
    }

    public void GenerateBotanicPassword()
    {
        currentPlayerProgress.botanicLabPassword = GenerateFourDigitPassword();
        SavePlayerProgress();
    }

    public int GenerateFourDigitPassword()
    {
        return UnityEngine.Random.Range(999, 9999);
    }

    public int[] CurrentProfileIds()
    {
        List<int> profiles = new List<int>();
        string[] dirs = SaveManager.Instance.GetProfileDirs();
        foreach (string profileFullPath in dirs)
        {
            string[] folderName = profileFullPath.Split("/");
            int id;
            try {
                id = int.Parse(folderName[folderName.Length - 1]);
                if (HasPlayerData(id)) profiles.Add(id);
            } catch (Exception e) {
                Debug.Log("invalid folder name on save dir: " + profileFullPath + " -> " + folderName[folderName.Length - 1]);
            }
        }
        return profiles.ToArray();
    }

    public bool HasPlayerData(int _id)
    {
        string dirPath = profileDataPath + "/" + _id;
        if (!System.IO.Directory.Exists(dirPath))
        {
            System.IO.Directory.CreateDirectory(dirPath);
        }
        string filepath = dirPath + "/player.json";
        if (System.IO.File.Exists(filepath))
        {
            return true;
        }
        return false;
    }

    public string[] GetProfileDirs()
    {
        uint tempSteamUserId = 42;
        try
        {
            SteamUserId = SteamClient.SteamId.AccountId;
        }
        catch
        {
            //Debug.Log("no steam id");
            SteamUserId = tempSteamUserId;
        }

        string dirPath = Application.persistentDataPath + "/" + SteamUserId +"/";
        if (!System.IO.Directory.Exists(dirPath))
        {
            System.IO.Directory.CreateDirectory(dirPath);
        }
        string[] dir = System.IO.Directory.GetDirectories(dirPath);
        Debug.Log("save directies:");
        Debug.Log(dir);
        return dir;
    }

    public void DeletePofileData(int _id, bool ignoreSteam = false)
    {
        if (_id == currentProfileId) currentProfileId = 0;
        DeletePlanetData(_id);
        string path = Application.persistentDataPath + "/" + SteamUserId + "/" + _id + "/";
        if (System.IO.Directory.Exists(path))
        {
            System.IO.Directory.Delete(path, true);
            try
            {
                SteamRemoteStorage.FileForget(path);
            }
            catch (SystemException error)
            {
                Debug.Log(error);
            }
            
        }
    }

    public void DeletePlanetData(int _id)
    {
        string path = Application.persistentDataPath + "/" + SteamUserId + "/" + _id + "/planets";
        if (System.IO.Directory.Exists(path)) { 
            System.IO.Directory.Delete(path, true);
            //SteamRemoteStorage.FileForget(path);
        }
        System.IO.Directory.CreateDirectory(path);
    }

    public void CreateProfileData(int _value)
    {
        currentProfileId = _value;
        currentPlayerProgress = CreateNewPlayerData();
        SavePlayerProgress(false);
    }

    public void ChangeProfile(int _value)
    {
        currentProfileId = _value;
        currentPlayerProgress = GetPlayerProgress(currentProfileId);
        Debug.Log("Profile: " + currentProfileId);
        generalData.lastProfileId = currentProfileId;
        currentPlayerProgress = SanitizePlayerProgress(currentPlayerProgress);
        SaveGeneralData();
    }

    public bool HasSavedOnPlanet()
    {
        return currentPlayerProgress.partialRun;
    }

    public void SaveSelectedPlanet(int tier_id, int planet_id)
    {
        currentPlayerProgress.lastInteractedTierId = tier_id;
        currentPlayerProgress.lastInteractedPlanetId = planet_id;
    }

    public GeneralData GetGeneralData()
    {
        generalData = new GeneralData();
        
        string dirPath = profileDataPath + "/";
        string filepath = dirPath + "general.json";
        string fileContents;
        string jsonData = JsonUtility.ToJson(generalData).Replace("\"\",", "");

        try
        {
            fileContents = System.IO.File.ReadAllText(filepath);
            if (fileContents != null && fileContents != "")
            {
                generalData = JsonUtility.FromJson<GeneralData>(fileContents);
            }
        }
        catch (Exception e)
        {
            Debug.Log("There's no save for this user: " + e);
            generalData.lastProfileId = 0;
            System.IO.File.WriteAllText(filepath, jsonData);
            
            //byte[] byteData = System.Text.Encoding.UTF8.GetBytes(jsonData);
            //SteamRemoteStorage.FileWrite(filepath, byteData);
            Debug.Log("saved general data: " + filepath);
        }

        /*if (!Settings.Instance.CheckMinimumRunVersion(playerData.lastSettingsVersion))
        {
            Settings.Instance.SetupDefaultValues();
            Settings.Instance.SaveSettings();
        }*/
        currentProfileId = generalData.lastProfileId;
        return generalData;
    }

    public GeneralData SaveGeneralData()
    {
        if (tempDisableSave) return generalData;
        generalData.lastProfileId = currentProfileId;
        string dirPath = profileDataPath + "/";
        string filepath = dirPath + "general.json";
        string jsonData = JsonUtility.ToJson(generalData);
        if (!System.IO.Directory.Exists(dirPath))
        {
            System.IO.Directory.CreateDirectory(dirPath);
        }
        System.IO.File.WriteAllText(filepath, jsonData);
        //Debug.Log("saved: " + filepath);
        return generalData;
    }

    public void CreateQuickPlayData()
    {
        currentPlayerProgress = CreateNewPlayerData();
        currentPlayerProgress.quickplay = true;
    }

    public PlayerProgress CreateNewPlayerData()
    {
        PlayerProgress newPlayerProgress = new PlayerProgress();
        newPlayerProgress.isDemo = GameManager.Instance.isDemo;
        newPlayerProgress.currentResources = new int[System.Enum.GetValues(typeof(ResourceType)).Length];
        newPlayerProgress.savedResources = new int[System.Enum.GetValues(typeof(ResourceType)).Length];
        newPlayerProgress.collectables = new int[System.Enum.GetValues(typeof(Collectables)).Length];
        newPlayerProgress.currentData = 0;
        newPlayerProgress.visited_seeds = new List<string>();
        newPlayerProgress.partialRun = false;
        for (int i = 0; i < newPlayerProgress.currentResources.Length; i++)
        {
            newPlayerProgress.currentResources[i] = 0;
            newPlayerProgress.savedResources[i] = 0;
        }
        for (int i = 0; i < newPlayerProgress.collectables.Length; i++)
        {
            newPlayerProgress.collectables[i] = 0;
        }
        return newPlayerProgress;
    }

    public PlayerProgress GetPlayerProgress(int targetProfile = 0)
    {
        PlayerProgress targetPlayerProgress = CreateNewPlayerData();
        if (targetProfile <= 0) targetProfile = currentProfileId;
        Debug.Log("target profile for loading:" + targetProfile);
        GenerateDataPath();
        lastLoadedTime = Globals.Instance.GetUTCMiliseconds();
        string dirPath = profileDataPath + "";
        string filepath = dirPath + "/" + targetProfile + "/player.json";
        string fileContents;
        try
        {
            fileContents = System.IO.File.ReadAllText(filepath);
            if (fileContents != null)
            {
                targetPlayerProgress = JsonUtility.FromJson<PlayerProgress>(fileContents);
            }
        }
        catch (Exception e)
        {
            Debug.Log("There's no save for this player: " + targetProfile + e);
            currentPlayerProgress = CreateNewPlayerData();
            return currentPlayerProgress;
            //SavePlayerProgress();
        }
        targetPlayerProgress = SanitizePlayerProgress(targetPlayerProgress);
        if (targetPlayerProgress.isOnPlanet && targetPlayerProgress.currentPlanetSeed != 0) GameManager.Instance.currentSeed = targetPlayerProgress.currentPlanetSeed;
        return targetPlayerProgress;
    }

    public PlayerProgress SanitizePlayerProgress(PlayerProgress _playerProgress)
    {
        PlayerProgress newPlayerProgress = _playerProgress;
        try
        {
            if (newPlayerProgress.currentPlaytime < 0) newPlayerProgress.currentPlaytime = 0;
            List<int> newArray = newPlayerProgress.currentResources.ToList<int>();
            while (newArray.Count < System.Enum.GetValues(typeof(ResourceType)).Length)
            {
                newArray.Add(0);
            }
            newPlayerProgress.currentResources = newArray.ToArray<int>();
            newArray = newPlayerProgress.savedResources.ToList<int>();
            while (newArray.Count < System.Enum.GetValues(typeof(ResourceType)).Length)
            {
                newArray.Add(0);
            }
            newPlayerProgress.savedResources = newArray.ToArray<int>();
            newArray = newPlayerProgress.collectables.ToList<int>();
            while (newArray.Count < System.Enum.GetValues(typeof(Collectables)).Length)
            {
                newArray.Add(0);
            }
            newPlayerProgress.collectables = newArray.ToArray();
            newPlayerProgress.botanicDiscoveredIds = newPlayerProgress.botanicDiscoveredIds.Distinct().ToList();
            newPlayerProgress.colony_name = newPlayerProgress.colony_name.ToUpper();
            if (newPlayerProgress.lastCalcInteraction <= 0) newPlayerProgress.lastCalcInteraction = Globals.Instance.GetUTCSeconds();
            if (newPlayerProgress.tags.IndexOf("post_revelations_1".ToUpper()) != -1)
            {
                newPlayerProgress.tags.Remove("post_revelations_1".ToUpper());
                newPlayerProgress.tags.Add("post_revelations_01".ToUpper());
            }
            if (newPlayerProgress.visited_seeds != null)
            {
                for (int i = 0; i < newPlayerProgress.visited_seeds.Count; i++)
                {
                    newPlayerProgress.visited_seeds[i] = newPlayerProgress.visited_seeds[i].ToUpper().Replace("TIER_", "TIER");
                }
                newPlayerProgress.visited_seeds = newPlayerProgress.visited_seeds.Distinct().ToList();
            }
            if (newPlayerProgress.dialog_queue != null)
            {
                while (newPlayerProgress.dialog_queue.IndexOf("") != -1)
                {
                    newPlayerProgress.dialog_queue.Remove("");
                }
                while (newPlayerProgress.dialog_queue.IndexOf(" ") != -1)
                {
                    newPlayerProgress.dialog_queue.Remove(" ");
                }
                newPlayerProgress.dialog_queue = newPlayerProgress.dialog_queue.Distinct().ToList();
            }
            if (newPlayerProgress.unlocked_tiers.Count > 0)
            {
                for (int i = 0; i < newPlayerProgress.unlocked_tiers.Count; i++)
                {
                    newPlayerProgress.unlocked_tiers[i] = newPlayerProgress.unlocked_tiers[i].ToUpper();
                }
            }
        } catch (SystemException er)
        {
            Debug.Log("there was an error: " + er);
        }
        
        return newPlayerProgress;
    }
    public void SaveInteraction(string _name)
    {
        if (currentPlayerProgress.interactedObjects.IndexOf(_name) == -1) currentPlayerProgress.interactedObjects.Add(_name);
        return;
    }
    public bool HasInteracted(string _name)
    {
        return currentPlayerProgress.interactedObjects.IndexOf(_name) != -1;
    }

    public void ResetLastLoadedTime ()
    {
        double currentTime = Globals.Instance.GetUTCMiliseconds();
        lastLoadedTime = currentTime;
    }
    public void UpdateCurrentPlaytime()
    {
        if (currentPlayerProgress == null) return;
        double currentTime = Globals.Instance.GetUTCMiliseconds();
        currentPlayerProgress.lastSavedDate = currentTime;
        currentPlayerProgress.currentPlaytime += currentTime - lastLoadedTime;
        lastLoadedTime = currentTime;
    }

    public void SavePlayerProgress(bool keepPlanetData = false)
    {
        if (tempDisableSave) return;
        if (currentPlayerProgress.pastDialogs.Count == 0) return;
        UpdateCurrentPlaytime();
        if(currentPlayerProgress.currentPlaytime < 0) currentPlayerProgress.currentPlaytime = 0;
        currentPlayerProgress.lastPlanetName = LC._i.getString("ship_lobby");
        currentPlayerProgress.sceneName = "ship_lobby";
        currentPlayerProgress.isOnPlanet = false;
        currentPlayerProgress.partialRun = false;
        currentPlayerProgress.lastPlayerPosition = Vector3.zero;
        currentPlayerProgress.lastPlayerXRotation = 0f;
        currentPlayerProgress.currentResources = new int[System.Enum.GetValues(typeof(ResourceType)).Length];
        currentPlayerProgress.currentData = 0;
        currentPlayerProgress.currentHealth = 100;
        for (int i = 0; i < currentPlayerProgress.currentResources.Length; i++)
        {
            currentPlayerProgress.currentResources[i] = 0;
        }

        currentPlayerProgress.isDemo = GameManager.Instance.isDemo;
        string jsonData = JsonUtility.ToJson(currentPlayerProgress);
        string dirPath = profileDataPath + "/" + currentProfileId;
        if (!System.IO.Directory.Exists(dirPath))
        {
            System.IO.Directory.CreateDirectory(dirPath);
        }
        string filepath = dirPath + "/player.json";
        System.IO.File.WriteAllText(filepath, jsonData);
        //byte[] byteData = System.Text.Encoding.UTF8.GetBytes(jsonData);
        //SteamRemoteStorage.FileWrite(filepath, byteData);
        //Debug.Log("saved: " + filepath);
        generalData.lastProfileId = currentProfileId;
        SaveGeneralData();
    }

    public void FinishPlanetProgress(int seed)
    {
        SavePlayerProgress(false);
    }

    public int GetSelectedTier()
    {
        return currentPlayerProgress.lastInteractedTierId;
    }
    public int GetSelectedPlanet()
    {
        return currentPlayerProgress.lastInteractedPlanetId;
    }

    public void ReceiveCredits(int _amount)
    {
        currentPlayerProgress.credits += _amount;
        SavePlayerProgress(currentPlayerProgress.isOnPlanet);
    }

    public void ReceiveCollectable(Collectables _reward, int _amount = 1)
    {
        if ((int)_reward > currentPlayerProgress.collectables.Length) currentPlayerProgress = SanitizePlayerProgress(currentPlayerProgress);
        currentPlayerProgress.collectables[(int)_reward] += _amount;
        SavePlayerProgress(currentPlayerProgress.isOnPlanet);
    }

    public void SpendCredits(int _amount)
    {
        currentPlayerProgress.credits = Mathf.Max(0, currentPlayerProgress.credits - _amount);
        SavePlayerProgress(currentPlayerProgress.isOnPlanet);
    }

    
    public void SetInt(string _name, int _value)
    {
        PlayerPrefs.SetInt(_name, _value);
    }

    public int GetInt(string _name)
    {
        return PlayerPrefs.GetInt(_name);
    }

    public void SetFloat(string _name, float _value)
    {
        PlayerPrefs.SetFloat(_name, _value);
    }

    public float GetFloat(string _name)
    {
        return PlayerPrefs.GetFloat(_name);
    }

    public void SetString(string _name, string _value)
    {
        PlayerPrefs.SetString(_name, _value);
    }

    public string GetString(string _name)
    {
        return PlayerPrefs.GetString(_name);
    }

    public void SetResourceAmount(ResourceType _resource, int _amount)
    {
        currentPlayerProgress.savedResources[(int)_resource] = _amount;
        SavePlayerProgress(currentPlayerProgress.isOnPlanet);
    }

    public void CollectResource(ResourceType _resource, int _amount)
    {
        int storedAmount = currentPlayerProgress.savedResources[(int)_resource];
        if (storedAmount < 0) storedAmount = 0;
        int currentAmount = storedAmount + _amount;
        currentPlayerProgress.savedResources[(int)_resource] = currentAmount;
        //SavePlayerProgress(currentPlayerProgress.isOnPlanet);
    }

    public void UseResource(ResourceType _resource, int _amount)
    {
        int currentAmount = currentPlayerProgress.savedResources[(int)_resource] - _amount;
        if (currentAmount <= 0) currentAmount = 0;
        currentPlayerProgress.savedResources[(int)_resource] = currentAmount;
        SavePlayerProgress(currentPlayerProgress.isOnPlanet);
    }

    public int GetResource(ResourceType _resource)
    {
        if (currentPlayerProgress == null) return 0;
        return currentPlayerProgress.savedResources[(int)_resource];
    }

    public void UnlockTier(string _tierName)
    {
        _tierName = _tierName.ToUpper();
        if (currentPlayerProgress.unlocked_tiers.IndexOf(_tierName) == -1)
        {
            currentPlayerProgress.unlocked_tiers.Add(_tierName);
        }
    }

    public bool HasUnlockedTier(string _tierName)
    {
        _tierName = _tierName.ToUpper();
        return currentPlayerProgress.unlocked_tiers.IndexOf(_tierName) != -1;
    }

    public void CompleteObjective(ObjectiveList objective, bool silent = false)
    {
        SaveTag(objective.ToString());
    }

    public bool hasTag(string _tag)
    {
        _tag = _tag.ToUpper();
        if (temporary_tags.IndexOf(_tag) != -1) return true;
        if (currentPlayerProgress == null) return false;
        if (currentPlayerProgress.tags.IndexOf(_tag) == -1)
            return false;
        return true;
    }

    public void ClearTemporaryTags()
    {
        //Debug.Log("clearing temp tags");
        temporary_tags = new List<string>();
    }
    public void SetTemporaryTag(string _tag)
    {
        _tag = _tag.ToUpper();
        if (temporary_tags.IndexOf(_tag) == -1)
        {
            temporary_tags.Add(_tag);
        }
    }

    public void SetMissionTag(string _tag)
    {
        currentMissionTag = _tag.ToUpper();
    }

    public void SaveTag(string tag)
    {
        if (tag == "" || tag == " ") return;
        if (SaveManager.Instance.hasTag("QUICKPLAY")) return;
        if (currentPlayerProgress == null) return;
        tag = tag.ToUpper();
        if (currentPlayerProgress.tags.IndexOf(tag) == -1)
        {
            currentPlayerProgress.tags.Add(tag);
            SavePlayerProgress(currentPlayerProgress.isOnPlanet);
        }
    }

    public void RemoveTag(string tag)
    {
        tag = tag.ToUpper();
        if (currentPlayerProgress != null)
        {
            currentPlayerProgress.tags.Remove(tag);
            SavePlayerProgress(currentPlayerProgress.isOnPlanet);
        }
    }

    public void RemovePastDialog(string tag)
    {
        tag = tag.ToUpper();
        if (currentPlayerProgress != null)
        {
            currentPlayerProgress.pastDialogs.Remove(tag);
            SavePlayerProgress(currentPlayerProgress.isOnPlanet);
        }
    }

    public void SavePastDialog(string dialog)
    {
        if (SaveManager.Instance.hasTag("QUICKPLAY")) return;
        dialog = dialog.ToUpper();
        if (currentPlayerProgress.pastDialogs.IndexOf(dialog) == -1)
        {
            currentPlayerProgress.pastDialogs.Add(dialog);
            currentPlayerProgress.pastDialogs.Distinct<string>();
            SavePlayerProgress(currentPlayerProgress.isOnPlanet);
        }
    }

    public string[] getPastDialogs()
    {
        return new string[0];
    }

    public bool HasPastDialog(string dialog)
    {
        dialog = dialog.Replace(" ", "");
        dialog = dialog.ToUpper();
        if (currentPlayerProgress.pastDialogs.IndexOf(dialog) == -1)
            return false;
        return true;
    }

    public void AddDialogQueue(string dialog)
    {
        dialog = dialog.Replace(" ", "");
        if (currentPlayerProgress.dialog_queue.IndexOf(dialog) == -1)
        {
            currentPlayerProgress.dialog_queue.Add(dialog);
        }
    }

    public void RemoveDialogQueueEntry(string dialog)
    {
        if (currentPlayerProgress.dialog_queue.IndexOf(dialog) != -1)
        {
            currentPlayerProgress.dialog_queue.Remove(dialog);
        }
    }


}
