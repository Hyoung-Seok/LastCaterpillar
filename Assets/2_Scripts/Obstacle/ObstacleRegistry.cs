using System;
using System.Collections.Generic;
using UnityEngine;

public class ObstacleRegistry
{
    public float MaxObsBodyRadius {get; private set;}
    
    private readonly ObstacleSetting _setting;
    private readonly SpatialHash<Obstacle> _obstacleHash;

    public ObstacleRegistry(ObstacleSetting setting)
    {
        _setting = setting;
        _obstacleHash = new SpatialHash<Obstacle>(_setting.CellSize);
        
        GetObstacle();
    }

    public void Query(Vector3 pos, List<SpatialEntry<Obstacle>> obstacle)
    {
        _obstacleHash.Query(pos, obstacle);
    }
    
    public void QueryForRadius(Vector3 center, float radius, List<Obstacle> buffer)
    {
        _obstacleHash.QueryForRadius(center, radius, buffer);
    }

    private void GetObstacle()
    {
        var obsParent = _setting.Parent;

        if (obsParent == null)
        {
            return;
        }

        for (var i = 0; i < obsParent.childCount; ++i)
        {
            if (obsParent.GetChild(i).TryGetComponent(out Obstacle obstacle))
            {
                _obstacleHash.Insert(obstacle);
                MaxObsBodyRadius = Mathf.Max(MaxObsBodyRadius, obstacle.BodyRadius);
            }
        }
    }
}

[Serializable]
public struct ObstacleSetting
{
    private const string Description = "이 해시의 최대 판정 거리(influenceRadius, 적+장애물 반지름 합) 이상이어야 함";

    [SerializeField, Min(1), Tooltip(Description)] private int cellSize;
    [SerializeField] private Transform parent;
    
    public Transform Parent => parent;
    public int CellSize => cellSize;
}