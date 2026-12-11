using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

[RequireComponent(typeof(CityGenerator))]
public class ObstacleGenerator : MonoBehaviour
{
    [Header("Traffic Area Setting")] 
    [SerializeField, Min(1), Tooltip("교통 체증 구역의 최소 너비")] private int trafficAreaMinLength = 4;
    [SerializeField, Min(0), Tooltip("맵에 존재하는 교통 체증 구역 개수")] private int trafficAreaCount = 3;
    [SerializeField, Min(1), Tooltip("각 교통 체증 간 최소 거리(칸)")] private int eachTrafficAreaMinDistance = 15;
    
    private CityLayout _layout;
    private List<RectInt> _trafficArea;
    
    private static Vector2Int[] _dirs =
    {
        Vector2Int.up,
        Vector2Int.down,
        Vector2Int.left,
        Vector2Int.right
    };

    public void GenerateTrafficArea(CityLayout layout, Random prng, Vector3 playerSpawnPos)
    {
        _layout = layout;
        _trafficArea = new List<RectInt>();
        
        var segments = CollectTrafficArea();
        FilterTrafficArea(segments, playerSpawnPos);
        ChooseTrafficArea(segments, prng);
        
        _layout.SetTrafficArea(_trafficArea);
    }

    private List<RectInt> CollectTrafficArea()
    {
        var horizontalRoads = _layout.HorizontalRoad;
        var verticalRoads = _layout.VerticalRoad;

        var segments = new List<RectInt>();
        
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
                segments.Add(rect);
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
                segments.Add(rect);
            }
        }

        return segments;
    }

    private void FilterTrafficArea(List<RectInt> segments, Vector3 spawnPos)
    {
        var playerBounds = _layout.PlayableBounds;
        var inPlayerCell = _layout.ConvertWorldToCellPos(spawnPos);
        
        for (var i = segments.Count - 1; i >= 0; --i)
        {
            // 플레이 영역이 아닌 곳에 있는 Rect 제외
            if (segments[i].xMin < playerBounds.xMin || segments[i].xMax > playerBounds.xMax ||
                segments[i].yMin < playerBounds.yMin || segments[i].yMax > playerBounds.yMax)
            {
                segments.RemoveAt(i);
                continue;
            }

            // 플레이어가 속해있는 칸 제외
            if (segments[i].Contains(inPlayerCell))
            {
                segments.RemoveAt(i);
            }
        }
    }

    private void ChooseTrafficArea(List<RectInt> segments, Random prng)
    {
        Shuffle(segments, prng);

        for (var i = 0; i < segments.Count; i++)
        {
            if (CanPlaceTrafficArea(segments[i]))
            {
                _trafficArea.Add(segments[i]);
            }

            if (_trafficArea.Count >= trafficAreaCount)
                return;
        }

        if(trafficAreaCount != 0)
            Debug.LogWarning($"지정된 개수는 {trafficAreaCount} 개지만, {_trafficArea.Count} 개만 생성되었습니다.");
    }

    private bool CanPlaceTrafficArea(RectInt cur) => CheckDistance(cur) && IsConnected(cur);

    private bool CheckDistance(RectInt cur)
    {
        var minDistance = eachTrafficAreaMinDistance * eachTrafficAreaMinDistance;
        
        foreach (var area in _trafficArea)
        {
            var dx = Mathf.Max(0, area.xMin - cur.xMax, cur.xMin - area.xMax);
            var dy = Mathf.Max(0, area.yMin - cur.yMax, cur.yMin - area.yMax);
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

            foreach (var dir in _dirs)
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

        foreach (var area in _trafficArea)
        {
            if (area.Contains(pos))
                return false;
        }
        
        return !candidate.Contains(pos);
    }
    
    private void Shuffle(List<RectInt> list, Random prng)
    {
        for (var i = list.Count - 1; i > 0; --i)
        {
            var j = prng.Next(0, i + 1);
            
            (list[i],  list[j]) = (list[j], list[i]);
        }
    }

    private void OnDrawGizmos()
    {
        if (_trafficArea == null)
            return;

        var layout = GetComponent<CityGenerator>().CityLayout;
        if (layout == null)
            return;

        Gizmos.color = Color.yellow;

        foreach (var rect in _trafficArea)
        {
            // ConvertCellPosToPoint = 셀 중심에서 반 칸 뺀 "모서리".
            // xMax/yMax는 끝 미포함이라 그대로 넣으면 마지막 칸의 바깥 모서리가 된다.
            var min = layout.ConvertCellPosToPoint(rect.xMin, rect.yMin);
            var max = layout.ConvertCellPosToPoint(rect.xMax, rect.yMax);

            var center = (min + max) * 0.5f + Vector3.up * 0.1f;
            var size = new Vector3(max.x - min.x, 0f, max.z - min.z);

            Gizmos.DrawWireCube(center, size);
        }
    }
}
