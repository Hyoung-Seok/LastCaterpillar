using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[RequireComponent(typeof(CityGenerator))]
public class CityGizmoDrawer : MonoBehaviour
{
    [Header("Gizmos")]
    [SerializeField] private bool isDrawing;
    [SerializeField, Range(0.5f, 1f)] private float fillRatio = 0.9f;
    [SerializeField] private float height = 0.1f;

    [Header("Type Color")]
    [SerializeField] private List<TypeColor> typeColors;

    [Header("Playable Bounds")]
    [SerializeField] private bool isDrawingPlayableBounds = true;
    [SerializeField] private Color playableBoundsColor = Color.yellow;

    private CityGenerator _generator;

    private void OnDrawGizmos()
    {
        if (isDrawing || isDrawingPlayableBounds)
        {
            if (_generator == null)
            {
                _generator = GetComponent<CityGenerator>();
            }
            
            var layout = _generator.CityLayout;
            if (layout == null) return;
        
            if(isDrawing)
                DrawCall(layout);
            
            if (isDrawingPlayableBounds)
                DrawPlayableBounds(layout);
        }
    }

    private void DrawPlayableBounds(CityLayout layout)
    {
        var bounds = layout.PlayableBounds;
        var cellSize = layout.CellSize;

        // ConvertCellPosToWorld는 셀 "중심"을 반환하므로, 칸 모서리는 중심에서 반 칸 뺀 위치.
        // xMax/yMax는 끝 미포함 인덱스라 그대로 쓰면 마지막 플레이 칸의 바깥 모서리가 된다.
        var min = layout.ConvertCellPosToWorld(bounds.xMin, bounds.yMin);
        var max = layout.ConvertCellPosToWorld(bounds.xMax, bounds.yMax);
        var half = cellSize * 0.5f;
        var offset = new Vector3(half, 0f, half);
        min -= offset;
        max -= offset;

        var center = (min + max) * 0.5f + Vector3.up * height;
        var size = new Vector3(max.x - min.x, 0f, max.z - min.z);

        Gizmos.color = playableBoundsColor;
        Gizmos.DrawWireCube(center, size);
    }

    private void DrawCall(CityLayout layout)
    {
        var size = layout.CellSize * fillRatio;
        var cubeSize = new Vector3(size, height, size);

        for (var x = 0; x < layout.Width; ++x)
        {
            for (var y = 0; y < layout.Height; ++y)
            {
                var cell = layout.Cells[x, y];
                if(cell == ECellType.Empty) continue;
                
                Gizmos.color = typeColors.FirstOrDefault(c => c.Type == cell)
                    ?.Color ?? Color.magenta;

                var pos = layout.ConvertCellPosToWorld(x, y);
                Gizmos.DrawCube(pos, cubeSize);
            }
        }
    }
}

[Serializable]
public class TypeColor
{
    public ECellType Type;
    public Color Color;
}
