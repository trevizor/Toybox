using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SyncWithTransform : MonoBehaviour
{
    public Transform targetTransform;
    public float delay = 0.5f;
    public bool OnlyRotation = true;
    public bool horizontalOnly = false;
    public bool IgnoreRotation = false;
    public bool removeParent = false;
    private Vector3 lastPosition;
    private Quaternion lastRotation;

    private float originalY = 0f;
    // Start is called before the first frame update
    void Start()
    {
        originalY = transform.position.y;
        lastPosition = targetTransform.position;
        lastRotation = targetTransform.rotation;
        //transform.parent = null;
        if (removeParent) transform.parent = null;
    }

    // Update is called once per frame
    void LateUpdate()
    {
        if (!OnlyRotation)
        {
            //transform.position = Vector3.Lerp(targetTransform.position, lastPosition, delay);
            Vector3 targetPos = targetTransform.transform.position;
            
            if (horizontalOnly)
            {
                targetPos.y = originalY;
            }

            this.transform.position = targetPos;
        }
        if (!IgnoreRotation)
        {
            transform.rotation = Quaternion.Lerp(targetTransform.rotation, lastRotation, delay);
        }
        
        //transform.rotation = targetTransform.rotation;

        //transform.eulerAngles = targetTransform.eulerAngles;
        //transform.position = Vector3.Lerp(targetTransform.position, lastPosition, delay);

        lastRotation = transform.rotation;
        lastPosition = this.transform.position;
    }
}
