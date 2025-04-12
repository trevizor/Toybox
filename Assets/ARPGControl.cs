using Rewired;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ARPGControl : MonoBehaviour //test script for stuff
{
    public Camera mainCamera;
    private Player player;
    Rigidbody rBody;
    public Transform lookTarget;
    public Transform CameraPivot;
    public Transform CameraTargetPosition;
    // Start is called before the first frame update
    void Start()
    {
        if(!mainCamera) mainCamera = Camera.main;
        mainCamera.transform.position = CameraTargetPosition.position;
        RenderSettings.fogStartDistance = -1f;
        RenderSettings.fogEndDistance = mainCamera.farClipPlane - mainCamera.nearClipPlane;
        RenderSettings.fogColor = mainCamera.backgroundColor;
        RenderSettings.fogMode = FogMode.Linear;
        rBody = GetComponent<Rigidbody>();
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
        
        //lookX = player.GetAxis("HorizontalLook");
        //lookX += Input.GetAxis("Mouse X") * 0.25f; //uses mouse raw input 

        isHoldingJump = player.GetButton("Jump");
        if (player.GetButtonDown("Jump")) {
            if (isOnGround || wasOnGround) Jump();
        }
        if (player.GetButtonDown("MainMenu"))
        {
            SceneManager.LoadScene("ARPGDemo");
        }
    }


    void Jump()
    {
        Vector3 targetSpeed = rBody.linearVelocity;
        targetSpeed.y = jumpSpeed;
        isOnGround = false;
        wasOnGround = false;
        rBody.linearVelocity = targetSpeed;
    }

    Vector3 targetRotation;
    Vector3 targetSpeed;
    public float speed = 10f;
    public float speedChange = 0.7f;
    public float currentSpeed = 0f;
    public float jumpSpeed = 15f;
    public bool isOnGround = false;
    public bool wasOnGround = false;


    public bool GetGrounded()
    {
        RaycastHit[] hits;
        hits = Physics.BoxCastAll(transform.position, Vector3.one, Vector3.down, Quaternion.identity, 0.1f);
        if(hits.Length > 0)
        {
            for (int i = 0; i<hits.Length; i++)
            {
                if(hits[i].collider.gameObject != this.gameObject) return true;
            }
        } else
        {
            return false;
        }
        return false;
    }


    public void LateUpdate()
    {
        lastSpeed = rBody.linearVelocity;
    }

    private void OnCollisionEnter(Collision collision)
    {
        rBody.linearVelocity = (lastSpeed + rBody.linearVelocity) / 2f;
        lastSpeed = rBody.linearVelocity;
    }

    public Vector3 lastSpeed = Vector3.zero;
    public float SpeedCameraInfluence = 1f;

    private void FixedUpdate()
    {
        targetRotation = mainCamera.transform.forward * vertical + mainCamera.transform.right * horizontal;
        targetRotation = Vector3.Cross(Vector3.up, Vector3.Cross(targetRotation.normalized, Vector3.up));
        Vector3 targetSpeed = Vector3.zero;
        float changeRate = speedChange;
        CameraPivot.localEulerAngles += new Vector3(0f, lookX, 0f);
        isOnGround = GetGrounded();
        Vector3 targetCameraRefPosition = transform.position;
        if (targetRotation.magnitude > 0.1f)
        {
            targetSpeed = targetRotation.normalized * speed;
            targetCameraRefPosition = transform.position + rBody.linearVelocity * SpeedCameraInfluence;
        }
        else
        {
            if (!isOnGround)
            {
                targetSpeed = rBody.linearVelocity;
                targetCameraRefPosition = transform.position + rBody.linearVelocity * SpeedCameraInfluence;
            }
            changeRate *= 0.75f;
        }

        lookTarget.position = (lookTarget.position*100f + targetCameraRefPosition)/101f;
        if (!isOnGround) changeRate *= 0.25f;


        targetSpeed.y = rBody.linearVelocity.y;
        targetSpeed = Vector3.MoveTowards(rBody.linearVelocity, targetSpeed, changeRate);
        rBody.linearVelocity = targetSpeed;
        float absYspeed = Mathf.Abs(rBody.linearVelocity.y);
        float minYSpeedToFloat = 0.05f;
        if (absYspeed <= minYSpeedToFloat)
        {
            rBody.AddForce(Physics.gravity * -0.75f * (absYspeed / minYSpeedToFloat)); //cancel part of gravity when top of the arch
        } else
        {
            if (rBody.linearVelocity.y > 0 && isHoldingJump && !isOnGround)
            {
                rBody.AddForce(Physics.gravity * -0.25f); //cancel part of gravity when holding jump button
            } else
            {
                rBody.AddForce(Physics.gravity * 0.6f);
            }
        }

        wasOnGround = isOnGround;
    }

}
