using UnityEngine;

public class ChunkExit : MonoBehaviour
{
    public Direction exitDirection;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerSphere player = other.gameObject.GetComponent<PlayerSphere>();
        if (player)
        {
            Vector2Int currentPlayerPos = GameManager.Instance.currentPlayerTilePosition;
            Vector2Int moveOffset = Globals.Instance.directions2D[(int)exitDirection];
            currentPlayerPos += moveOffset;
            GameManager.Instance.LoadAreaMap(currentPlayerPos.x, currentPlayerPos.y, exitDirection);
        }
    }
}
