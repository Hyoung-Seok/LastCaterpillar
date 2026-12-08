using System;
using System.Collections.Generic;
using UnityEngine;

public class ObstacleRegistry
{
    public float MaxObsBodyRadius {get; private set;}
    
    private readonly ObstacleSetting _setting;
    private readonly SpatialHash<Obstacle> _obstacleHash;
    private readonly Dictionary<Obstacle, long> _obstacleKeyMap;

    public ObstacleRegistry(ObstacleSetting setting)
    {
        _setting = setting;
        _obstacleHash = new SpatialHash<Obstacle>(_setting.CellSize);
        _obstacleKeyMap = new Dictionary<Obstacle, long>();
    }

    public void Register(Obstacle obstacle)
    {
        MaxObsBodyRadius = Mathf.Max(obstacle.BodyRadius, MaxObsBodyRadius);

        if (_obstacleKeyMap.ContainsKey(obstacle))
            return;

        var key = _obstacleHash.Insert(obstacle);
        _obstacleKeyMap.Add(obstacle, key);
    }

    public void UnRegister(Obstacle obstacle)
    {
        if (_obstacleKeyMap.Remove(obstacle, out var key))
        {
            _obstacleHash.Remove(obstacle, key);
        }
    }

    public void Query(Vector3 pos, List<SpatialEntry<Obstacle>> obstacle)
    {
        _obstacleHash.Query(pos, obstacle);
    }
    
    public void QueryForRadius(Vector3 center, float radius, List<Obstacle> buffer)
    {
        _obstacleHash.QueryForRadius(center, radius, buffer);
    }
}

[Serializable]
public struct ObstacleSetting
{
    private const string Description = "이 해시의 최대 판정 거리(influenceRadius, 적+장애물 반지름 합) 이상이어야 함";
    [SerializeField, Min(1), Tooltip(Description)] private int cellSize;
    
    public int CellSize => cellSize;
}