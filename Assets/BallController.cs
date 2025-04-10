using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BallController : MonoBehaviour
{
    public float speed = 5f;
    public Vector3 anchorPoint = Vector3.zero;
    public float maxDistance = 5f;

    private float horizontal;
    private float vertical;
    private Rigidbody rBody;
    [SerializeField] private float currentDist;


    private void Start()
    {
        rBody = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        horizontal = Input.GetAxis("Horizontal");
        vertical = Input.GetAxis("Vertical");
        Vector3 move = Vector3.zero;
        move.x = horizontal;
        move.z = vertical;
        move = move.normalized;


        Vector3 forceToApply = move * speed;
        rBody.AddForce(forceToApply, ForceMode.VelocityChange);

        Vector3 diference = anchorPoint - transform.position;
        Debug.DrawRay(transform.position, diference, Color.green);
        currentDist = diference.magnitude;
        
        Vector3 curVel = rBody.linearVelocity;
        float v = Vector3.Dot(diference.normalized, curVel);

        if(currentDist >= maxDistance)
        {
            if(v <= 0)
            {
                forceToApply = (-v * diference.normalized);
                rBody.AddForce(forceToApply, ForceMode.VelocityChange);
            }
            rBody.transform.position = anchorPoint + (diference.normalized * -maxDistance);
            Debug.DrawLine(transform.position, transform.position + forceToApply, Color.red);
        }
        else
        {
            Debug.DrawLine(transform.position, transform.position + forceToApply, Color.white);
        }
    }

}
