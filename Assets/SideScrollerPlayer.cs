using Rewired;
using UnityEngine;

public class SideScrollerPlayer : MonoBehaviour
{
    public BoxCollider boxCollider;
    public Rigidbody rBody;
    public float walkSpeed = 4f;
    public float runSpeed = 5f;
    public float groundControlAmount = 0.4f;
    public float airControlAmount = 0.3f;
    public float fallSpeed = -6f;
    public Camera mainCamera;
    private Player player;
    
    public Transform lookTarget;
    public Transform CameraPivot;
    public Transform CameraTargetPosition;
    Vector3 previousSpeed = Vector3.zero;
    float groundCheckDistance = 0.1f;
    void Start()
    {
        layerMask = LayerMask.GetMask("Ground", "Default");
        rBody = GetComponent<Rigidbody>();
        if (!rBody) rBody = gameObject.AddComponent<Rigidbody>();
        rBody.constraints = RigidbodyConstraints.FreezeRotation;
        rBody.useGravity = false;
        groundChecks = new Vector3[3];
        groundChecks[0] = new Vector3(0f, -groundCheckDistance*0.25f, 0f);
        groundChecks[1] = new Vector3(-boxCollider.size.x * 0.5f + 0.01f, groundCheckDistance * 0.25f, 0f);
        groundChecks[2] = new Vector3(boxCollider.size.x * 0.5f - 0.01f, groundCheckDistance * 0.25f, 0f);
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
            if (isOnGround || wasOnGround) Jump();
        }
    }


    void Jump()
    {
        Vector3 targetSpeed = rBody.linearVelocity;
        targetSpeed.y = jumpSpeed;
        previousSpeed.y = jumpSpeed;
        isOnGround = false;
        wasOnGround = false;
        rBody.linearVelocity = targetSpeed;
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

    public bool GetGrounded()
    {
        foreach (Vector3 check in groundChecks)
        {
            if (Physics.Raycast(transform.position + check, Vector3.down, groundCheckDistance, layerMask, QueryTriggerInteraction.Ignore))
            {
                return true;
            }
        }
        
        return false;
    }

    private void OnCollisionEnter(Collision collision)
    {
        rBody.linearVelocity = (previousSpeed + rBody.linearVelocity) / 2f;
        previousSpeed = rBody.linearVelocity;
    }

    
    private void FixedUpdate()
    {
        rBody.linearVelocity = (rBody.linearVelocity + previousSpeed) / 2f;
        Vector3 targetSpeed = Vector3.zero;
        float controlAmount = groundControlAmount;
        isOnGround = GetGrounded();
        targetSpeed.y = rBody.linearVelocity.y;
        if (!isOnGround)
        {
            targetSpeed.x = rBody.linearVelocity.x;
            controlAmount = airControlAmount;
            targetSpeed.y = fallSpeed;
        }

        if(Mathf.Abs(horizontal) > 0.1f){
            targetSpeed.x = horizontal * walkSpeed;
        }
        rBody.linearVelocity = Vector3.MoveTowards(rBody.linearVelocity, targetSpeed, controlAmount);
        previousSpeed = rBody.linearVelocity;
        wasOnGround = isOnGround;
    }
}
