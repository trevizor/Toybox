using Rewired;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AirPlane : MonoBehaviour //test script for stuff
{
    public Camera mainCamera;
    public Vector3 anchorPoint = Vector3.zero;
    public Transform frontPoint;
    private Player player;
    Rigidbody rBody;
    // Start is called before the first frame update
    void Start()
    {
        if(!mainCamera) mainCamera = Camera.main;
        rBody = GetComponent<Rigidbody>();
    }

    private void Awake()
    {
        player = ReInput.players.GetPlayer(0);
    }
    float vertical = 0f;
    float horizontal = 0f;
    float acceleration = 0f;
    bool shudderLeft = false;
    bool shudderRight = false;
    // Update is called once per frame
    void Update()
    {
        vertical = player.GetAxis("Vertical");
        horizontal = player.GetAxis("Horizontal");
        acceleration = player.GetButton("Action") ? 1f : 0f;
        if (acceleration == 0)
        {
            acceleration = player.GetButton("Jump") ? 1f : 0f;
        }
        shudderRight = player.GetButton("ShudderRight");
        shudderLeft = player.GetButton("ShudderLeft");


        if (player.GetButtonDown("MainMenu"))
        {
            SceneManager.LoadScene("MainMenu");
        }
    }




    Vector3 targetRotation;
    Vector3 targetSpeed;
    public float currentDist = 0f;
    public float speed = 40f;
    public float speedChange = 0.25f;
    public float currentSpeed = 0f;

    private void FixedUpdate() //plane test
    {
        float rotateMultiplier = 0.9f;
        if (acceleration == 0f) rotateMultiplier = 1.25f;
        Vector3 targetTorque = transform.forward * horizontal * -2f * rotateMultiplier;
        targetTorque += transform.right * vertical * 1.5f * rotateMultiplier;
        if (shudderLeft) targetTorque += transform.up * -0.25f * rotateMultiplier;
        if (shudderRight) targetTorque += transform.up * 0.25f * rotateMultiplier;
        rBody.angularVelocity = Vector3.MoveTowards(rBody.angularVelocity, targetTorque, 0.05f);

        currentSpeed = rBody.linearVelocity.magnitude;
        float targetVelocity = Mathf.Max(speed, currentSpeed);
        targetVelocity = (targetVelocity*3f + speed) / 4f;
        Vector3 targetSpeed = currentSpeed * transform.forward * 0.95f;
        float targetSpeedChange = speedChange*0.25f;
        if (shudderLeft && shudderRight)
        {
            targetSpeedChange = speedChange * 4f;
            acceleration = 0f;
        }
        if (acceleration > 0f)
        {
            targetSpeed = transform.forward * targetVelocity * acceleration;
            targetSpeedChange = speedChange;
        } else
        {
            targetSpeed.y = rBody.linearVelocity.y;
        }
        
        targetSpeed = Vector3.MoveTowards(rBody.linearVelocity, targetSpeed, targetSpeedChange);
        rBody.linearVelocity = targetSpeed;
        Vector3 horSpeed = rBody.linearVelocity;
        horSpeed.y = 0f;
        //gravity cancel for speed (must take in consideration only horizontal speed;
        float horDot = Vector3.Dot(transform.forward, horSpeed.normalized);
        horDot = Mathf.Clamp01(horDot);
        
        float speedToFly = speed*1f;
        float gravityMult = Mathf.Clamp(currentSpeed * horDot / speedToFly, 0f, 1.1f);
        float gravityCancel = -1f * gravityMult;
        Debug.Log(gravityMult);
        Debug.DrawRay(transform.position, gravityCancel * Physics.gravity);
        rBody.AddForce(Physics.gravity * gravityCancel);
        frontPoint.transform.position = transform.position + transform.forward * 15f * (currentSpeed / (speed / 2f));
        //rBody.AddForce(Physics.gravity * -1f);
    }
}
