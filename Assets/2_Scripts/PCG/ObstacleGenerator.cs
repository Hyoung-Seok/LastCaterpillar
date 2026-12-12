using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

[RequireComponent(typeof(CityGenerator))]
public class ObstacleGenerator : MonoBehaviour
{
    [Header("Components")]
    [SerializeField] private Transform trafficAreaParent;
    
    [Header("Traffic Area Setting")] 
    [SerializeField, Min(1), Tooltip("교통 체증 구역의 최소 길이")] private int trafficAreaMinLength = 4;
    [SerializeField, Min(0), Tooltip("맵에 존재하는 교통 체증 구역 개수")] private int passableTrafficAreaCount = 3;
    [SerializeField, Min(0), Tooltip("맵에 존재하는 통행 불가능한 교통 체증 구역 개수")] private int nonPassableTrafficAreaCount = 1;
    [SerializeField, Min(1), Tooltip("각 교통 체증 간 최소 거리(칸)")] private int eachTrafficAreaMinDistance = 15;
    [SerializeField, Min(1)] private int smallRoadMaxEntryExitCount = 1;
    [SerializeField, Min(2)] private int largeRoadMaxEntryExitCount = 3;

    [Header("Test Object")] 
    [SerializeField] private TrafficModule nonPassablePoint;
    [SerializeField] private TrafficModule passablePoint;
    
    private CityLayout _layout;
    private List<TrafficArea> _trafficAreas;

    private const int SmallRoadSpan = 4;
    private static readonly Vector2Int[] Dirs =
    {
        Vector2Int.up,
        Vector2Int.down,
        Vector2Int.left,
        Vector2Int.right
    };

    public void GenerateTrafficArea(CityLayout layout, Random prng, Vector3 playerSpawnPos)
    {
        _layout = layout;
        _trafficAreas = new List<TrafficArea>();
        
        var segments = CollectTrafficArea();
        FilterTrafficArea(segments, playerSpawnPos);
        ChooseTrafficArea(segments, prng);
        
        _layout.SetTrafficArea(_trafficAreas);
        FillTrafficArea();
    }

    public void Clear()
    {
        for (var i = trafficAreaParent.childCount - 1; i >= 0; --i)
        {
            DestroyImmediate(trafficAreaParent.GetChild(i).gameObject);
        }
    }

    private void FillTrafficArea()
    {
        foreach (var area in _trafficAreas)
        {
            var along = area.IsHorizontal ? Vector2Int.right : Vector2Int.up;     // 구간이 뻗는 방향
            var across = area.IsHorizontal ? Vector2Int.up : Vector2Int.right;    // 도로를 가로지르는 방향
            var length = area.IsHorizontal ? area.Bounds.width : area.Bounds.height;    // along 방향 칸 수(t)
            var span = area.IsHorizontal ? area.Bounds.height : area.Bounds.width;      // across 방향 칸 수(k)

            var areaRng = new Random(Hash(_layout.Seed, area.Bounds.xMin, area.Bounds.yMin));

            PlaceCap(area, along, across, length, span, areaRng, true);
            PlaceCap(area, along, across, length, span, areaRng, false);
        }
    }

    private void PlaceCap(TrafficArea area, Vector2Int along, Vector2Int across, int length, int span, Random rng, bool isStart)
    {
        var bounds = area.Bounds;
        var startCell = isStart ? bounds.min : bounds.min + along * (length - 1);
        var outWard = isStart ? -along : along;
        var rot = Quaternion.LookRotation(new Vector3(outWard.x, 0, outWard.y));
        
        // 최대로 몇 개의 입출구를 뚫을지 계산
        var entryCount = span <= SmallRoadSpan ? rng.Next(1, smallRoadMaxEntryExitCount + 1) : 
            rng.Next(1, largeRoadMaxEntryExitCount + 1);
        entryCount = Mathf.Min(entryCount, span);

        var entryIndices = new List<int>();
        for (var i = 0; i < span; ++i)
        {
            entryIndices.Add(i);
        }
        
        Shuffle(entryIndices, rng);
        var entryHashSet = entryIndices.Take(entryCount).ToHashSet();
        
        for (var i = 0; i < span; ++i)
        {
            var cur = startCell + across * i;
            var pos = _layout.ConvertCellPosToWorld(cur.x, cur.y);
            var obj = area.IsPassable && entryHashSet.Contains(i) ? passablePoint : nonPassablePoint;

            Instantiate(obj, pos, rot, trafficAreaParent);
        }
    }
    
    private List<(RectInt bound, bool isHorizontal)> CollectTrafficArea()
    {
        var horizontalRoads = _layout.HorizontalRoad;
        var verticalRoads = _layout.VerticalRoad;

        var segments = new List<(RectInt bound, bool isHorizontal)>();
        
        // 가로 도로 기준으로 뽑기
        foreach (var (startPos, roadWidth) in horizontalRoads)
        {  
            for (var i = 0; i < verticalRoads.Count - 1; ++i)
            {
                // 두 도로
                var cur = verticalRoads[i];
                var next = verticalRoads[i + 1];
                
                // 현재 세로 도로의 끝(보도블럭 한칸 포함)
                var x = cur.startPos + cur.width + 1;
                // 두 도로 사이의 너비 구하기(보도블럭 한 칸 뻬기)
                var width = next.startPos - x - 1;
                
                // 길이를 만족하지 않는다면 스킵
                if(width < trafficAreaMinLength)
                    continue;
                
                // 영역 구하기(startPos는 도로 영역이므로 아래쪽 한칸 보도블럭까지 포함해야함)
                // 반대로 높이는 위쪽의 보도블럭까지 포함하도록
                var rect = new RectInt(x, startPos - 1, width, roadWidth + 2);
                segments.Add((rect, true));
            }
        }
        
        // 세로 도로 기준으로 뽑기
        foreach (var (startPos, width) in verticalRoads)
        {
            for (var i = 0; i < horizontalRoads.Count - 1; ++i)
            {
                var cur = horizontalRoads[i];
                var next =  horizontalRoads[i + 1];
                
                var y = cur.startPos + cur.width + 1;
                var height = next.startPos - y - 1;
                
                if(height < trafficAreaMinLength)
                    continue;

                var rect = new RectInt(startPos - 1, y, width + 2, height);
                segments.Add((rect, false));
            }
        }

        return segments;
    }

    private void FilterTrafficArea(List<(RectInt bounds, bool)> segments, Vector3 spawnPos)
    {
        var playerBounds = _layout.PlayableBounds;
        var inPlayerCell = _layout.ConvertWorldToCellPos(spawnPos);
        
        for (var i = segments.Count - 1; i >= 0; --i)
        {
            // 플레이 영역이 아닌 곳에 있는 Rect 제외
            if (segments[i].bounds.xMin < playerBounds.xMin || segments[i].bounds.xMax > playerBounds.xMax ||
                segments[i].bounds.yMin < playerBounds.yMin || segments[i].bounds.yMax > playerBounds.yMax)
            {
                segments.RemoveAt(i);
                continue;
            }

            // 플레이어가 속해있는 칸 제외
            if (segments[i].bounds.Contains(inPlayerCell))
            {
                segments.RemoveAt(i);
            }
        }
    }

    private void ChooseTrafficArea(List<(RectInt bound, bool isHorizontal)> segments, Random prng)
    {
        Shuffle(segments, prng);

        var p = passableTrafficAreaCount;
        var np = nonPassableTrafficAreaCount;

        for (var i = 0; i < segments.Count; i++)
        {
            if (np == 0 && p == 0) break;
            if (!CanPlaceTrafficArea(segments[i].bound))
                continue;

            var isPassable = p > 0;

            if (isPassable)
                p--;
            else
                np--;
            
            _trafficAreas.Add(new TrafficArea(segments[i].bound, segments[i].isHorizontal, isPassable));
        }

        if(p > 0 || np > 0)
            Debug.LogWarning($"passable 구역이 {p}개 적게, nonPassable구역이 {np}개 적게 생성되었습니다.");
    }

    private bool CanPlaceTrafficArea(RectInt cur) => CheckDistance(cur) && IsConnected(cur);

    private bool CheckDistance(RectInt cur)
    {
        var minDistance = eachTrafficAreaMinDistance * eachTrafficAreaMinDistance;
        
        foreach (var area in _trafficAreas)
        {
            var dx = Mathf.Max(0, area.Bounds.xMin - cur.xMax, cur.xMin - area.Bounds.xMax);
            var dy = Mathf.Max(0, area.Bounds.yMin - cur.yMax, cur.yMin - area.Bounds.yMax);
            if(minDistance > dx * dx + dy * dy)
                return false;
        }

        return true;
    }

    private bool IsConnected(RectInt cur)
    {
        var bound = _layout.PlayableBounds;
        var total = 0;

        var startCell = new Vector2Int();
        var isFindStartCell = false;

        for (var x = bound.xMin; x < bound.xMax; x++)
        {
            for (var y = bound.yMin; y < bound.yMax; y++)
            {
                if (!IsWalkable(x, y, cur))
                    continue;
                
                total++;

                if (!isFindStartCell)
                {
                    isFindStartCell = true;
                    startCell = new Vector2Int(x, y);
                }
            }
        }

        if (!isFindStartCell)
        {
            Debug.LogWarning("시작 지점을 찾지 못했습니다!");
            return false;
        }
        
        var queue = new Queue<Vector2Int>();
        var reached = 0;
        var visited = new bool[_layout.Width * _layout.Height];
        
        queue.Enqueue(startCell);
        visited[startCell.y * _layout.Width + startCell.x] = true;

        while (queue.Count > 0)
        {
            var pos = queue.Dequeue();
            reached++;

            foreach (var dir in Dirs)
            {
                var next = pos + dir;
                
                // 플레이 영역이 아니거나, 이미 방문한 노드거나, 걸을 수 있는 칸이 아니라면
                if (!bound.Contains(next) || visited[next.y * _layout.Width + next.x] ||
                    !IsWalkable(next.x, next.y, cur))
                    continue;

                queue.Enqueue(next);
                visited[next.y * _layout.Width + next.x] = true;
            }
        }

        return reached == total;
    }

    private bool IsWalkable(int x, int y, RectInt candidate)
    {
        if (_layout.Cells[x, y] is not (ECellType.Road or ECellType.CatWalk))
            return false;

        var pos = new Vector2Int(x, y);

        foreach (var area in _trafficAreas)
        {
            if (area.Bounds.Contains(pos))
                return false;
        }
        
        return !candidate.Contains(pos);
    }
    
    private static void Shuffle<T>(List<T> list, Random prng)
    {
        for (var i = list.Count - 1; i > 0; --i)
        {
            var j = prng.Next(0, i + 1);
            
            (list[i],  list[j]) = (list[j], list[i]);
        }
    }

    private static int Hash(int seed, int x, int y) => seed * 73856093 ^ x * 19349663 ^ y * 83492791;

    private void OnDrawGizmos()
    {
        if (_trafficAreas == null)
            return;

        var layout = GetComponent<CityGenerator>().CityLayout;
        if (layout == null)
            return;

        Gizmos.color = Color.yellow;

        foreach (var area in _trafficAreas)
        {
            // ConvertCellPosToPoint = 셀 중심에서 반 칸 뺀 "모서리".
            // xMax/yMax는 끝 미포함이라 그대로 넣으면 마지막 칸의 바깥 모서리가 된다.
            var min = layout.ConvertCellPosToPoint(area.Bounds.xMin, area.Bounds.yMin);
            var max = layout.ConvertCellPosToPoint(area.Bounds.xMax, area.Bounds.yMax);

            var center = (min + max) * 0.5f + Vector3.up * 0.1f;
            var size = new Vector3(max.x - min.x, 0f, max.z - min.z);

            Gizmos.DrawWireCube(center, size);
        }
    }
}

public readonly struct TrafficArea
{
    public RectInt Bounds { get; }
    public bool IsHorizontal { get; }
    public bool IsPassable { get; }

    public TrafficArea(RectInt bounds, bool isHorizontal, bool isPassable)
    {
        Bounds = bounds;
        IsHorizontal = isHorizontal;
        IsPassable = isPassable;
    }
}
