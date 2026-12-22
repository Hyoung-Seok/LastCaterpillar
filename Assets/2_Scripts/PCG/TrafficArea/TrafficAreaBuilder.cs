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
        
        foreach (var area in layout.TrafficAreas)
        {
            var areaRng = new Random(Hash(layout.Seed, area.Bounds.xMin, area.Bounds.yMin));
            
            var maxEntry = area.Span <= SmallRoadSpan ? smallRoadEntryCount : largeRoadEntryCount;
            var concepts = catalog.Concepts[areaRng.Next(catalog.Concepts.Count)];

            PlaceCap(area, concepts, layout, maxEntry, areaRng, true);
            PlaceCap(area, concepts, layout, maxEntry, areaRng, false);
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
            var cur = startCell + area.Across * i;
            var pos = layout.ConvertCellPosToWorld(cur.x, cur.y);
            var pool = area.IsPassable && entryHashSet.Contains(i) ? concept.Passable : concept.NonPassable;
            var obj = pool[rng.Next(pool.Count)];

            Instantiate(obj, pos, rot, trafficAreaParent);
        }
    }

    private void Fill()
    {
        
    }

    private static int Hash(int seed, int x, int y) => seed * 73856093 ^ x * 19349663 ^ y * 83492791;
}
