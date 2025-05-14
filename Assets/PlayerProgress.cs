using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[System.Serializable]
public class PlayerProgress
{
    public string profileName;
    public string lastPlanetName;
    public List<string> pastDialogs = new List<string>();
    public List<string> tags = new List<string>();
    public List<string> dialog_queue = new List<string>();
    public List<string> science_projects = new List<string>();
    public List<string> pending_science_projects = new List<string>();
    public List<string> unlocked_tiers = new List<string>();
    public List<string> visited_seeds = new List<string>();
    public List<string> known_buildings = new List<string>();
    
    public List<KeycardColor> permanent_keys = new List<KeycardColor>();
    public List<string> interactedObjects = new List<string>();
    public double currentPlaytime = 0;
    public double lastSavedDate = 0;
    public int currentPlayTimeSeconds = 0;
    public int[] collectables;
    public List<string> core_chips = new List<string>();
    public int credits = 0;
    //will be used in the future, MAYBE
    public string colony_name = "LUNOV";
    public int tutorialPlanetSeed;
    public int botanicLabPassword;
    public List<int> botanicDiscoveredIds = new List<int>();
    //These are planet and partial run related
    public bool quickplay = false;
    public int lastInteractedTierId = 0;
    public int lastInteractedPlanetId = 0;
    public int currentPlanetSeed;
    public bool isOnPlanet = false;
    public bool partialRun = false; //this can be saved somewhere else
    public string sceneName; //this can also be saved somewhere else
    public Vector3 lastPlayerPosition;
    public Vector3 lastHoverbikePosition;
    public float lastPlayerXRotation;
    public Vector3 lastSunRotation;
    public Vector3 lastPlanetsRotation;
    public int[] savedResources;
    public int[] currentResources;
    public int[] droppedResources;
    public float currentData;
    public float currentHealth;
    //botanic lab upgrades
    public double lastCalcInteraction = 0;
    public int maxGainsUpgrades = 0;
    public int gainsRateUpgrades = 0;
    public int maxHealthUpgrades = 0;
    public bool isDemo = false;
}
