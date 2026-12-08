using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "Level_", menuName = "Vocaloid Match/Tạo Level Mới")]
public class LevelData : ScriptableObject
{
    public int levelNumber;
    public float timeLimit = 60f; 
    
    // THÊM DÒNG NÀY: Ảnh nền riêng cho từng level
    public Sprite backgroundImage; 
    
    public List<Vector3> tilePositions = new List<Vector3>();
    public List<int> tileLayers = new List<int>();
    public List<TileType> tileTypes = new List<TileType>(); 
}