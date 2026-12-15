using UnityEngine;
using Random = System.Random;

[RequireComponent(typeof(CityGenerator))]
public class ObstacleGenerator : MonoBehaviour
{
    [Header("Components")]
    [SerializeField] private TrafficAreaBuilder trafficAreaBuilder;
    
    [Header("Traffic Area Setting")] 
    [SerializeField] private TrafficAreaConfig areaConfig;

    private CityLayout _layout;
    
    public void GenerateTrafficArea(CityLayout layout, Random prng, Vector3 playerSpawnPos)
    {
        if (trafficAreaBuilder == null || areaConfig == null)
        {
            Debug.LogError($"{nameof(trafficAreaBuilder)} or {nameof(areaConfig)} is null");
            return;
        }
        
        _layout = layout;

        var area = new TrafficAreaSelector(_layout, areaConfig).Select(playerSpawnPos, prng);
        _layout.SetTrafficArea(area);
        trafficAreaBuilder.Build(_layout, areaConfig.SmallRoadMaxEntryExitCount, areaConfig.LargeRoadMaxEntryExitCount);
    } 

    public void Clear()
    {
        if(trafficAreaBuilder != null)
            trafficAreaBuilder.Clear();
    }
    
    private void OnDrawGizmos()
    {
        if (_layout?.TrafficAreas == null)
            return;

        var layout = GetComponent<CityGenerator>().CityLayout;
        if (layout == null)
            return;

        Gizmos.color = Color.yellow;

        foreach (var area in layout.TrafficAreas)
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
