using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

public class TrafficAreaBuilder : MonoBehaviour
{
    [Header("Components")]
    [SerializeField] private Transform trafficAreaParent;
    [SerializeField] private TrafficCatalog catalog;
    
    private const int SmallRoadSpan = 4;

    [Header("디버그 확인용")] 
    [SerializeField] private bool isDrawing = false;
    private CityLayout _layout;
    
    public void Build(CityLayout layout, int smallRoadEntryCount, int largeRoadEntryCount)
    {
        if (catalog == null)
        {
            Debug.LogWarning("[TrafficAreaBuilder] TrafficCatalog가 비어있습니다.");
            return;
        }

        if (catalog.Concepts.Count == 0)
        {
            Debug.LogWarning("[TrafficAreaBuilder] TrafficCatalog의 요소가 비어있습니다.");
            return;
        }
        
        _layout = layout;
        
        foreach (var area in layout.TrafficAreas)
        {
            var areaRng = new Random(Hash(layout.Seed, area.Bounds.xMin, area.Bounds.yMin));
            
            var maxEntry = area.Span <= SmallRoadSpan ? smallRoadEntryCount : largeRoadEntryCount;
            var concepts = catalog.Concepts[areaRng.Next(catalog.Concepts.Count)];

            PlaceCap(area, concepts, layout, maxEntry, areaRng, true);
            PlaceCap(area, concepts, layout, maxEntry, areaRng, false);
            Fill(area, concepts, areaRng);
        }
    }

    public void Clear()
    {
        for (var i = trafficAreaParent.childCount - 1; i >= 0; --i)
        {
            DestroyImmediate(trafficAreaParent.GetChild(i).gameObject);
        }
    }

    private void PlaceCap(TrafficArea area, TrafficConcept concept, CityLayout layout, int maxEntry, 
        Random rng, bool isStart)
    {
        var bounds = area.Bounds;
        var startCell = isStart ? bounds.min : bounds.min + area.Along * (area.Length - 1);
        var outWard = isStart ? -area.Along : area.Along;
        var rot = Quaternion.LookRotation(new Vector3(outWard.x, 0, outWard.y));
        
        // 최대 몇 개의 입출구를 뚫을지 계산
        var entryCount = Mathf.Min(rng.Next(1, maxEntry + 1), area.Span);

        var entryIndices = new List<int>();
        for (var i = 0; i < area.Span; ++i)
        {
            entryIndices.Add(i);
        }
        
        PcgUtility.Shuffle(entryIndices, rng);
        var entryHashSet = entryIndices.Take(entryCount).ToHashSet();
        
        for (var i = 0; i < area.Span; ++i)
        {
            // 놓이는 도시 셀의 좌표
            var cur = startCell + area.Across * i;
            var pos = layout.ConvertCellPosToWorld(cur.x, cur.y);
            var pool = area.IsPassable && entryHashSet.Contains(i) ? concept.Passable : concept.NonPassable;
            var obj = pool[rng.Next(pool.Count)];

            Instantiate(obj, pos, rot, trafficAreaParent);
            
            var rotated = obj.GetRotatedBlockedSubCells(rot);
            area.UpdateSubCellBlocked(rotated, cur);
        }
    }

    private void Fill(TrafficArea area, TrafficConcept concept, Random rng)
    {
        if (concept.Fill.Count <= 0)
            return;
        
        var count = (area.Length - 2) * area.Span;

        var totalFillCount = Mathf.Min(count, GetFillCount(concept.Config, count, rng));
        var curFillCount = 0;
        var shuffled = GetShuffledFillCoordinate(area.Bounds, area.IsHorizontal, rng);

        for (var i = 0; i < shuffled.Count; ++i)
        {
            if (curFillCount >= totalFillCount)
                break;
            
            var fillObj = concept.Fill[rng.Next(concept.Fill.Count)];
            var rot = Quaternion.identity;      // fill 모듈의 로테이션 값 설정. 지금은 고정
            var rotated = fillObj.GetRotatedBlockedSubCells(rot);
            var placeIndex = shuffled[i];
            
            area.UpdateSubCellBlocked(rotated, placeIndex);

            if (area.IsPassable && !IsConnected(area))
            {
                area.UpdateSubCellBlocked(new bool[4], placeIndex);
                continue;
            }

            curFillCount++;
            Instantiate(fillObj, _layout.ConvertCellPosToWorld(placeIndex.x, placeIndex.y), rot, trafficAreaParent);
        }

        if (curFillCount < totalFillCount)
        {
            Debug.LogWarning($"[TrafficAreaBuilder]({area.Bounds}) 배치되어야 할 개수({totalFillCount}) " +
                             $"보다 적게 배치되었습니다({curFillCount}).");
        }
    }

    private bool IsConnected(TrafficArea area)
    {
        var subCellBlocked = area.SubCellBlocked;
        var width = subCellBlocked.GetLength(0);
        var height = subCellBlocked.GetLength(1);
        
        var queue = new Queue<Vector2Int>();
        var visited = new bool[width * height];
        
        var length = area.IsHorizontal ? height : width;

        for (var i = 0; i < length; ++i)
        {
            var cell = area.Across * i;
            
            if(subCellBlocked[cell.x, cell.y])
                continue;
            
            visited[cell.y *  width + cell.x] = true;
            queue.Enqueue(cell);
        }

        while (queue.Count > 0)
        {
            var pos = queue.Dequeue();
            var isEnd = area.IsHorizontal ? pos.x == width - 1 : pos.y == height - 1;

            if (isEnd)
                return true;

            foreach (var dir in PcgUtility.Dirs)
            {
                var next = pos + dir;
                
                if(next.x < 0 || next.y < 0 || next.x >= width || next.y >= height)
                    continue;
                if(visited[next.y *  width + next.x])
                    continue;
                if(subCellBlocked[next.x, next.y])
                    continue;
                
                visited[next.y * width + next.x] = true;
                queue.Enqueue(next);
            }
        }

        return false;
    }

    private List<Vector2Int> GetShuffledFillCoordinate(RectInt bound, bool isHorizontal, Random rng)
    {
        var fillCoord = new List<Vector2Int>();
        var xOffset = isHorizontal ? 1 : 0;
        var yOffset = isHorizontal ? 0 : 1;
        
        for (var y = bound.yMin + yOffset; y < bound.yMax - yOffset; y++)
        {
            for (var x = bound.xMin + xOffset; x < bound.xMax - xOffset; x++)
            {
                fillCoord.Add(new Vector2Int(x, y));
            }
        }

        PcgUtility.Shuffle(fillCoord, rng);
        return fillCoord;
    }

    private int GetFillCount(ConceptConfig config, int count, Random rng)
    {
        var t = rng.NextDouble();
        var fillRatio = config.MinFillRatio + (config.MaxFillRatio - config.MinFillRatio) * t;

        return Mathf.RoundToInt(count * (float)fillRatio);
    }

    private static int Hash(int seed, int x, int y) => seed * 73856093 ^ x * 19349663 ^ y * 83492791;

    private void OnDrawGizmos()
    {
        if (!isDrawing || _layout?.TrafficAreas == null)
            return;

        foreach (var area in _layout.TrafficAreas)
        {
            var subCellBlocked = area.SubCellBlocked;
            var bounds = area.Bounds;

            var subCellSize = _layout.CellSize / 2f;
            var half = subCellSize / 2f;
            
            var size = new Vector3(subCellSize, 0f, subCellSize);

            for (var x = 0; x < subCellBlocked.GetLength(0); x++)
            {
                for (var y = 0; y < subCellBlocked.GetLength(1); y++)
                {
                    var cityCell = new Vector2Int(bounds.xMin + (x / 2), bounds.yMin + (y / 2));
                    var inSubCell = new Vector2Int(x % 2, y % 2);   // 그 칸의 왼(0)/오(1), 아래(0)/위(1)
                    
                    var cityCenter = _layout.ConvertCellPosToWorld(cityCell.x, cityCell.y);
                    var pos = cityCenter + new Vector3((inSubCell.x * 2 - 1) * half, 0, (inSubCell.y * 2 - 1) * half);
                    
                    var color = subCellBlocked[x, y] ? Color.red : Color.green;
                    Gizmos.color = color;
                    Gizmos.DrawWireCube(pos, size);
                }
            }
        }
    }
}
