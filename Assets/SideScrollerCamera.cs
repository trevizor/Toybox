using UnityEngine;

public class SideScrollerCamera : MonoBehaviour
{
    public Transform target;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        Vector3 targetPos = this.transform.position;
        targetPos.x = target.position.x;
        targetPos.y = target.position.y;
        this.transform.position = targetPos;
    }
}
