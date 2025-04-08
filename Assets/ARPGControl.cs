using Rewired;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerSphere : MonoBehaviour //test script for stuff
{
    public Camera mainCamera;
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
    // Update is called once per frame
    void Update()
    {
        vertical = player.GetAxis("Vertical");
        horizontal = player.GetAxis("Horizontal");
        acceleration = player.GetButton("Action") ? 1f : 0f;
    }




    Vector3 targetRotation;
    Vector3 targetSpeed;
    public float speed = 10f;
    public float speedChange = 0.7f;
    public float currentSpeed = 0f;



    private void FixedUpdate()
    {
        targetRotation = mainCamera.transform.forward * vertical + mainCamera.transform.right * horizontal;
        targetRotation = Vector3.Cross(Vector3.up, Vector3.Cross(targetRotation.normalized, Vector3.up));
        Vector3 targetSpeed = Vector3.zero;
        float changeRate = speedChange;
            
        if (targetRotation.magnitude > 0.1f)
        {
            targetSpeed.y = rBody.linearVelocity.y;
            targetSpeed = targetRotation.normalized * speed;
        }
        else
        {
            targetSpeed.y = rBody.linearVelocity.y;
            changeRate *= 0.75f;
        }

        targetSpeed = Vector3.MoveTowards(rBody.linearVelocity, targetSpeed, changeRate);
        rBody.linearVelocity = targetSpeed;
        if (Mathf.Abs(rBody.linearVelocity.y) <= 0.1f) rBody.AddForce(Physics.gravity * -0.9f); //cancel part of gravity when slow
    }

}
