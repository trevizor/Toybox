using System.Collections;
using System.Collections.Generic;
using Rewired;
using UnityEngine.SceneManagement;
using UnityEngine;

public class Aircraft : InteractableBaseClass
{
    public bool isActive = false;
    public float rotationSpeed = 0.5f;
    public Rigidbody rb;
    public CompassManager compass;
    private Vector2 input = Vector2.zero;
    private Vector3 lastVelocity = Vector3.zero;
    private Vector3 lastlastVelocity = Vector3.zero;
    public Transform frontEngine;
    public Transform playerSeat;
    public float maxSpeed = 25f;
    public float stopForce = 0.025f;
    public float acellForce = 0.15f;
    public float rotationStopForce = 0.005f;
    public Vector3 lastAngularVelocity;
    public bool brake = false;
    public float maxRotationSpeed = 5f;
    private Transform originalCameraParent = null;
    public bool coolDown = false;
    public AudioSource engineAudio;
    private float originalVolume = 1f;
    public bool autoAccell = false;
    int raycastlayers;
    public float waterHeight = -10f;

    // Start is called before the first frame update
    new void Start()
    {
        base.Start();
        raycastlayers = LayerMask.GetMask("Ground", "Rock", "Building");
        forceUnequip = true;
        isActive = false;
        transform.parent = null;
        pm = GameManager.Instance.player;
        rb = GetComponent<Rigidbody>();
        if (pm.FPSController) originalCameraParent = pm.FPSController.transform.parent;
        originalVolume = engineAudio.volume;
        engineAudio.volume = Settings.Instance.vol_sfx * Settings.Instance.vol_master * originalVolume;
    }

    private Vector3 targetAngularSpeed;
    private bool hadAMenuOpen = false;
    public void Update()
    {
        input.y = 0f;
        if (isActive)
        {
            pm.hud.tooltip = LC._i.getString("tooltip_hoverbike");
            pm.isInteracting = true; //override to make sure it stays interacting after a menu was closed
            pm.gameObject.SetActive(false); //override to make sure it stays interacting after a menu was closed
            input.x = 0f;
            input.y = 0f;

            if (!pm.hud.hasOpenMenu && !hadAMenuOpen)
            {
                input.y = player.GetAxis("Vertical");
                input.x = player.GetAxis("Horizontal");
                if (input.magnitude < 0.1f) input = Vector2.zero;
                if (input.y < 0f) autoAccell = false;
                if (player.GetButton("Action")) input.y = 1f;
                if (player.GetButton("AltInteract")) input.y = -1f;
                if (player.GetButton("Jump"))
                {
                    input.y = 0f;
                    brake = true;
                }
                else
                {
                    brake = false;
                }
                if (!pm.dialogManager.hasDialog)
                {
                    if (player.GetButtonDown("MainMenu"))
                    {
                        pm.hud.DisplaySystemMenu();
                    }
                    if (player.GetButtonDown("InGameMenu"))
                    {
                        pm.hud.DisplayInGameMenu();
                    }
                }
                if (player.GetButtonDown("Interact")) DeActivate();
                if (player.GetButtonDown("AlwaysAwalk")) autoAccell = !autoAccell;
            }

            if (autoAccell) input.y = 1f;
            pm.hud.toggleCrossHair(false);

            hadAMenuOpen = pm.hud.hasOpenMenu;

            pm.FPSController.rotationOffset = new Vector3(0f, transform.rotation.eulerAngles.y - activateYOffset, 0f); //Camera.main.transform.LookAt(frontEngine);
            pm.transform.position = playerSeat.transform.position;
        }
        
        engineAudio.pitch = 0.6f + (0.5f * Mathf.Abs(input.y));
        engineAudio.volume = Settings.Instance.vol_sfx * Settings.Instance.vol_master * originalVolume;
        transform.eulerAngles = new Vector3(0f, transform.rotation.eulerAngles.y, 0f);
        float targetRotationValue = (targetAngularSpeed.y + lastAngularVelocity.y) / 2f;
        transform.Rotate(Vector3.left * targetRotationValue * 8f, Space.Self);
    }

    public void LateUpdate()
    {
        if (isActive)
        {
            pm.transform.parent = playerSeat.transform;
            pm.transform.localPosition = Vector3.zero;
            pm.FPSController.rotationOffset = new Vector3(0f, transform.rotation.eulerAngles.y - activateYOffset, 0f);
            transform.eulerAngles = new Vector3(0f, transform.rotation.eulerAngles.y, 0f);
            float targetRotationValue = (targetAngularSpeed.y + lastAngularVelocity.y) / 2f;
            transform.Rotate(Vector3.left * targetRotationValue * 8f, Space.Self);
        }
    }
    private float rotationMultiplier = 1f;

    void Brake(float _mult = 1f)
    {
        autoAccell = false;
        float targetStopForce = stopForce * _mult;
        Vector3 targetVelocity = Vector3.zero;
        targetVelocity.y = rb.velocity.y;
        rb.velocity = Vector3.MoveTowards(rb.velocity, targetVelocity, targetStopForce);
    }

    bool isOnGround = false;

    //private float maxGroundDistance = 2f;
    private Vector3 angularVelocity = Vector3.zero;
    public float currentMagnitude;
    public float shakeAmount;
    public float minShake = 0.01f;
    public float maxShake = 1f;
    public float shakeDivider = 1000f;
    public void FixedUpdate()
    {
        rb.useGravity = !isOnGround;
        lastAngularVelocity = angularVelocity;
        lastlastVelocity = lastVelocity;
        lastVelocity = rb.velocity;
        float originalY = rb.transform.eulerAngles.y;
        Vector3 targetSpeed = Vector3.zero;
        if (isActive)
        {

            EmmitHoverSound();
            rotationMultiplier = 1f;
            if (brake)
            {
                if (isOnGround)
                {
                    Brake(4f);
                    rotationMultiplier = 4f;
                }
            }

            if (Mathf.Abs(input.x) > 0.1f)
            {
                float targetYVelocity = (angularVelocity.y + rotationSpeed * input.x * rotationMultiplier);
                targetAngularSpeed = new Vector3(0f, targetYVelocity, 0f);
            }

            if (Mathf.Abs(input.x) < 0.05f)
            {
                targetAngularSpeed = Vector3.MoveTowards(angularVelocity, Vector3.zero, rotationStopForce);
            }
            if (Mathf.Abs(input.y) > 0.1f)
            {
                rb.drag = 0;
                targetSpeed = rb.transform.right * input.y * (maxSpeed + UpgradesManager.Instance.hoverSpeedUpgrade);
                targetSpeed.y = rb.velocity.y;

                if (rb.velocity.sqrMagnitude < 2f)
                {
                    Vector3 newSpeedGambis = targetSpeed * 0.01f;
                    if (newSpeedGambis.sqrMagnitude > rb.velocity.sqrMagnitude)
                    {
                        rb.velocity = newSpeedGambis;
                    }
                }

            }
            else
            {
                if (isOnGround) Brake(0.25f);
            }
            currentMagnitude = rb.velocity.magnitude;
            shakeAmount = currentMagnitude / shakeDivider;
            shakeAmount = Mathf.Clamp(shakeAmount, minShake, maxShake);
            pm.FPSController.SetShakeAmount(shakeAmount);
            if (Mathf.Abs(angularVelocity.y) > maxRotationSpeed)
            {
                float targetRotation = Mathf.Sign(angularVelocity.y) * maxRotationSpeed;
                targetAngularSpeed.y = targetRotation;
            }
        }
        else
        {
            //shutdown
            if (isOnGround)
            {
                Brake(5f);
                targetAngularSpeed = Vector3.MoveTowards(angularVelocity, Vector3.zero, rotationStopForce * 4f);
            }
        }

        if (transform.position.y < waterHeight)
        {
            rb.useGravity = false;
            targetSpeed.y = 3f;
        }
        rb.velocity = Vector3.MoveTowards(rb.velocity, targetSpeed, (acellForce + UpgradesManager.Instance.hoverManeuverUpgrade));
        //transform.rotation = Quaternion.LookRotation((lastVelocity + rb.velocity)/2);
        //transform.eulerAngles = new Vector3(0f, originalY, transform.eulerAngles.z);

        angularVelocity = targetAngularSpeed;
        Vector3 currentEuler = rb.rotation.eulerAngles;
        currentEuler += angularVelocity;
        rb.transform.eulerAngles = currentEuler;
    }

    public void EmmitHoverSound()
    {
        float soundRangeMultiplier = 10f;
        if (pm.crm != null)
        {
            pm.crm.ReceivePlayerSound(soundRangeMultiplier);
        }
    }

    public void OnCollisionEnter(Collision collision)
    {
        if (collision.collider.attachedRigidbody)
        {
            Health health = collision.gameObject.GetComponent<Health>();
            if (health)
            {
                health.Damage(lastVelocity.sqrMagnitude);
            }
        }
        if (!isActive) return;
        Vector3 vel1 = lastVelocity;
        Vector3 vel2 = rb.velocity;
        vel1.y = vel2.y = 0f;
        float collisionImpact = (vel1 - vel2).magnitude;
        if (collisionImpact > 20f)
        {
            DeActivate();
            GetComponent<InteractableObject>().DeActivate();
        }
    }


    public float activateYOffset = 0f;
    override public void Activate()
    {
        if (coolDown) return;
        pm = GameManager.Instance.player;
        pm.isInteracting = true;
        isActive = true;
        coolDown = true;
        if (compass)
        {
            compass.gameObject.SetActive(false);
            compass.gameObject.SetActive(true);
            compass.Init();
        }
        if (GameManager.Instance.pm) waterHeight = GameManager.Instance.pm.trm.waterheight + 1.5f;
        pm.transform.position = playerSeat.position;
        pm.FPSController.SetMouseOrientation(frontEngine);
        activateYOffset = transform.rotation.eulerAngles.y;
        pm.FPSController.rotationOffset = new Vector3(0f, transform.rotation.eulerAngles.y - activateYOffset, 0f);
        CancelInvoke(nameof(FinishCoolDown));
        Invoke(nameof(FinishCoolDown), 0.05f);
        pm.ChangeVehicleState(true);
        pm.gameObject.SetActive(false);
        //rb.AddForce(Vector3.up * 0.25f, ForceMode.Impulse);
        //rb.AddForce(rb.transform.forward * 0.25f, ForceMode.Impulse);
    }

    override public void DeActivate()
    {
        if (!isActive) return;
        if (coolDown) return;
        coolDown = true;
        isActive = false;
        CancelInvoke(nameof(FinishCoolDown));
        Invoke(nameof(FinishCoolDown), 0.4f);
        Invoke(nameof(ChangePlayerInteractingState), 0.025f);
        Invoke(nameof(ChangePlayerInteractingState), 0.2f); //twice for good luck
        Invoke(nameof(EnablePlayerCollision), 2f);
        transform.eulerAngles = new Vector3(0f, transform.rotation.eulerAngles.y, 0f);
        Vector3 targetSpeed = lastlastVelocity;
        targetSpeed.y += Mathf.Abs(rb.velocity.magnitude / 5f);
        pm.transform.parent = null;
        pm.isInteracting = false;
        pm.FPSController.rotationOffset = Vector3.zero;
        pm.UpdateLastStepPosition();
        pm.pRigidBody.velocity = targetSpeed;
        pm.pMovement.SetStun(1f);
        pm.pMovement.hasJumped = true;
        pm.pMovement.hasJumpedCooldown = true;
        pm.pMovement.ExternalResetJumpCoolDown();

        if (pm.hud.hasOpenMenu)
        {
            pm.hud.HideInGameMenu();
        }
    }

    public void ChangePlayerInteractingState()
    {
        pm.ChangeVehicleState(false);
        pm.ShowLastEquip();
    }

    public void FinishCoolDown()
    {
        coolDown = false;
    }

    public void EnablePlayerCollision()
    {

    }

}
