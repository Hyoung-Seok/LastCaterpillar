using UnityEngine;

public readonly struct TrafficArea
{
    public RectInt Bounds { get; }
    public bool IsHorizontal { get; }
    public bool IsPassable { get; }
    public Vector2Int Along => IsHorizontal ? Vector2Int.right : Vector2Int.up;     // 해당 구간이 뻗는 방향
    public Vector2Int Across => IsHorizontal ? Vector2Int.up : Vector2Int.right;    // 도로를 가로지르는 방향
    public int Length => IsHorizontal ? Bounds.width : Bounds.height;               // along 방향 칸 수
    public int Span =>  IsHorizontal ? Bounds.height : Bounds.width;                // across 방향 칸 수

    public TrafficArea(RectInt bounds, bool isHorizontal, bool isPassable)
    {
        Bounds = bounds;
        IsHorizontal = isHorizontal;
        IsPassable = isPassable;
    }
}
