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

    /// <summary>
    /// 인덱스 0=왼위, 1=오위, 2=왼아래, 3=오아래, 위=+Z / 열 관통 = 같은 x의 모든 칸이 열림
    /// </summary>
    public bool HasPassableColumn()
    {
        var side =  Mathf.RoundToInt(Mathf.Sqrt(blockedSubCells.Length));
        
        for (var x = 0; x < side; x++)
        {
            var isBlocked = false;

            for (var y = 0; y < side; y++)
            {
                if (blockedSubCells[y * side + x])
                {
                    isBlocked = true;
                    break;
                }
            }

            if (!isBlocked)
                return true;
        }

        return false;
    }

    public bool[] GetRotatedBlockedSubCells(Quaternion rotation)
    {
        var result = new bool[blockedSubCells.Length];

        for (var i = 0; i < blockedSubCells.Length; i++)
        {
            var dir = Dirs[i];
            var rotated = rotation * new Vector3(dir.x, 0f, dir.y);

            var x = Mathf.RoundToInt(rotated.x);
            var z =  Mathf.RoundToInt(rotated.z);
            
            // z가 양수라면 윗줄이므로 0, 음수라면 아랫줄이므로 2부터 시작(행)
            var row = z > 0 ? 0 : 2;
            // x가 양수라면 오른쪽 열이므로 1, 음수라면 왼쪽 열이므로 0(열)
            var col = x > 0 ? 1 : 0;
            result[row + col] =  blockedSubCells[i];
        }

        return result;
    }
    
    private void OnDrawGizmosSelected()
    {
        if (!isDebug || blockedSubCells?.Length != SubCellCount)
            return;
        
        var prevMatrix = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;
        
        var halfCellSize = SubCellSize * 0.5f;

        for (var i = 0; i < blockedSubCells.Length; i++)
        {
            var center = new Vector3(halfCellSize * Dirs[i].x, 0f, halfCellSize * Dirs[i].y);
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
