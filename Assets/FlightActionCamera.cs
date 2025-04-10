using UnityEngine;

public class FlightActionCamera : MonoBehaviour
{

    public Transform targetPosition;
    public Transform targetLookAt;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    public int delayAmount = 10;
    public int rotateDelayAmount = 0;
    private void FixedUpdate()
    {
        
        this.transform.position = (this.transform.position* delayAmount + targetPosition.position)/ (delayAmount+1f);
    }
    // Update is called once per frame
    void LateUpdate()
    {
        Vector3 originalRotation = transform.localEulerAngles;
        transform.LookAt(targetLookAt);
        if(rotateDelayAmount > 0)
        {
            transform.localEulerAngles = ((originalRotation * rotateDelayAmount) + transform.localEulerAngles) / (rotateDelayAmount + 1);
        }
        
    }
}
