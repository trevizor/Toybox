using Rewired;
using UnityEngine;

public enum PlayerState
{
    DEFAULT,
    GRABBED
}

public class SideScrollerPlayer : MonoBehaviour
{
    public BoxCollider boxCollider;
    public Rigidbody rBody;
    public float walkSpeed = 4f;
    public float runSpeed = 5f;
    public float gravityChangeAmount = 0.3f;
    public float groundControlAmount = 0.4f;
    public float airControlAmount = 0.3f;
    public float fallSpeed = -6f;
    public Camera mainCamera;
    private Player player;
    public float horizontalDirection = 1f;
    float grabDistanceCheck = 0f;
    float grabCheckHeightDiff = 0f;
    public Transform lookTarget;
    public Transform CameraPivot;
    public Transform CameraTargetPosition;
    Vector3 previousSpeed = Vector3.zero;
    public float groundCheckDistance = 0.05f;
    public PlayerState currentState = PlayerState.DEFAULT;
    void Start()
    {
        wasOnGround = true;
        layerMask = LayerMask.GetMask("Ground", "Default");
        rBody = GetComponent<Rigidbody>();
        if (!rBody) rBody = gameObject.AddComponent<Rigidbody>();
        rBody.constraints = RigidbodyConstraints.FreezeRotation;
        rBody.useGravity = false;
        groundChecks = new Vector3[3];
        groundChecks[0] = new Vector3(0f, -groundCheckDistance*0.25f, 0f);
        groundChecks[1] = new Vector3(-boxCollider.size.x * 0.5f + 0.001f, groundCheckDistance * 0.25f, 0f);
        groundChecks[2] = new Vector3(boxCollider.size.x * 0.5f - 0.001f, groundCheckDistance * 0.25f, 0f);
        grabDistanceCheck = boxCollider.size.x + 0.05f;
        grabCheckHeightDiff = boxCollider.size.y - 0.1f;
        rBody.linearVelocity = Vector3.down * jumpSpeed;
    }

    private void Awake()
    {
        player = ReInput.players.GetPlayer(0);
    }

    float vertical = 0f;
    float horizontal = 0f;
    float lookX = 0f;
    bool isHoldingJump = false;
    // Update is called once per frame
    void Update()
    {
        vertical = player.GetAxis("Vertical");
        horizontal = player.GetAxis("Horizontal");

        isHoldingJump = player.GetButton("Jump");
        if (player.GetButtonDown("Jump"))
        {
            if (isOnGround || wasOnGround || currentState == PlayerState.GRABBED) Jump();
        }
        if (currentState != PlayerState.GRABBED && player.GetButtonUp("Jump"))
        {
            CancelJump();
        }
    }

    bool ShouldGrab()
    {
        if (rBody.linearVelocity.y > 0f) return false;
        Vector3 grabCheck = transform.position;
        grabCheck.x += grabDistanceCheck * horizontalDirection;
        grabCheck.y += grabCheckHeightDiff;
        Debug.DrawRay(grabCheck, Vector3.down * groundCheckDistance, Color.blue, 1f);
        if (Physics.Raycast(grabCheck, Vector3.down, groundCheckDistance, layerMask, QueryTriggerInteraction.Ignore))
        {
            return true;
        }
        return false;
    }

    void Jump()
    {
        currentState = PlayerState.DEFAULT;
        targetSpeed = rBody.linearVelocity;
        targetSpeed.y = jumpSpeed;
        previousSpeed.y = jumpSpeed;
        isOnGround = false;
        wasOnGround = false;
        rBody.linearVelocity = targetSpeed;
    }

    void CancelJump()
    {
        if (rBody.linearVelocity.y > 0f)
        {
            targetSpeed = rBody.linearVelocity;
            targetSpeed.y *= 0.5f;
            rBody.linearVelocity = targetSpeed;
            previousSpeed = targetSpeed;
        }
    }

    Vector3[] groundChecks;
    Vector3 targetRotation;
    Vector3 targetSpeed;
    public float speed = 10f;
    public float speedChange = 0.7f;
    public float currentSpeed = 0f;
    public float jumpSpeed = 15f;
    public bool isOnGround = false;
    public bool wasOnGround = false;
    int layerMask;

    void ForceSlowFall()
    {
        targetSpeed = rBody.linearVelocity;
        targetSpeed.y = jumpSpeed * -0.05f;
        rBody.linearVelocity = targetSpeed;
        previousSpeed = rBody.linearVelocity;
    }

    public bool GetGrounded()
    {
        RaycastHit hit;
        foreach (Vector3 check in groundChecks)
        {
            if (Physics.Raycast(transform.position + check, Vector3.down, out hit, groundCheckDistance, layerMask, QueryTriggerInteraction.Ignore))
            {
                if (transform.position.y < hit.point.y)
                {
                    Vector3 targetPos = transform.position;
                    targetPos.y = hit.point.y;
                    transform.position = targetPos;
                }
                return true;
            }
        }
        if (rBody.linearVelocity.y == 0f)
        {
            ForceSlowFall();
            return true;
        }
        return false;
    }

    private void OnCollisionEnter(Collision collision)
    {
        rBody.linearVelocity = previousSpeed;
    }

    void MovementCalc()
    {
        Vector3 currentSpeed = rBody.linearVelocity;
        isGrabbed = false;
        targetSpeed = Vector3.zero;
        float controlAmount = groundControlAmount;
        isOnGround = GetGrounded();
        targetSpeed.y = rBody.linearVelocity.y;
        if (!isOnGround)
        {
            targetSpeed.x = rBody.linearVelocity.x;
            controlAmount = airControlAmount;
            targetSpeed.y = fallSpeed;
        }

        if (Mathf.Abs(horizontal) > 0.1f)
        {
            targetSpeed.x = horizontal * walkSpeed;
            horizontalDirection = 1f;
            if (horizontal < 0f) horizontalDirection = -1f;
            if (!isOnGround)
            {
                if (ShouldGrab())
                {
                    isGrabbed = true;
                    currentState = PlayerState.GRABBED;
                }
            }
        }
        targetSpeed.y = Mathf.MoveTowards(currentSpeed.y, targetSpeed.y, gravityChangeAmount);
        targetSpeed.x = Mathf.MoveTowards(currentSpeed.x, targetSpeed.x, controlAmount * 0.5f);
        if (isGrabbed)
        {
            targetSpeed = rBody.linearVelocity;
            targetSpeed.y = 0f;
        }
        rBody.linearVelocity = targetSpeed;
        previousSpeed = rBody.linearVelocity;
        wasOnGround = isOnGround;
    }

    void GrabbedCalc()
    {
        targetSpeed = rBody.linearVelocity;
        targetSpeed.y = 0f;
        if (Mathf.Abs(horizontal) > 0.5f) {
            if(Mathf.Sign(horizontal) != Mathf.Sign(horizontalDirection))
            {
                isGrabbed = false;
                targetSpeed.x = horizontal * walkSpeed;
                targetSpeed.y = fallSpeed * 0.25f;
                previousSpeed = targetSpeed;
                currentState = PlayerState.DEFAULT;
            }
        }
        rBody.linearVelocity = targetSpeed;
    }
    
    private void FixedUpdate()
    {
        switch (currentState)
        {
            case PlayerState.GRABBED:
                GrabbedCalc();
                break;
            default:
                MovementCalc();
                break;
        }
    }

    bool isGrabbed = false;
}
