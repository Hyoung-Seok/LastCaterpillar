using UnityEngine;

public readonly struct TrafficArea
{
    public RectInt Bounds { get; }
    public bool IsHorizontal { get; }
    public bool IsPassable { get; }
    public bool[,] SubCellBlocked { get; }
    public Vector2Int Along => IsHorizontal ? Vector2Int.right : Vector2Int.up;     // 해당 구간이 뻗는 방향
    public Vector2Int Across => IsHorizontal ? Vector2Int.up : Vector2Int.right;    // 도로를 가로지르는 방향
    public int Length => IsHorizontal ? Bounds.width : Bounds.height;               // along 방향 칸 수
    public int Span =>  IsHorizontal ? Bounds.height : Bounds.width;                // across 방향 칸 수

    private static readonly Vector2Int[] SubCellOffsets = { new(0, 1), new(1, 1), new(0, 0), new(1, 0) };
    
    public TrafficArea(RectInt bounds, bool isHorizontal, bool isPassable)
    {
        Bounds = bounds;
        SubCellBlocked = new bool[bounds.width * 2, bounds.height * 2];
        IsHorizontal = isHorizontal;
        IsPassable = isPassable;
    }

    public void UpdateSubCellBlocked(bool[] rotated, Vector2Int pos)
    {
        var origin = new Vector2Int((pos.x - Bounds.xMin) * 2, (pos.y - Bounds.yMin) * 2);

        for (var i = 0; i < SubCellOffsets.Length; i++)
        {
            var index = origin + SubCellOffsets[i];
            SubCellBlocked[index.x, index.y] = rotated[i];
        }
    }
}
