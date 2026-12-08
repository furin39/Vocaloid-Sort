using UnityEngine;

public class Tile : MonoBehaviour
{
    public TileType type;
    public int layerIndex = 0; 
    public bool isBlocked = false;
    public Vector3 originalPos; 

    private SpriteRenderer spriteRenderer;
    private BoxCollider2D col;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        col = GetComponent<BoxCollider2D>();
    }

    void Start()
    {
        // Chỉ tự lấy vị trí hiện tại nếu LevelManager chưa gán sẵn tọa độ đích
        if (originalPos == Vector3.zero)
        {
            originalPos = transform.position; 
        }
        spriteRenderer.sortingOrder = layerIndex;
    }

    void OnMouseDown()
    {
        if (isBlocked) 
        {
            Debug.Log("Viên gạch này đang bị đè, không thể chọn!");
            return;
        }

        GameManager.Instance.AddTileToTray(this);
    }

    public void SetBlocked(bool blocked)
    {
        isBlocked = blocked;
        spriteRenderer.color = blocked ? Color.gray : Color.white;
    }

    public void CheckIfBlocked()
    {
        Vector2 checkSize = col.bounds.size * 0.8f; 
        Collider2D[] overlappingColliders = Physics2D.OverlapBoxAll(col.bounds.center, checkSize, 0f);

        bool foundBlocker = false;

        foreach (Collider2D hit in overlappingColliders)
        {
            Tile otherTile = hit.GetComponent<Tile>();
            if (otherTile != null && otherTile != this && otherTile.layerIndex > this.layerIndex)
            {
                foundBlocker = true;
                break;
            }
        }

        SetBlocked(foundBlocker);
    }
}