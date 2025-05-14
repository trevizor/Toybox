using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;
using Pathfinding;
using Rewired;
using UnityEngine;

public class PlayerManager : MonoBehaviour
{
    public Camera playerCamera;
    public FirstPersonCamera FPSController;
    public GameObject pBody;
    public Rigidbody pRigidBody;
    public PlayerMovement pMovement;
    public FootCollisionCheck footCollision;
    public Health health;
    public Transform holdPosition;
    public bool isOnVehicle = false;
    public bool isInteracting = false;
    public bool wasInteracting = false;
    [HideInInspector]
    public Player control;
    public GameObject[] creatureRespawnNodes;
    public bool isOnPlanet = false;

    public List<GameObject> holdingObjects;
    public GameObject currentHoldObject = null;
    public int numHoldingObjects = 0;
    private List<Collider> colliders;
    public bool initialized = false;
    public bool isUnderwater = false;
    [HideInInspector]
    public List<GameObject> equipSlotBar = new List<GameObject>();
    public GameObject slot1;
    public GameObject slot2;
    public GameObject slot3;
    public GameObject slot4;
    public GameObject slotExtra;
    public int[] temporaryResourcesAmount;
    private List<GameObject> currentEquipmentHotbar = new List<GameObject>();
    private int currentEquipmentId;
    public GameObject currentEquipment;
    public bool enabledPhysics = true;
    
    public bool ignoreLoad = true;
    public bool hasInitializedControl = false;
    public Vector3 targetPosition = Vector3.zero;
    
    public bool isOnShip = false;
    public bool forceHideCursor = false;
    public float recoilY = 0f;
    public List<KeycardColor> currentKeys;
    public DialogManager dialogManager;
    public DialogInterfaceController dialogInterface;
    public float currentRunDataValue = 0f; 
    public float timeSinceBegin = 0f;
    public bool isSleeping = false;
    public string gridLocation = "";
    public bool isHunted = false;
    public bool isIndoors = false;
    public float navMeshSize = 40f;
    private float onShipMultiplier = 1f;
    public bool isOnPlatform = false;
    public bool isOnDroppod = false;
    public bool isGrappled = false;

    public bool isUsingGamepadExclusively = false;

    private void Start()
    {
        if (!initialized)
        {
            Initialize();
        }
    }

    public void SetHealthFX(float _health)
    {
        FPSController.SetHealthEffects(_health);
    }

    private void OnEnable()
    {
        GameManager.Instance.player = this;
    }

    public void SetPlatformStatus(bool _status)
    {
        isOnPlatform = _status;
    }

    // Start is called before the first frame update
    public void Initialize()
    {
        if (!initialized)
        {
            isOnDroppod = true;
            treeLayer = LayerMask.NameToLayer("Tree");
            rockLayer = LayerMask.NameToLayer("Rock");
            layer_mask_move_up = ~LayerMask.GetMask("PlayerBody", "Water", "Terrain");
            isInteracting = true;
            Application.targetFrameRate = GameManager.Instance.targetFrameRate;
            //gridPath.center = this.transform.position;
            isSleeping = true;
            currentKeys = new List<KeycardColor>();
            UpdatePermanentKeys();

            
            
            if(!FPSController) FPSController = playerCamera.GetComponent<FirstPersonCamera>();
            temporaryResourcesAmount = new int[System.Enum.GetValues(typeof(ResourceType)).Length];
            colliders = new List<Collider>();
            holdingObjects = new List<GameObject>();
            pBody = this.gameObject;
            pMovement = GetComponent<PlayerMovement>();
            colliders.Add(pBody.GetComponent<CapsuleCollider>());
            pRigidBody = GetComponent<Rigidbody>();
            footCollision = GetComponent<FootCollisionCheck>();
            health = GetComponent<Health>();
            health.currentHealth = health.maxHealth;
            ToggleCameraControl(false);
            ToggleMovement(false);
            InitializeEquipment();
            transform.parent = null;
            

            isOnShip = SaveManager.Instance.hasTag("ON_SHIP");
            FPSController.ForceUpdate();
            Invoke(nameof(StartupMessageWrapper), 2.5f* onShipMultiplier);
            pRigidBody.useGravity = false;
            targetPosition = Vector3.zero;
            initialized = true;
            InvokeRepeating(nameof(AddGameplaySecond), 1f, 1f);
            Invoke(nameof(PlayerStartup), 1f);
        }
    }

    public void AddGameplaySecond()
    {
        SaveManager.Instance.currentPlayerProgress.currentPlayTimeSeconds += 1;
    }

    public void StartupMessageWrapper()
    {
        
    }

    public void InitializeEquipment()
    {
        UpdateAvailableEquipment(true);
    }

    public void ForceRigidBodyPosition()
    {
        pRigidBody.MovePosition(transform.position);
    }

    bool navMeshDelay = false;
    public Vector3 currentNavMeshPosition = Vector3.zero;
    public void UpdateNavMesh()
    {
        if (navMeshDelay) return;
        navMeshDelay = true;
        Vector3 targetCenter = this.transform.position;
        targetCenter.y -= 10f;
        currentNavMeshPosition = targetCenter;
        Invoke(nameof(ResetNavMeshDelay), 15f);

    }

    public void ResetNavMeshDelay()
    {
        navMeshDelay = false;
    }

    public void SetHuntedStatus(bool _status)
    {
        if (isHunted == _status) return;
        isHunted = _status;
        if (_status)
        {
            
            Invoke(nameof(ResetHuntStatus), 20f);
        }        
    }

    public void SaveResourceAmount()
    {
        
    }

    public void ResetHuntStatus ()
    {
        SetHuntedStatus(false);
    }
    public void UpdatePermanentKeys()
    {
        if (SaveManager.Instance.hasTag("TUTORIAL"))
        {
            AcquireKey(KeycardColor.K_PERM_TUT);
            //currentKeys.Add(KeycardColor.K_PERM_TUT);
        }

        foreach (KeycardColor key in SaveManager.Instance.currentPlayerProgress.permanent_keys)
        {
            SaveManager.Instance.SetTemporaryTag(key.ToString());
            AcquireKey(key);
            //currentKeys.Add(key);
        }

    }

    float maxDistanceFromPod = 300f;
    float warningDistanceDiff = 50f;
    float accumulatedRunData = 0f;
    public float maxRunData = 0f;
    public bool hasReachedRunLimit = false;
    Vector2 lastPlayerPos;
    
    public void ReceiveData(int amount)
    {
        currentRunDataValue += amount;
    }

    public void UpdateLastStepPosition()
    {
        FPSController.UpdateLastStepPosition();
    }

    public void MovePlayerToSpawn()
    {
        Vector3 target = new Vector3(0f, 50f, 0f);
        target.y += 0.5f;
        transform.position = target;
        footCollision.lastStableHeight = target.y;
        pRigidBody.MovePosition(target);
        MovePlayerToLocation(target);
    }

    public void PlayFloorCollision()
    {
        SoundManager.Instance.PlayFootstep(Camera.main.transform.position - Vector3.up, Mathf.Clamp(pRigidBody.linearVelocity.magnitude / 2.25f, 0.3f, 1f));
    }

    public void PlayFootStep(bool _instant = false)
    {
        float soundRangeMultiplier = pMovement.isRunning ? 1.7f : 0.6f;
        if (pMovement.isCrouching) soundRangeMultiplier = 0.01f;
        float volumeMultiplier = pMovement.isRunning ? 1.2f : 0.7f;
        if (pMovement.isCrouching) volumeMultiplier = 0.2f;
        if (pMovement.isOnStorm) soundRangeMultiplier *= 0.2f;
        if (isUnderwater && !pMovement.isOnGround) volumeMultiplier = 0.4f;
        Transform targetTrans = Camera.main.transform;
        if (pBody) targetTrans = pBody.transform;
        if (!_instant)
        {
            SoundManager.Instance.PlayFootstep(targetTrans.position, Mathf.Clamp(pRigidBody.linearVelocity.magnitude / 2.25f, 0.3f, volumeMultiplier), _instant);
        } else
        {
            SoundManager.Instance.PlayGroundCollisionSound(targetTrans.position, 2.5f);
        }
        FPSController.UpdateLastStepPosition();
    }

    

    public void EmmitGunShot()
    {

    }



    public void UpdateAvailableEquipment(bool firstRun = false)
    {
        
    }

    public void SavePostCard()
    {
        Invoke(nameof(actualPrint), 0.1f);
        
    }
    public void actualPrint()
    {
        GameManager.Instance.SaveScreenShot(FPSController.myCamera.targetTexture, GameManager.Instance.currentSeed, SceneManager.GetActiveScene().name);
    }

    public bool startedGame = false;
    public void PlayerStartup()
    {
        if (!hasInitializedControl)
        {
            isSleeping = true;
            isInteracting = false;

            Vector2 playerPos = new Vector2(transform.position.x, transform.position.z);
            lastPlayerPos = playerPos;
            pMovement.FakeForward();
            if (GameManager.Instance.isDebug) onShipMultiplier = 0.1f;
            Invoke(nameof(FadeoutWrapper), 3f * onShipMultiplier);
            Invoke(nameof(EnablePlayerControl), 1f);
            pRigidBody.useGravity = true;
        }
    }
    public void FadeoutWrapper()
    {
        UpdateNavMesh();
        Invoke(nameof(EnablePlayerInput), 2.75f);
    }

    public void CheckIfCanTriggerDialog()
    {
        CancelInvoke(nameof(CheckIfCanTriggerDialog));
        dialogManager.checkIfWeCanTriggerDialog();
    }

    public Vector3 targetSpawnPosition = Vector3.up;

    public void MovePlayerToLocation(Vector3 _location)
    {
        targetSpawnPosition = _location;
        transform.position = _location;
        pRigidBody.MovePosition(_location);
    }


    public void DisableCollisionWithPlayer(Collider _col)
    {
        foreach (Collider col in colliders)
        {
            Physics.IgnoreCollision(_col, col, true);
        }
    }

    public void EnableCollisionWithPlayer(Collider _col)
    {
        foreach (Collider col in colliders)
        {
            Physics.IgnoreCollision(_col, col, false);
        }
    }

    private void Awake()
    {
        control = ReInput.players.GetPlayer(0);
        ReInput.ControllerDisconnectedEvent += OnControllerDisconnected;
    }

    public void OnControllerDisconnected(ControllerStatusChangedEventArgs args)
    {
        if (isUsingGamepadExclusively)
        {
            //pause game
        }
    }

    public void DisablePlayerPhysics()
    {
        pRigidBody.linearVelocity = Vector3.zero;
        pRigidBody.useGravity = false;
        enabledPhysics = false;
        pMovement.isOnGround = false;
        pMovement.enabled = false;
    }

    public void EnablePlayerPhysics()
    {
        pRigidBody.useGravity = true;
        enabledPhysics = true;
        pMovement.enabled = true;
    }
    public void UpdateFov()
    {
        FPSController.SetFov(Settings.Instance.fov);
        FPSController.originalFov = Settings.Instance.fov;
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F5))
        {
            SaveManager.Instance.SavePlayerProgress();
        }

        if (Input.GetKeyDown(KeyCode.KeypadMinus))
        {
            OptionsValues test = new OptionsValues("", OptionsActions.FOV);
            Settings.Instance.ChangeValues(-1, test);
            UpdateFov();
        }
        if (Input.GetKeyDown(KeyCode.KeypadPlus))
        {
            OptionsValues test = new OptionsValues("", OptionsActions.FOV);
            Settings.Instance.ChangeValues(1, test);
            UpdateFov();
        }

        IList<InputActionSourceData> inputsHor =  control.GetCurrentInputSources("Horizontal");
        IList<InputActionSourceData> inputsVer = control.GetCurrentInputSources("Vertical");


        
        

        //Debug.Log(isUsingGamepadExclusively + " // using only controller");


        //end debug
        if (!isInteracting && !wasInteracting)
        {
            //debug
            if (GameManager.Instance.isDebug)
            {
                if (Input.GetKeyDown(KeyCode.F7))
                {
                    if (Time.timeScale == 1f)
                    {
                        Time.timeScale = 0.25f;
                    }
                    else
                    {
                        Time.timeScale = 1f;
                    }
                }
                
                if (Input.GetKeyDown(KeyCode.P)) Debug.Break();
            }

            if (control.GetAnyButton() && hasInitializedControl) // only checks if any input is held before checking all others
            {
                
                foreach (InputActionSourceData input in inputsVer)
                {
                    isUsingGamepadExclusively = true;
                    if (input.controllerType == ControllerType.Keyboard)
                    {
                        isUsingGamepadExclusively = false;
                        break;
                    }
                }
                if (isUsingGamepadExclusively)
                {
                    foreach (InputActionSourceData input in inputsHor)
                    {
                        isUsingGamepadExclusively = true;
                        if (input.controllerType == ControllerType.Keyboard)
                        {
                            isUsingGamepadExclusively = false;
                            break;
                        }
                    }
                }
                
                if (wasInteracting) return;
                if (!dialogManager.hasDialog && !dialogInterface.isOnDialogStartDelay)
                {
                    if (control.GetButtonDown("Interact") || control.GetButtonDown("AltInteract"))
                    {
                        Interact(false);
                    } else
                    {
                        if (!currentEquipment)
                        {
                            if (control.GetButtonDown("AltInteract"))
                            {
                                Interact(false);
                            }
                        }
                        
                    }
                }

                if (control.GetButtonDown("Screenshot")) {
                    SavePostCard();
                }
                if (control.GetButtonDown("MainMenu")) {
                    if (!dialogManager.hasDialog)
                    {
                        //hud.DisplaySystemMenu();
                    } else
                    {
                        dialogManager.dialogInterface.NextDialogStep();
                    }
                }
                if (control.GetButtonDown("InGameMenu"))
                {
                    if (!dialogManager.hasDialog)
                    {
                        //hud.DisplayInGameMenu();
                    } else
                    {
                        dialogManager.dialogInterface.NextDialogStep();
                    }
                }
                //now THIS is terrible
                if (control.GetButtonDown("Slot1")) ChangeEquipmentForced(equipSlotBar, slot1);
                if (control.GetButtonDown("Slot2")) ChangeEquipmentForced(equipSlotBar, slot2);
                if (control.GetButtonDown("Slot3")) ChangeEquipmentForced(equipSlotBar, slot3);
                if (control.GetButtonDown("Bag")) ChangeEquipmentForced(equipSlotBar, slotExtra);
                if (control.GetButtonDown("EquipNext")) ChangeEquipment(equipSlotBar, true);
                if (control.GetButtonDown("EquipPrev")) ChangeEquipment(equipSlotBar, false);
            }

        }
        wasInteracting = isInteracting;

    }

    

    private void ToggleHud(bool showLogo)
    {
        
    }

    public void UseBandage(int level) //level from 0 to 2 for now
    {
        bool hasHealed = false;
        switch (level)
        {
            case 0:
                hasHealed = health.Heal(15f);
                break;
            case 1:
                hasHealed = health.Heal(30f);
                break;
            case 2:
                hasHealed = health.Heal(50f);
                break;
        }
        if(hasHealed)
        {
            
            SoundManager.Instance.PlaySound("using_bandage");
        }
        
    }

    public void StartRest(bool fastTravel = false)
    {
        float fadeTime = 3;
        float endRestTime = 4;
        if (fastTravel)
        {
            fadeTime = 1;
            endRestTime = 5;
        }
        ChangeInteractingState(true);
        isSleeping = true;
        ChangeWalkState(false, false);
        Unequip();
        //hud.FadeToColor(Color.black, fadeTime);
        Invoke(nameof(EndRest), endRestTime);
        
    }

    public void EndRest()
    {
        CancelInvoke(nameof(EndRest));
        health.RestRegen();
        ChangeWalkState(true, true);
        Invoke(nameof(ResetInteractingState), 3f);
        isSleeping = false;
        //hud.FadeToInvisible(4f);
    }

    public void ResetInteractingState()
    {
        ChangeInteractingState(false);
    }
    private GameObject lastEquipment;
    private bool equipmentDelay = false;
    public void ResetEquipmentDelay()
    {
        equipmentDelay = false;
    }

    public GameObject lastForcedUnequiped = null;
    public int lastForcedUnequipId = -1;
    public void Unequip()
    {
        if (currentEquipment == null) return;
        if (lastEquipment) lastEquipment.SetActive(false);
        if (lastEquipment) lastForcedUnequiped = lastEquipment;
        lastForcedUnequipId = currentEquipmentId;
        currentEquipmentId = -1;
        lastEquipment = null;
        currentEquipmentHotbar = new List<GameObject>();
        currentEquipment = null;
    }

    public void ShowLastEquip()
    {
        if (lastForcedUnequiped == null) return;
        ChangeEquipmentForced(equipSlotBar, lastForcedUnequiped);
        lastForcedUnequiped = null;
        lastForcedUnequipId = -1;
    }

    public void EquipCompass()
    {
        ChangeEquipmentForced(equipSlotBar, slot1);
    }

    public void EquipWeapon()
    {
        ChangeEquipmentForced(equipSlotBar, slot2);
    }

    public void EquipGrapling()
    {
        ChangeEquipmentForced(equipSlotBar, slot3);
    }

    public List<string> availableEquipNames;
    void ChangeEquipmentForced(List<GameObject> targetEquipHotbar, GameObject slotItem)
    {
        if (equipmentDelay) return;
        int currentId = 0;
        if(slotItem != null)
        {
            if (availableEquipNames.IndexOf(slotItem.name) == -1) return;
            if (slotItem.activeInHierarchy)
            {
                lastEquipment = slotItem;
                HideLastEquip();
                currentEquipmentId = -1;
            } else
            {
                foreach (GameObject go in targetEquipHotbar)
                {
                    if (go == slotItem)
                    {
                        currentEquipmentId = currentId;
                    }
                    currentId++;
                }
                if (lastEquipment) HideLastEquip();
                //slotItem.SetActive(true);
                currentEquipment = slotItem;
                //equipManager.currentEquipOriginalPos = currentEquipment.transform.localPosition;
                Invoke(nameof(AnimEquipChange), equipAnimHideTime);
                lastEquipment = currentEquipment;
            }
            equipmentDelay = true;
            Invoke(nameof(ResetEquipmentDelay), equipAnimTime + equipAnimHideTime);
        }
        
    }

    void ChangeEquipment(List<GameObject> targetEquipHotbar, bool forward)
    {
        if (equipmentDelay) return;
        equipmentDelay = true;
        Invoke(nameof(ResetEquipmentDelay), equipAnimTime + equipAnimHideTime);
        if (forward)
        {
            currentEquipmentId++;
        }
        else
        {
            currentEquipmentId--;
        }
        //hud.ReplayLastMessages();
        if (lastEquipment) HideLastEquip();
        if (targetEquipHotbar.Count == 0) //changing to a hotbar with no equipment
        {
            currentEquipmentId = 0;
            currentEquipmentHotbar = new List<GameObject>();
            currentEquipment = null;
            return;
        }

        if (currentEquipmentHotbar != targetEquipHotbar)
        {
            currentEquipmentHotbar = targetEquipHotbar;
            currentEquipmentId = 0; //starts on first equipment
            if (!forward) currentEquipmentId = currentEquipmentHotbar.Count-1; //starts on last in case of going backwards
            currentEquipment = currentEquipmentHotbar[currentEquipmentId];
            Invoke(nameof(AnimEquipChange), equipAnimHideTime);
            lastEquipment = currentEquipment;
            return;
        }

      
        if (currentEquipmentId == currentEquipmentHotbar.Count || currentEquipmentId < 0) //not a valid equipID, so move unnequip all
        {
            currentEquipmentHotbar = new List<GameObject>();
            currentEquipmentId = -1;
            currentEquipment = null;
        } else
        { //valid id, let's equip something
            currentEquipment = currentEquipmentHotbar[currentEquipmentId];
            Invoke(nameof(AnimEquipChange), equipAnimHideTime);
            lastEquipment = currentEquipmentHotbar[currentEquipmentId];
        }
    }



    float equipAnimTime = 0.1f;
    float equipAnimHideTime = 0.12f;
    private void AnimEquipChange()
    {

    }
    private void HideLastEquip()
    {

    }

    int layer_mask_move_up;
    RaycastHit forwardRayHit;
    int isIndoorsCheckFrame = 3;
    private void CheckIndoors()
    {
        isIndoorsCheckFrame--;
        if(isIndoorsCheckFrame == 0)
        {
            isIndoors = false;
            if (Physics.Raycast(transform.position, Vector3.up, out forwardRayHit, 15f, layer_mask_move_up, QueryTriggerInteraction.Collide))
            {
                isIndoors = true;
            }
            isIndoorsCheckFrame = 3;
        }
        
    }

    private void FixedUpdate()
    {
        wasInteracting = isInteracting;
        if (!hasInitializedControl) return;
        if (!isInteracting && !wasInteracting)
        {
            Interact(true);
        }
        if (!isOnShip)
        {
            if (transform.position.y < -500) Die();
        }
        CheckIndoors();
    }



    public void UseBag()
    {
        wasInteracting = true;
        isInteracting = false;
        forceHideCursor = false;
        if (currentHoldObject != null) { //stows current object
            holdingObjects.Add(currentHoldObject);
            currentHoldObject.SetActive(false);
            currentHoldObject = null;
        } else
        {
            if(holdingObjects.Count > 0)
            {
                holdingObjects[0].SetActive(true);
                /*Pickable pick = holdingObjects[0].GetComponent<Pickable>();
                pick.Activate();*/
                holdingObjects.RemoveAt(0);
            }
        }
    }

    public void HoldObject(GameObject _go)
    {
        wasInteracting = true;
        isInteracting = false;
        Rigidbody goBody = _go.GetComponentInChildren<Rigidbody>();
        if(goBody != null)
        {
            goBody.constraints = RigidbodyConstraints.FreezeAll;
            goBody.isKinematic = true;
            DisableCollisionWithPlayer(_go.GetComponent<Collider>());
        }
        _go.transform.parent = null;
        _go.transform.position = holdPosition.position;
        _go.transform.rotation = holdPosition.rotation;
        _go.transform.parent = holdPosition;
        currentHoldObject = _go;
        //Pickable pick = currentHoldObject.GetComponent<Pickable>();
    }

    public void ReleaseObject(bool _throw)
    {
        wasInteracting = true;
        isInteracting = false;
        forceHideCursor = false;
        if (currentHoldObject != null) {
            currentHoldObject.transform.parent = null;
            Rigidbody goBody = currentHoldObject.GetComponent<Rigidbody>();
            if (goBody != null)
            {
                EnableCollisionWithPlayer(goBody.GetComponent<Collider>());
                goBody.constraints = RigidbodyConstraints.None;
                goBody.isKinematic = false;
                if (_throw)
                {
                    goBody.linearVelocity = Camera.main.transform.forward * 10f;
                }
            }
            currentHoldObject = null;
        }
        
    }

    public List<string> collectedResourceNames = new List<string>();


    int treeLayer;
    int rockLayer;
    public void Interact (bool visualcheckonly = false, bool alternateUse = false)
    {
        if (!isInteracting && currentHoldObject == null && !dialogManager.hasDialog)
        {
            RaycastHit hit;
            LayerMask mask = ~LayerMask.GetMask("PlayerBody", "Equipment", "UI", "Obstacle", "Clouds", "Water");
            GameObject interactiveObject = null;
            Vector3 targetPosition = playerCamera.transform.position;
            if (Physics.Raycast(targetPosition, playerCamera.transform.forward, out hit, 3f, mask, QueryTriggerInteraction.Ignore))
            {
                interactiveObject = getInteractiveObject(hit);
            } 
            if(interactiveObject == null)
            {
                if (Physics.SphereCast(targetPosition, 0.1f, playerCamera.transform.forward, out hit, 3f, mask, QueryTriggerInteraction.Ignore))
                {
                    interactiveObject = getInteractiveObject(hit);
                }
            }
            if (interactiveObject != null) {
                
            } else
            {
                
            }
        } else
        {
            
        }
    }

    public GameObject getInteractiveObject(RaycastHit _hit)
    {
        GameObject returnObj = null;
        if(_hit.collider.gameObject.layer == LayerMask.NameToLayer("Tree") || _hit.collider.gameObject.layer == LayerMask.NameToLayer("Rock")) //is a tree or a rock
        {
            returnObj = _hit.collider.gameObject;
        }
        if(returnObj == null) //maybe it's an interactable obj
        {
            InteractableObject obj = _hit.collider.gameObject.GetComponent<InteractableObject>();
            if(obj != null && obj.isActiveAndEnabled) returnObj = obj.gameObject;
        }
        return returnObj;
    }

    public void ChangeVehicleState(bool _target)
    {
        isOnVehicle = _target;
        ChangeInteractingState(_target);
    }

    public void ChangeInteractingState (bool _target)
    {
        pMovement.isCrouching = false;
        if (_target)
        {
            wasInteracting = true;
            isInteracting = true;
            forceHideCursor = true;
        } else
        {
            gameObject.SetActive(true);
            wasInteracting = true;
            Invoke(nameof(ChangeInteractionToFalse), 0.01f);
        }
    }

    void ChangeInteractionToFalse()
    {
        wasInteracting = true;
        isInteracting = false;
        forceHideCursor = false;
    }

    public void ChangeWalkState (bool _canWalk, bool _canRun)
    {
        pMovement.preventRunning = !_canRun;
        pMovement.preventWalking = !_canWalk;
    }
    public void SetCamera (bool _state, Camera _targetObject = null)
    {
        ToggleCameraControl(_state);
        if (_targetObject != null)
        {
            playerCamera.transform.position = _targetObject.transform.position;
            playerCamera.transform.rotation = _targetObject.transform.rotation;
            FPSController.SetFov(_targetObject.fieldOfView);
        } else
        {
            ToggleCameraControl(true);
            FPSController.SetFov();
        }
    }

    public void DamageFeedback(float _OriginalStrength)
    {
        float strength = Mathf.Min(_OriginalStrength/10f, 0.3f);
        Color damageColor = new Color(0.7f, 0f, 0f, strength);
        FPSController.AddShakeAmount(_OriginalStrength  * 0.01f);
        _OriginalStrength = Mathf.FloorToInt(_OriginalStrength);
        if (_OriginalStrength < 20f)
        {
            SoundManager.Instance.PlaySFX(SoundManager.Instance.lightDamage);
        } else
        {
            SoundManager.Instance.PlaySFX(SoundManager.Instance.heavyDamage);
        }
        SetHealthFX(health.currentHealth);
    }

    public void EnablePlayerControl()
    {
        isOnDroppod = false;
        startedGame = true;
        isSleeping = false;
        ToggleCameraControl(true);
        ToggleMovement(true);
        Vector2 playerPos = new Vector2(transform.position.x, transform.position.z);
        lastPlayerPos = playerPos;
        UpdatePermanentKeys();
        SaveManager.Instance.SavePlayerProgress(isOnPlanet);
    }

    public void EnablePlayerInput()
    {
        hasInitializedControl = true;
        float targetTime = 1f;
        if (isOnPlanet)
        {
            targetTime = Random.Range(3f, 30f);
        } else
        {
            targetTime = Random.Range(2f, 5f);
        }    
        Invoke(nameof(CheckIfCanTriggerDialog), targetTime);
    }

    public void ToggleCameraControl(bool _status)
    {
        FPSController.isActive = _status;
        FPSController.isInteracting = !_status;
    }
    public void ToggleMovement(bool _status)
    {
        UpdateLastStepPosition();
        pMovement.enabled = _status;
        if (_status)
        {
            pRigidBody.constraints = RigidbodyConstraints.FreezeRotation;
        }
    }

    public void AcquireKey(KeycardColor targetKey)
    {
        if(currentKeys.IndexOf(targetKey) == -1)
        {
            currentKeys.Add(targetKey);
            SaveManager.Instance.SetTemporaryTag(targetKey.ToString());
        }
    }

    public void AcquirePermKey(KeycardColor targetKey)
    {
        if (SaveManager.Instance.currentPlayerProgress.permanent_keys.IndexOf(targetKey) == -1)
        {
            SaveManager.Instance.currentPlayerProgress.permanent_keys.Add(targetKey);
            SaveManager.Instance.SetTemporaryTag(targetKey.ToString());
            SaveManager.Instance.SavePlayerProgress(SaveManager.Instance.currentPlayerProgress.isOnPlanet);
            UpdatePermanentKeys();
        }
    }

    public bool HasKey(KeycardColor targetKey)
    {
        if (currentKeys.IndexOf(targetKey) == -1) return false;
        return true;
    }

    public void Die()
    {
        Unequip();

        SaveManager.Instance.SaveTag("has_died");
        int moneyToGain = Mathf.RoundToInt(currentRunDataValue * 0.5f);
        SaveManager.Instance.ReceiveCredits(moneyToGain);
        transform.position = transform.position + Vector3.up * 4000f;
        pRigidBody.MovePosition(transform.position);
        ChangeWalkState(false, false);
        ChangeInteractingState(true);
        SoundManager.Instance.PlaySFX("player_death", Camera.main.transform);
        //Destroy(hud);
        Invoke(nameof(DieChangeScene), 4f);
    }

    private void DieChangeScene()
    {
        if (SaveManager.Instance.hasTag("QUICKPLAY") || SaveManager.Instance.hasTag("ON_TUTORIAL_PLANET"))
        {
            SceneManager.LoadScene("mainmenu");
        }
        else
        {
            SceneManager.LoadScene("ship_lobby");
        }
    }
}
