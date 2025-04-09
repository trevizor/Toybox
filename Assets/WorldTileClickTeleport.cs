using UnityEngine;
using UnityEngine.EventSystems;

public class WorldTileClickTeleport : MonoBehaviour, IPointerDownHandler
{
    private void Start()
    {
        AddPhysics2DRaycaster();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        Debug.Log("Clicked: " + eventData.pointerCurrentRaycast.gameObject.name);
        Debug.Log("Position: " + eventData.pointerCurrentRaycast.gameObject.transform.localPosition);
        Vector2Int targetPos = Vector2Int.zero;
        targetPos.x = Mathf.RoundToInt(transform.localPosition.x / 2f);
        targetPos.y = Mathf.RoundToInt(transform.localPosition.z / 2f);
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
