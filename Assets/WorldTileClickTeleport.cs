using UnityEngine;
using UnityEngine.EventSystems;

public class WorldTileClickTeleport : MonoBehaviour, IPointerDownHandler
{
    public int targetX = 0;
    public int targetY = 0;
    private void Start()
    {
        AddPhysics2DRaycaster();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        Debug.Log("Clicked: " + eventData.pointerCurrentRaycast.gameObject.name);
        Debug.Log("Position: " + eventData.pointerCurrentRaycast.gameObject.transform.localPosition);
        Vector2Int targetPos = Vector2Int.zero;
        targetPos.x = targetX;
        targetPos.y = targetY;
        GameManager.Instance.LoadAreaMap(targetPos.x, targetPos.y, Direction.N);
    }

    private void AddPhysics2DRaycaster()
    {
        PhysicsRaycaster physicsRaycaster = FindFirstObjectByType<PhysicsRaycaster>();
        if (physicsRaycaster == null)
        {
            Camera.main.gameObject.AddComponent<PhysicsRaycaster>();
        }
    }
}
