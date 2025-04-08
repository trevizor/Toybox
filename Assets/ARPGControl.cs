using Rewired;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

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
    // Update is called once per frame
    void Update()
    {
        vertical = player.GetAxis("Vertical");
        horizontal = player.GetAxis("Horizontal");
        if (player.GetButtonDown("Jump")) {
            if (isOnGround || wasOnGround) Jump();
        }
        if (player.GetButtonDown("MainMenu"))
        {
            SceneManager.LoadScene("MainMenu");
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


    private void FixedUpdate()
    {
        targetRotation = mainCamera.transform.forward * vertical + mainCamera.transform.right * horizontal;
        targetRotation = Vector3.Cross(Vector3.up, Vector3.Cross(targetRotation.normalized, Vector3.up));
        Vector3 targetSpeed = Vector3.zero;
        float changeRate = speedChange;
        
        isOnGround = GetGrounded();
        Debug.Log(isOnGround);
        if (targetRotation.magnitude > 0.1f)
        {
            targetSpeed = targetRotation.normalized * speed;
        }
        else
        {
            changeRate *= 0.75f;
        }
        targetSpeed.y = rBody.linearVelocity.y;
        targetSpeed = Vector3.MoveTowards(rBody.linearVelocity, targetSpeed, changeRate);
        rBody.linearVelocity = targetSpeed;
        if (Mathf.Abs(rBody.linearVelocity.y) <= 0.1f)
        {
            rBody.AddForce(Physics.gravity * -0.8f); //cancel part of gravity when slow
        } else
        {
            if(rBody.linearVelocity.y > 0) rBody.AddForce(Physics.gravity * -0.2f); //cancel part of gravity when slow
        }
        wasOnGround = isOnGround;
    }

}
