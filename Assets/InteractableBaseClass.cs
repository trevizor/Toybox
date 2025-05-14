using System.Collections;
using System.Collections.Generic;
using Rewired;
using UnityEngine;

public class InteractableBaseClass : MonoBehaviour
{
    public PlayerManager pm;
    public Player player;
    public bool forceUnequip = false;
    public bool disablePlayer = false;
    public bool increaseResolution = false;
    public bool toggleInteraction = true;
    public bool cooldown = false;
    public InteractableObject interactable;
    virtual public void Activate() { }
    virtual public void DeActivate() { }

    public void Start()
    {
        pm = GameManager.Instance.player;
        if(!interactable) interactable = GetComponent<InteractableObject>();
        if (!interactable) {
            interactable = gameObject.AddComponent<InteractableObject>();
            interactable.type = InteractionType.Other;
        }
    }

    public void Awake()
    {
        player = ReInput.players.GetPlayer(0);
    }

    public void DefaultCoolDownReset()
    {
        Invoke(nameof(ResetCoolDown), 0.1f);
    }
    public void ResetCoolDown()
    {
        cooldown = false;
    }

    
    public void IncreaseResolution()
    {
        
    }

    public void ResetResolution()
    {
        
    }

    public void ChangePlayerStateToOff()
    {
        pm.ChangeInteractingState(false);
    }

}
