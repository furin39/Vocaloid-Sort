using UnityEngine;
using System.Linq;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class LevelBuilder : MonoBehaviour
{
    [Header("Kéo file LevelData muốn lưu vào đây")]
    public LevelData levelDataToSave;

    [ContextMenu("LƯU MÀN CHƠI (Save Level)")]
    public void SaveLevel()
    {
        if (levelDataToSave == null)
        {
            Debug.LogError("Chưa gắn file LevelData để lưu!");
            return;
        }

        Tile[] tiles = FindObjectsByType<Tile>(FindObjectsSortMode.None);

        // KIỂM TRA LOGIC CỨNG: Mỗi loại gạch trên bàn phải chia hết cho 3
        var groupedTiles = tiles.GroupBy(t => t.type);
        bool hasError = false;
        foreach (var group in groupedTiles)
        {
            if (group.Count() % 3 != 0)
            {
                Debug.LogError($"LỖI THIẾT KẾ: Loại gạch {group.Key} đang có {group.Count()} viên (Không chia hết cho 3). Hãy xếp lại!");
                hasError = true;
            }
        }
        if (hasError) return; // Chặn không cho lưu nếu thiết kế lỗi

        levelDataToSave.tilePositions.Clear();
        levelDataToSave.tileLayers.Clear();
        levelDataToSave.tileTypes.Clear();

        foreach (Tile t in tiles)
        {
            levelDataToSave.tilePositions.Add(t.transform.position);
            levelDataToSave.tileLayers.Add(t.layerIndex);
            
            // Lưu cứng loại gạch bạn đã set
            levelDataToSave.tileTypes.Add(t.type); 
        }

        Debug.Log($"Đã lưu thành công {tiles.Length} viên gạch vào {levelDataToSave.name}!");

        #if UNITY_EDITOR
        EditorUtility.SetDirty(levelDataToSave);
        AssetDatabase.SaveAssets();
        #endif
    }
}