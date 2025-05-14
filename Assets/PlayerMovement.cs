using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using Rewired;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    private GameObject playerFoot;
    private SphereCollider footCollider;
    public GameObject playerCamera;
    public CapsuleCollider playerCapsule;
    private float velChangePace = 0.25f;
    private float velChangePaceWater = 0.085f;
    private float velAirChangePace = 0.075f;
    private float stopPace = 0.20f;
    public float moveForce = 1f;
    public float moveSpeed = 2f;
    public float runSpeed = 3f;
    public float forceTransfer = 0.08f;
    public float stopDragForce = 2f;
    public float jumpForce = 20f;
    
    public float swinForce = 0.5f;
    public bool doubleJump = false;
    public bool hasDoubleJump = false;
    private int currentDoubleJumpAmount = 0;
    public int maxDoubleJumpAmount = 0;
    public float groundCheckDistance = 0.5f;
    public PlayerManager pm;
    private float groundDot = 0f;
    public static float globalGravity = 9.81f;
    private float verticalInput;
    private float horizontalInput;
    public bool alwaysWalk = false;
    public bool isRunning = false;
    public bool isCrouching = false;
    private float crouchMultiplier = 0.75f;
    private Rigidbody playerFootRB;
    private Vector3 groundNormal;
    public bool isStunned = false;
    public bool isOnGround = false;
    public bool forceFootStep = false;
    public bool wasOnGround = false;
    public bool isSliding = false;
    private Player player;
    public bool hasCheckedGround = false;
    public bool canAirDash = false;
    public Vector3 airDashDirection = Vector3.zero;
    public int airDashMaxTime = 5;
    public int currentAirDashTime = 0;
    public bool preventRunning = false;
    public bool preventWalking = false;
    public bool forceOnAir = false;
    private bool hasInit = false;
    public Vector3 forwardGroundCheck;
    public bool isOnStorm = false;
    private float onStormControlMultiplier = 0.3f;
    void Start()
    {
        if (hasInit) return;
        hasInit = true;
        isRunning = false;
        layer_mask = ~LayerMask.GetMask("PlayerBody", "Water");
        layer_mask_move_up = ~LayerMask.GetMask("PlayerBody", "Water", "Terrain");
        playerFoot = this.gameObject;
        playerFootRB = playerFoot.GetComponent<Rigidbody>();
        footCollider = playerFoot.GetComponent<SphereCollider>();
        GetGrounded();
        playerFootRB.linearVelocity = Vector3.up *-1f;
        playerFootRB.useGravity = true;
        
        footCheckRadius = playerCapsule.radius;
/*        canAirDash = true;
        maxDoubleJumpAmount = 2;*/
    }


    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 1f, 0f, 0.5f);
        Gizmos.DrawSphere(targetGroundCheckPosition, footCheckRadius);
    }

    private void Awake()
    {
        player = ReInput.players.GetPlayer(0);
    }

    private void Update()
    {
        verticalInput = player.GetAxis("Vertical");
        horizontalInput = player.GetAxis("Horizontal");

        if (player.GetButtonSinglePressDown("Vertical")) alwaysWalk = false;
        if (player.GetButtonDown("AlwaysAwalk")) alwaysWalk = !alwaysWalk;
        
        if (player.GetButtonDown("Crouch"))
        {
            isCrouching = !isCrouching;
            CheckCrouchingSpace();
        }
        if (player.GetButtonDown("Jump"))
        {
            DoubleJump();
        }
        if (player.GetButton("Jump"))
        {
            Jump();
        }
        if(player.GetButtonUp("Jump"))
        {
            ResetJumpButton();
        }

        if (isOnGround)
        {
            if (player.GetButtonDown("Run"))
            {
                isRunning = true;
                if (isCrouching)
                {
                    isCrouching = false;
                    CheckCrouchingSpace();
                }
            }
            else
            {
                if (player.GetButton("Run"))
                {
                    isRunning = true;
                    if (isCrouching)
                    {
                        isCrouching = false;
                        CheckCrouchingSpace();
                    }
                }
            }
        } else
        {
            if (player.GetButtonDown("Run"))
            {
                TriggerAirDash();
            }
        }

        if (isCrouching) isRunning = false;
        //if (player.GetButton("Run")) isRunning = false;
        if (verticalInput < -0.1f ) alwaysWalk = false;
        if (pm.isInteracting || isStunned || preventWalking) verticalInput = horizontalInput = 0f;
        if (verticalInput < 0.1f && !isStunned && !alwaysWalk || preventRunning)
        {
            isRunning = false;
        }
        if (alwaysWalk && !preventWalking) verticalInput = 1f;

    }

    private void LateUpdate()
    {
        hasRunLateUpdate = true;
    }

    bool hasRunLateUpdate = true;
    // Update is called once per frame
    void FixedUpdate()
    {
        if (!hasRunLateUpdate) return;
        hasCheckedGround = false;
        CalculateMovement();
        if (player.GetButton("Jump"))
        {
            if (pm.isUnderwater)
            {
                Swim();
            } else
            {
                LongJump();
            }
        }
        hasRunLateUpdate = false;
        //wasOnGround = isOnGround;
    }

    public void SetStun(float _time) 
    {
        isStunned = true;
        Invoke(nameof(ReleaseStun), _time);
    }

    public void ReleaseStun()
    {
        isStunned = false;
    }

    public void StairExit(Vector3 direction)
    {
        playerFootRB.linearVelocity = Vector3.zero;
        Vector3 strenght = direction * (jumpForce/2f) + Vector3.up * jumpForce / 2f;
        playerFootRB.AddForce(strenght, ForceMode.VelocityChange);
    }

    public void ResetJumpButton()
    {
        if ( currentJumpFframes >= maxJumpFrames / 1.5) CancelJump();
        currentJumpFframes = maxJumpFrames;
        hasJumped = false;
    }

    public void CancelJump()
    {
        Vector3 ogSpeed = playerFootRB.linearVelocity;
        if(ogSpeed.y > jumpForce * 0.5f)
        {
            ogSpeed.y = jumpForce * 0.5f; //uses original jump force to make the small jump
            playerFootRB.linearVelocity = ogSpeed;
        }
    }

    public bool hasJumped = false;
    public bool hasJumpedCooldown = false;
    public bool slidingJump = false;
    private int maxJumpFrames = 13;
    private int currentJumpFframes = 13;
    public void Jump(bool forceForward = false)
    {
        if (pm.isInteracting) return; //won't jump if it's interacting
        if (!playerFootRB) {
            playerFootRB = GetComponent<Rigidbody>();
        }
        if (pm.isUnderwater) return;
        float targetJumpForce = jumpForce;
        if (isCrouching) targetJumpForce *= 0.5f;
        if (currentJumpFframes == maxJumpFrames)
        {
            if (GetGrounded() || wasOnGround || groundDistance < 0.1f)
            {
                if (isSliding) targetJumpForce = targetJumpForce * groundDot * 0.75f;
                hasJumped = true;
                hasJumpedCooldown = true;
                Invoke(nameof(ResetJumpCooldown), 0.05f);
                if (forceForward) verticalInput = 1f;

                if (isSliding)
                {
                    targetJumpForce *= 0.5f;
                    if (playerFootRB.linearVelocity.y < -2f)
                    {
                        currentJumpFframes = currentJumpFframes/2;
                    }
                    playerFootRB.AddForce(Vector3.up * targetJumpForce, ForceMode.Impulse);
                    Vector3 horSpeed = playerFootRB.linearVelocity;
                    horSpeed.y = 0;
                    playerFootRB.AddForce(horSpeed.normalized * jumpForce / 5f, ForceMode.Impulse);
                    SetStun(0.2f);
                }
                else
                {
                    Vector3 ogSpeed = playerFootRB.linearVelocity;
                    ogSpeed.y = targetJumpForce;
                    playerFootRB.linearVelocity = ogSpeed; //sets vertical speed to zero to make sure jumping feels consistent when not sliding
                                                     //ogSpeed.y = targetJumpForce;
                                                     //playerFootRB.AddForce(Vector3.up * targetJumpForce, ForceMode.Impulse);
                }
                SoundManager.Instance.PlayJumpSFX();
                currentJumpFframes--;
            }
        }
    }

    

    public void ExternalResetJumpCoolDown()
    {
        Invoke(nameof(ResetJumpCooldown), 0.05f);
        
    }


    public void LongJump()
    {
        if (currentJumpFframes > 0 && currentJumpFframes != maxJumpFrames)
        {
            float targetJumpForce = jumpForce;
            if (isCrouching) targetJumpForce *= 0.5f;
            Vector3 ogSpeed = playerFootRB.linearVelocity;
            ogSpeed.y = targetJumpForce;
            playerFootRB.linearVelocity = ogSpeed;
            currentJumpFframes--;
        }
    }

    public void AirDashPhysics()
    {
        currentAirDashTime--;
        targetDirection = airDashDirection.normalized;
        targetDirection *= (moveSpeed * 4f);
        if(targetDirection.y < 0f) targetDirection.y = playerFootRB.linearVelocity.y * 0.5f;
        float moveChange = velChangePace * 8f;
        moveChange = Mathf.Max(0.1f, moveChange);
        Vector3 actualSpeed = playerFootRB.linearVelocity;
        actualSpeed = Vector3.MoveTowards(actualSpeed, targetDirection, moveChange);
        playerFootRB.linearVelocity = actualSpeed;
    }

    public void TriggerAirDash()
    {
        if (pm.isUnderwater) return;
        if (canAirDash && currentAirDashTime <= 0 && currentDoubleJumpAmount > 0)
        {
            if (Mathf.Abs(verticalInput) < 0.1f && Mathf.Abs(horizontalInput) < 0.1f) targetRotation = playerCamera.transform.forward;
            SoundManager.Instance.PlaySoundInternal("jetpack_short_2", this.transform.position);
            targetRotation = Vector3.Cross(Vector3.up, Vector3.Cross(targetRotation.normalized, Vector3.up));
            playerFootRB.linearDamping = 0f;
            targetDirection = new Vector3(targetRotation.x, 0f, targetRotation.z);
            airDashDirection = targetDirection;
            currentAirDashTime = airDashMaxTime;
            currentDoubleJumpAmount--;
        }
    }

    public void DoubleJump()
    {
        if (isOnGround) return;
        if (pm.isUnderwater) return;
        if (currentDoubleJumpAmount > 0)
        {
            hasJumped = true;
            hasJumpedCooldown = true;
            Invoke(nameof(ResetJumpCooldown), 0.05f);
            float targetJumpForce = jumpForce * 0.75f;
            Vector3 ogSpeed = playerFootRB.linearVelocity;
            ogSpeed.y = targetJumpForce;
            playerFootRB.linearVelocity = ogSpeed;
            playerFootRB.AddForce(Vector3.up * jumpForce / 2f * playerFootRB.mass, ForceMode.Impulse);
            SoundManager.Instance.PlaySoundInternal("jetpack_short_2", this.transform.position);
            currentDoubleJumpAmount--;
        }
    }


    public void Swim()
    {
        if (pm.isUnderwater)
        {
            playerFootRB.AddForce(Vector3.up * swinForce, ForceMode.Impulse);
            Vector3 targetWRotation = playerCamera.transform.forward * verticalInput + playerCamera.transform.right * horizontalInput;
            //targetRotation.y = 0f;
            playerFootRB.AddForce(targetWRotation.normalized * swinForce/2f, ForceMode.Impulse);
        }
    }

    public float stepHelperStrength = 1f;
    public void MovementOnGround()
    {
        if (pm.isGrappled) isSliding = false;
        airMovementTime = 0f;
        targetRotation = Vector3.Cross(Vector3.up, Vector3.Cross(targetRotation.normalized, Vector3.up));
        playerFootRB.linearDamping = 0f;
        
        targetDirection = new Vector3(targetRotation.x, 0f, targetRotation.z);
        if (moveUp)
        {
            float directionDot = Vector3.Dot(cameraForwardDirection, targetDirection);
            if (directionDot < 0.25f) moveUp = false;
        }
        
        Vector3 projectedDirection = Vector3.ProjectOnPlane(targetDirection, groundNormal);
        if (!isSliding)
        {
            targetDirection = projectedDirection;
            if (forceGravity)
            {
                playerFootRB.useGravity = true;
            } else
            {
                playerFootRB.useGravity = false;
            }
        } else
        {
            playerFootRB.useGravity = true;
        }

        targetDirection = targetDirection.normalized;
        targetDirection *= (moveSpeed + targetRunSpeed);
        if (isCrouching) targetDirection *= crouchMultiplier;
        targetDirection.y *= 1.25f;
        if (targetDirection.y > 0f) moveToGround = false;
        float moveChange = velChangePace;
        if (isRunning) moveChange *= 2f;
        if (!wasOnGround) moveChange *= 2f;
        if (isOnStorm) moveChange *= onStormControlMultiplier;
        moveChange = Mathf.Max(0.1f, moveChange);
        if (isSliding) moveChange *= 0.75f;
        float currentSpeed = Globals.Instance.HorizontalSpeed(playerFootRB.linearVelocity);
        if(currentSpeed > (moveSpeed + targetRunSpeed)) moveChange *= 0.75f;
        Vector3 actualSpeed = playerFootRB.linearVelocity;
        if (isSliding && wasOnGround) actualSpeed.y -= extraSlidingForce;
        actualSpeed = Vector3.MoveTowards(actualSpeed, targetDirection, moveChange);
        //if (moveUp) actualSpeed.y += stepHelperStrength; //helps with small steps, maybe?
        playerFootRB.linearVelocity = actualSpeed;
        /*Debug.DrawRay(transform.position, targetDirection, Color.yellow, 0.1f);
        Debug.DrawRay(transform.position, actualSpeed, Color.cyan, 0.1f);*/
    }

    public void MovementUnderwater()
    {
        playerFootRB.useGravity = true;
        playerFootRB.AddForce(Physics.gravity * -0.8f);
        playerFootRB.linearDamping = 0f;
        targetDirection = targetRotation.normalized;
        targetDirection *= (moveSpeed + targetRunSpeed);
        float moveChange = velChangePaceWater;
        moveChange = Mathf.Max(0.1f, moveChange);
        Vector3 actualSpeed = playerFootRB.linearVelocity;
        actualSpeed.y *= 0.95f;
        actualSpeed = Vector3.MoveTowards(actualSpeed, targetDirection, moveChange);
        playerFootRB.linearVelocity = actualSpeed;
        //Debug.Log("MovementUnderwater");
    }

    public float airMovementTime = 0f;
    public Vector3 lastAirDirection = Vector3.zero;
    public void MovementAir()
    {
        targetRotation = Vector3.Cross(Vector3.up, Vector3.Cross(targetRotation.normalized, Vector3.up));
        playerFootRB.linearDamping = 0f;
        playerFootRB.useGravity = true;
        float moveChange = velAirChangePace;
        if (isOnStorm) moveChange *= onStormControlMultiplier*2f;
        targetDirection = new Vector3(targetRotation.x, 0f, targetRotation.z);
        targetDirection = targetDirection.normalized;
        targetDirection *= (moveSpeed + targetRunSpeed);        
        Vector3 actualSpeed = playerFootRB.linearVelocity;
        if(actualSpeed.y < -10f)
        {
            actualSpeed.y -= extraSlidingForce*0.5f;
        }
        actualSpeed = Vector3.MoveTowards(actualSpeed, targetDirection, moveChange);
        actualSpeed.y = playerFootRB.linearVelocity.y;
        playerFootRB.linearVelocity = actualSpeed;
        return;
    }

    public float extraSlidingForce = 0.25f;

    public void StillOnGround()
    {
        airMovementTime = 0f;
        playerFootRB.linearDamping = 10f * groundDot;
        //Debug.Log("Stop multiplier " + (1f - groundDot));
        if (groundDot > maxDotForSlide)
        { //only stops if on a good enough plane
            float moveChange = stopPace;
            moveChange = Mathf.Max(0.1f, moveChange);
            if (isStunned) moveChange *= 0.01f;
            if (isOnStorm) {
                moveChange *= onStormControlMultiplier*0.75f;
            } else {
                float currentSpeed = Globals.Instance.HorizontalSpeed(playerFootRB.linearVelocity);
                if (currentSpeed > (moveSpeed + targetRunSpeed))
                {
                    moveChange *= 0.75f;
                } else
                {
                    if (!wasOnGround) moveChange *= 2f;
                }
            }
            
            Vector3 actualSpeed = playerFootRB.linearVelocity;
            actualSpeed = Vector3.MoveTowards(actualSpeed, Vector3.zero, moveChange);
            playerFootRB.linearVelocity = actualSpeed;
            if (actualSpeed.sqrMagnitude < 2f)
            {
                if (forceGravity)
                {
                    playerFootRB.useGravity = true;
                }
                else
                {
                    playerFootRB.useGravity = false;
                }
            }
        } else
        {
            playerFootRB.linearDamping = 0f;
            Vector3 actualSpeed = playerFootRB.linearVelocity;
            if (isSliding && wasOnGround && actualSpeed.y <= -2f) actualSpeed.y -= extraSlidingForce;
            playerFootRB.linearVelocity = actualSpeed;
            playerFootRB.useGravity = true;
        }
    }

    public void StillUnderwater()
    {
        playerFootRB.useGravity = true;
        playerFootRB.linearVelocity = new Vector3(playerFootRB.linearVelocity.x, playerFootRB.linearVelocity.y*0.95f, playerFootRB.linearVelocity.z);
        playerFootRB.AddForce(Physics.gravity * -0.8f);
        playerFootRB.linearDamping = 0.25f;
        //Debug.Log("StillUnderwater");
    }

    public void StillAir()
    {
        airMovementTime = 0f;
        playerFootRB.useGravity = true;
        Vector3 direction = playerFootRB.linearVelocity;
        if (direction.y < -10f)
        {
            direction.y -= extraSlidingForce*0.5f;
        }
        playerFootRB.linearVelocity = direction;
        //Debug.Log("StillAir");
    }


    float targetRunSpeed;
    [HideInInspector]
    public Vector3 targetDirection;
    public Vector3 horizontalSpeed = Vector3.zero;
    private float maxDotForSlide = 0.75f;
    Vector3 targetRotation;
    float originalYSpeed;
    float inputSum;
    float fullSpeed; 
    float simpleDistance;
    Vector3 cameraForwardDirection;

    public void CheckCrouchingSpace()
    {
        if (!isCrouching)
        {
            RaycastHit rayHit;
            if (Physics.Raycast(targetGroundCheckPosition, Vector3.up, out rayHit, 1.69f, layer_mask))
            {
                isCrouching = true;
            }
        }
    }
    bool wasCrouching = false;
    public void CalculateMovement ()
    {
        //pm.isUnderwater = isUnderwater();
        float deadzone = 0.2f;
        groundDot = 0f;
        playerFootRB.linearDamping = 0f;
        groundDot = Mathf.Clamp(Vector3.Dot(groundNormal, Vector3.up), 0f, 1f);
        if (Mathf.Abs(verticalInput) <= deadzone) { verticalInput = 0f; }
        else { verticalInput -= Mathf.Sign(verticalInput) * deadzone;  }
        if (Mathf.Abs(horizontalInput) <= deadzone) { horizontalInput = 0f; } 
        else { horizontalInput -= Mathf.Sign(horizontalInput) * deadzone; }
        originalYSpeed = playerFootRB.linearVelocity.y;
        targetRotation = playerCamera.transform.forward * verticalInput + playerCamera.transform.right * horizontalInput;
        cameraForwardDirection = Vector3.Cross(playerCamera.transform.right, Vector3.up);
        //Debug.DrawRay(transform.position, cameraForwardDirection, Color.cyan, 1f);
        inputSum = Mathf.Abs(verticalInput) + Mathf.Abs(horizontalInput);
        if (playerFootRB.linearVelocity.y <= 0.1f && !hasJumpedCooldown) hasJumped = false;
        isOnGround = GetGrounded();
        targetRunSpeed = 0f;
        horizontalSpeed = new Vector3(Mathf.Abs(playerFootRB.linearVelocity.x), 0f, Mathf.Abs(playerFootRB.linearVelocity.z));
        fullSpeed = Mathf.Abs(playerFootRB.linearVelocity.y) + horizontalSpeed.x + horizontalSpeed.y;
        if (isRunning) targetRunSpeed = runSpeed * (Mathf.Min(Mathf.Max(0f, verticalInput) + 0.25f, 1f));
        simpleDistance = Mathf.Min(groundDistance, 1f);
        float actualSpeed = playerFootRB.linearVelocity.magnitude;
        bool originalGroundStatus = isOnGround;
        if (forceOnAir)
        {
            isOnGround = false;
        }

        CalcCrouchState();
        
        float dotForSlideRain = maxDotForSlide;
        if (isOnStorm) dotForSlideRain -= 0.1f;
        if (groundDot <= dotForSlideRain && isOnGround && !pm.isUnderwater && playerFootRB.linearVelocity.y <= -0.5f) {
            isSliding = true; //moves the player downwards
        }
        if (pm.isGrappled) isSliding = false;
        if (isOnGround)
        {
            currentAirDashTime = 0;
            if (actualSpeed > (moveSpeed + targetRunSpeed + 3f)) isSliding = true;
        }
        if (pm.isGrappled) isSliding = false;
        if (pm.isUnderwater) isSliding = false;
        if (isSliding && wasOnGround && isCrouching)
        {
            isCrouching = false;
            CheckCrouchingSpace();
        }
        if (inputSum > 0f) //is receiving move input
        {
            if (pm.isUnderwater) {
                MovementUnderwater();
            } else {
                if (isOnGround) { 
                    MovementOnGround();
                } else {
                    MovementAir();
                    if (wasOnGround)
                    {
                        RampFlightCalc();
                    }
                }
                if (moveUp)
                {
                    MoveStepUp();
                } else
                {
                    if (moveToGround)
                    {
                        CheckMoveToGround();
                    }
                }
            }
        } else { //is still
            if (pm.isUnderwater) {
                StillUnderwater();
            } else {
                if (isOnGround) {
                    StillOnGround();
                } else {
                    StillAir();  //MovementAir();
                }
            }
        }
        
        if (!isOnGround && currentAirDashTime > 0)
        {
            AirDashPhysics();
        }
        if (pm.isOnPlatform) playerFootRB.useGravity = false;
        isOnGround = originalGroundStatus;
        wasCrouching = isCrouching;
        return;
    }

    private float standingHeight = 1.7f;
    private float crouchHeight = 1f;
    public float crouchAirOffset = 0.35f;
    void CalcCrouchState()
    {
        if (isCrouching)
        {
            playerCapsule.height = crouchHeight;
            playerCapsule.center = new Vector3(0f, crouchHeight/2f, 0f);
            if (!wasCrouching && !isOnGround) //offset for airjump so you 'bend your knees'
            {
                Vector3 targetPos = transform.position;
                transform.position = targetPos + Vector3.up * (crouchAirOffset);
            }
        }
        else
        {
            playerCapsule.height = standingHeight;
            playerCapsule.center = new Vector3(0f, standingHeight/2f, 0f); //was 0.85f
            if (wasCrouching && !isOnGround) //offset for airjump so you 'bend your knees'
            {
                Vector3 targetPos = transform.position;
                transform.position = targetPos - Vector3.up * (crouchAirOffset);
            }
        }
    }

    void RampFlightCalc()
    {
        //Debug.Log("RAMPOU NESSA MERDA");
        if (!hasJumped)
        {
            Vector3 newVel = playerFootRB.linearVelocity;
            if (newVel.y > 0f)
            {
                newVel.y *= 0.5f;
            }
            playerFootRB.linearVelocity = newVel;
        }
    }

    public bool isUnderwater()
    {
        return false;
    }

    public float gravityCancelMultiplier = -0.5f;

    public void FakeForward()
    {
        Start();
        verticalInput = 0.25f;
        CalculateMovement();
    }

    public void MoveStepUp()
    {
        Debug.Log("move step up");
        float targetY = transform.position.y;
        moveUpTargetPos = transform.position;
        moveUpTargetPos.y = targetY;
        moveUpTargetPos = (moveUpTargetPos + transform.position) / 2f;
        transform.position = moveUpTargetPos;
        playerFootRB.MovePosition(moveUpTargetPos);
    }

    public void CheckMoveToGround()
    {
        /*if (Input.GetKey(KeyCode.LeftShift)) //DEBUG
            {
                return;
            }
        */

        //playerFootRB.useGravity = true;
        if ( (isSliding || !pm.hasInitializedControl || pm.isOnPlatform || hasJumped || !wasOnGround || pm.isUnderwater)) return;
        Vector3 pvel = playerFootRB.linearVelocity;
        if (pvel.y > 0f) pvel.y *= 0.75f;
        Vector3 targetPos = this.transform.position;
        if (Mathf.Abs(targetPos.y - targetGroundY) < 0.05f) return;
        targetPos.y = (targetPos.y*2f + targetGroundY) / 3f;
        this.transform.position = targetPos;
        playerFootRB.MovePosition(targetPos);
        //isOnGround = true;
        playerFootRB.linearVelocity = pvel;
        //playerFootRB.AddForce(Vector3.up*-1f);
    }

    private void ResetJumpCooldown()
    {
        hasJumpedCooldown = false;
    }

    public void ThrowPlayer(Vector3 origin, float force)
    {
        Vector3 TargetForce = (this.transform.position - origin);
        TargetForce.y = 0;
        TargetForce = TargetForce.normalized * (force / 8f);
        if (playerFootRB.linearVelocity.y <= 0f) TargetForce.y += 2f; //throw the player up if it's not going up
        TargetForce *= playerFootRB.mass;
        playerFootRB.AddForce(TargetForce, ForceMode.Impulse);
    }

    private Vector3 previousGroundNormal = Vector3.up;
    public int framesOnGround = 0;
    public float groundDistance = 0f;
    public float maxGroundDistance = 0.1f;
    private bool moveToGround = false;
    private bool moveUp = false;
    Vector3 moveUpTargetPos;
    private float targetGroundY = 0f;
    Vector3 targetGroundCheckPosition;
    float footCheckRadius;
    int layer_mask;
    int layer_mask_move_up;
    bool forceGravity = false;

    public void CheckGroundForced()
    {
        hasCheckedGround = false;
        isOnGround = GetGrounded();
    }

    
    public bool GetGrounded()
    {
        if (hasCheckedGround) return isOnGround;
        if(isOnGround != wasOnGround)
        {
            //Debug.Log("is on ground? " + isOnGround + " time: " + Time.frameCount);
        }
        wasOnGround = isOnGround;
        if (pm.isGrappled)
        {
            isOnGround = false;
            return false;
        }
        isSliding = false;
        forceFootStep = false;
        hasCheckedGround = true;
        forceGravity = false;
/*        if (hasJumped)
        {
            isOnGround = false;
            return isOnGround;
        }*/
        if (pm.isOnPlatform) {
            isOnGround = true;
            previousGroundNormal = Vector3.up;
            groundNormal = Vector3.up;
            return isOnGround;
        };
        previousGroundNormal = groundNormal;
        //RaycastHit hit;
        RaycastHit rayHit;
        RaycastHit forwardRayHit;
        
        // Does the ray intersect any objects excluding the player layer
        //footCheckRadius = 0.25f; //this value has to be the same as the player foot
        //float targetOffsetAmount = 0.01f;
        targetGroundCheckPosition = this.transform.position + (Vector3.up * (footCheckRadius*0.075f + footCheckRadius/2f));
        forwardGroundCheck = targetGroundCheckPosition;
        isOnGround = false;
        groundNormal = Vector3.down;
        moveToGround = false;
        moveUp = false;
        groundDistance = 20f;
        Vector3 forwardGroundCheckPos = (targetGroundCheckPosition + cameraForwardDirection * footCheckRadius) + Vector3.up*0.5f;
        //Debug.DrawRay(targetPosition, -Vector3.up * targetOffsetAmount, Color.red, 0.01f);
        if (Physics.Raycast(targetGroundCheckPosition, -Vector3.up, out rayHit, 2.0f, layer_mask))
        {
            groundNormal = rayHit.normal;
            groundDistance = Mathf.Max(0f, this.transform.position.y - rayHit.point.y);
/*            if (groundDistance < maxGroundDistance * 3f) {
                groundDistance = groundDistance / 3f; //make code to slow ascent as well
            }*/
            if (groundDistance > 0f && groundDistance < maxGroundDistance)
            {
                moveToGround = true;
            }
            //Debug.Log(groundDistance + " / " + moveToGround);
        }
        //Debug.Log(groundDistance);
        if (moveToGround && !hasJumped) //experimental
        {
            targetGroundY = rayHit.point.y;
        }
        Vector3 forwardGroundNormal = groundNormal;
        if (Physics.Raycast(forwardGroundCheckPos, -Vector3.up, out forwardRayHit, 0.5f, layer_mask_move_up))
        {
            float nGroundDistance = this.transform.position.y - forwardRayHit.point.y;
            if(nGroundDistance < 0f)
            {
                //move player slightly up
                //targetGroundY = forwardRayHit.point.y;
                forwardGroundNormal = forwardRayHit.normal;
                float forwardHitNormal = Vector3.Dot(forwardGroundNormal, Vector3.up);
                if (forwardHitNormal > maxDotForSlide)
                {
                    moveUpTargetPos = transform.position;
                    moveUpTargetPos.y -= nGroundDistance;
                    targetGroundY = forwardRayHit.point.y;
                    moveUp = true;
                }
            }
            
        }
        
        //Debug.DrawRay(targetPosition + Vector3.up * radius, -Vector3.up * groundCheckDistance, Color.cyan, 1f);
        //Debug.DrawRay(targetGroundCheckPosition, Vector3.up * -footCheckRadius, Color.red, 1f);
        if (Physics.CheckSphere(targetGroundCheckPosition, footCheckRadius*0.9f, layer_mask, QueryTriggerInteraction.Ignore)) //tighter, longer check
        {
            //targetGroundY = rayHit.point.y;
            if (!hasJumped)
            {
                isOnGround = true;
                forceFootStep = true;
            }
            //Debug.DrawRay(hit.point, Vector3.up*0.25f, Color.grey, 0.01f);
        }

        if (groundDistance >= maxGroundDistance * 0.5f)
        {
            if(isOnGround && playerFootRB.linearVelocity.y > 0f)
            {
                Vector3 speed = playerFootRB.linearVelocity;
                speed.y *= 0.5f;
                playerFootRB.linearVelocity = speed;
            }
            forceGravity = true;
        }

        if (isOnGround && !isSliding)
        {
            currentDoubleJumpAmount = maxDoubleJumpAmount;
        }
        groundNormal = (previousGroundNormal + groundNormal) / 2f;
        return isOnGround;
    }

}
