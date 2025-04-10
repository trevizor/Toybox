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
    private void FixedUpdate()
    {
        
        this.transform.position = (this.transform.position* delayAmount + targetPosition.position)/ (delayAmount+1f);
    }
    // Update is called once per frame
    void LateUpdate()
    {
        transform.LookAt(targetLookAt);
    }
}
