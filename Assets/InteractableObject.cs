using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using Rewired;
using UnityEngine;

public enum InteractionType
{
    ChipEdit = 0,
    LaunchComputer = 1,
    SeedComputer = 2,
    Pickable = 3,
    ReturnToShipButton = 4,
    ScienceTable = 5,
    EquipmentPickup = 6,
    KeycardPickup = 7,
    SuitComputer = 8,
    BatterySlot = 9,
    LocationComputer = 10,
    WeaponChoser = 11,
    HoverBike = 19,
    Other = 200
}

public class InteractableObject : MonoBehaviour
{
    public InteractionType type = InteractionType.Other;
    private PlayerManager pm;
    private bool isActive = false;
    private Player player;
    public bool OnlyOnce = false;
    private bool hasActivated = false;
    public bool tempDisable = false;
    InteractableBaseClass baseInteract;
    // Start is called before the first frame update
    public void Start()
    {
        pm = GameManager.Instance.player;
    }

    private void Awake()
    {
        player = ReInput.players.GetPlayer(0);
    }

    void Update()
    {
        if (isActive)
        {
            if (baseInteract && baseInteract.cooldown) return;
            //if (player.GetButtonDown("Cancel")) DeActivate();
        }
    }

    public void Activate()
    {
        if (!isActive) {
            if (OnlyOnce)
            {
                if (hasActivated) return;
                hasActivated = true;
            }
            baseInteract = GetComponent<InteractableBaseClass>();
            
            if (baseInteract)
            {
                if(baseInteract.cooldown) return;
                if(baseInteract.forceUnequip) pm.Unequip();
                if(baseInteract.disablePlayer) pm.gameObject.SetActive(false);
                if(baseInteract.increaseResolution) baseInteract.IncreaseResolution();
                baseInteract.Activate();
                baseInteract.cooldown = true;
                baseInteract.DefaultCoolDownReset();
            }
        }
    }

    public void DeActivate()
    {
        baseInteract = GetComponent<InteractableBaseClass>();
        if (baseInteract)
        {
            if (baseInteract.cooldown) return;
            if (baseInteract.disablePlayer) pm.gameObject.SetActive(true);
            if (baseInteract.increaseResolution) baseInteract.ResetResolution();
            if (baseInteract.forceUnequip) pm.ShowLastEquip();
            baseInteract.DeActivate();
            baseInteract.cooldown = true;
            baseInteract.DefaultCoolDownReset();
        }
    }
}
