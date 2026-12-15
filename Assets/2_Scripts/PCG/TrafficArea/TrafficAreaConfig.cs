using UnityEngine;

[CreateAssetMenu(fileName = "TrafficAreaConfig", menuName = "TrafficArea/Config")]
public class TrafficAreaConfig : ScriptableObject
{
    [SerializeField, Min(1), Tooltip("교통 체증 구역의 최소 길이")] private int trafficAreaMinLength = 4;
    [SerializeField, Min(0), Tooltip("맵에 존재하는 교통 체증 구역 개수")] private int passableTrafficAreaCount = 3;
    [SerializeField, Min(0), Tooltip("맵에 존재하는 통행 불가능한 교통 체증 구역 개수")] private int nonPassableTrafficAreaCount = 1;
    [SerializeField, Min(1), Tooltip("각 교통 체증 간 최소 거리(칸)")] private int eachTrafficAreaMinDistance = 15;
    [SerializeField, Min(1)] private int smallRoadMaxEntryExitCount = 2;
    [SerializeField, Min(2)] private int largeRoadMaxEntryExitCount = 4;

    public int MinLength => trafficAreaMinLength;
    public int PassableCount => passableTrafficAreaCount;
    public int NonPassableCount => nonPassableTrafficAreaCount;
    public int EachMinDistance => eachTrafficAreaMinDistance;
    public int SmallRoadMaxEntryExitCount => smallRoadMaxEntryExitCount;
    public int LargeRoadMaxEntryExitCount => largeRoadMaxEntryExitCount;
}
