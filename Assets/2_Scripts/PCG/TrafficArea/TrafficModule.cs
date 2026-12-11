using System;
using UnityEngine;

public class TrafficModule : MonoBehaviour
{
    [SerializeField] private bool isDebug = false;
    [SerializeField] private bool[] blockedSubCells = new bool[SubCellCount];
    
    private const int SubCellCount = 4;
    private const int SubCellSize = 3;

    private static readonly Vector2Int[] Dirs = new[]
    {
        new Vector2Int(-1, 1),
        new Vector2Int(1,1),
        new Vector2Int(-1, -1),
        new Vector2Int(1, -1),
    };
     
    private void OnDrawGizmosSelected()
    {
        if (!isDebug || blockedSubCells?.Length != SubCellCount)
            return;
        
        var prevMatrix = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;
        
        var parentCenter = transform.position;
        var halfCellSize = SubCellSize * 0.5f;

        for (var i = 0; i < blockedSubCells.Length; i++)
        {
            var center = new Vector3(parentCenter.x + (halfCellSize * Dirs[i].x), 0f,
                parentCenter.z + (halfCellSize * Dirs[i].y));
            var scale = new Vector3(SubCellSize, 0.2f, SubCellSize);
            
            var color = blockedSubCells[i] ? Color.red : Color.green;
            
            Gizmos.color = color;
            Gizmos.DrawWireCube(center, scale);
        }
        
        Gizmos.matrix = prevMatrix;
    }

    private void OnValidate()
    {
        if (blockedSubCells?.Length != SubCellCount)
        {
            Array.Resize(ref blockedSubCells, SubCellCount);
        }
    }
}
