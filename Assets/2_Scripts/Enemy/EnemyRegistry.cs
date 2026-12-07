using System;
using UnityEngine;
using System.Collections.Generic;
using Unity.Profiling;

public class EnemyRegistry
{
    private readonly EnemyRegistrySetting _setting;
    private readonly ObstacleRegistry _obsRegistry;
    
    private readonly List<Enemy> _enemyList;
    private readonly List<IRepulsionReceiver> _repulsionsReceivers;
    private readonly List<EnemyGroup> _fieldEnemyGroup;
    
    private readonly List<Enemy> _pendingRemove;
    private readonly List<EnemyGroup> _pendingGroup;
    
    private readonly SpatialHash<Enemy> _enemyHash;
    private readonly List<SpatialEntry<Enemy>> _enemyBuffer;
    private readonly List<SpatialEntry<Obstacle>> _obstacleBuffer;

    private static readonly ProfilerMarker s_Prepare = new ("EnemyRegister.Prepare");
    private static readonly ProfilerMarker s_GroupTick = new ("EnemyRegister.GroupTick");
    private static readonly ProfilerMarker s_HashInsert = new("EnemyRegister.HashInsert");
    private static readonly ProfilerMarker s_Repulsion = new ("EnemyRegister.Repulsion");
    private static readonly ProfilerMarker s_MoveAll = new("EnemyRegister.MoveAll");

    public EnemyRegistry(EnemyRegistrySetting setting, ObstacleRegistry obsRegistry)
    {
        _setting = setting;
        _obsRegistry = obsRegistry;
        
        _enemyList = new List<Enemy>();
        _repulsionsReceivers = new List<IRepulsionReceiver>();
        _fieldEnemyGroup = new List<EnemyGroup>();
        
        _pendingRemove = new List<Enemy>();
        _pendingGroup = new List<EnemyGroup>();

        _enemyHash = new SpatialHash<Enemy>(setting.CellSize);
        _enemyBuffer = new List<SpatialEntry<Enemy>>();
        _obstacleBuffer = new List<SpatialEntry<Obstacle>>();
    }
    
    public void Register(Enemy enemy)
    {
        _enemyList.Add(enemy);
        
        if(enemy is IRepulsionReceiver r)
            _repulsionsReceivers.Add(r);
        
        if(enemy.AtkController != null)
            enemy.AtkController.SetEnemyAtkTarget(_setting.AtkTarget);
    }
    
    public void UnRegister(Enemy enemy)
    {
        _pendingRemove.Add(enemy);
    }

    public void RegisterEnemyGroup(EnemyGroup group)
    {
        _fieldEnemyGroup.Add(group);
    }

    public void UnRegisterEnemyGroup(EnemyGroup group)
    {
        _pendingGroup.Add(group);
    }
    
    public void QueryForRadius(Vector3 center, float radius, List<Enemy> buffer)
    {
        _enemyHash.QueryForRadius(center, radius, buffer);   
    }

    public void Tick(float dt)
    {
        using (s_Prepare.Auto())
        {
            _enemyHash.Clear();
            FlushPending();
        }

        using (s_GroupTick.Auto())
        {
            foreach (var group in _fieldEnemyGroup)
            {
                group.Tick(Time.time);
            }
        }

        using (s_HashInsert.Auto())
        {
            foreach (var e in _enemyList)
            {
                _enemyHash.Insert(e);
            }
        }

        using (s_Repulsion.Auto())
        {
            foreach (var self in _repulsionsReceivers)
            {
                var selfPos = self.Position;
                var selfBodyRadius = self.BodyRadius;
                var selfMass = self.Mass;
                
                _enemyHash.Query(selfPos, _enemyBuffer);
                _obsRegistry.Query(selfPos, _obstacleBuffer);
                
                // 분리
                var correction = Vector3.zero;   // 이번 프레임에 내가 물러나야 할 변위
                var overlapCount = 0;                   // 몇 마리와 겹쳤나(나중에 평균 낼 때 사용) 
                
                // 조향
                var sepForce = Vector3.zero;     // 조향력
                var steerCount = 0;
                
                var obsForce = Vector3.zero;

                foreach (var other in _enemyBuffer)
                {
                    if (ReferenceEquals(other.Item, self)) continue;

                    var away = selfPos - other.Pos;
                    away.y = 0f;
                    var sqrD = away.sqrMagnitude;
                    
                    var rMin = selfBodyRadius + other.Item.BodyRadius;
                    var reach = Mathf.Max(other.Item.InfluenceRadius, rMin);

                    // 조향·보정 어느 쪽 범위에도 없으면 생략
                    if(sqrD >= reach * reach) continue;
                    if(sqrD < 1e-8f) continue;

                    var d = Mathf.Sqrt(sqrD);
             
                    // 조향 (닿기 전부터)
                    if (TryCalculateSteering(away, d, other.Item, out var f))
                    {
                        sepForce += f;
                        steerCount++;
                    }
                    
                    if(sqrD >= rMin * rMin) continue;   // 겹치지 않았으면 생략
                    
                    // 보정(닿았을 때만)
                    var penetration = rMin - d;
                    var share = other.Item.Mass / (selfMass + other.Item.Mass);
                    correction += (away / d) * (penetration * share);
                    overlapCount++;
                }

                if (overlapCount > 0)
                    correction /= overlapCount;

                if (steerCount > 0)
                    sepForce /= steerCount;

                var obsCorrection = Vector3.zero;
                var obsOverlapCount = 0;

                foreach (var obs in _obstacleBuffer)
                {
                    var away = selfPos - obs.Pos;
                    away.y = 0;
                    var d = away.magnitude;
                    var rMin = selfBodyRadius + obs.Item.BodyRadius;

                    if (d < rMin && d > 0.0001f)
                    {
                        obsCorrection += (away / d) * (rMin - d);
                        obsOverlapCount++;
                    }

                    if (TryCalculateSteering(away, d, obs.Item, out var f))
                    {
                        obsForce += f;
                    }
                }

                if (obsOverlapCount > 0)
                    obsCorrection /= obsOverlapCount;

                correction += obsCorrection;
                self.ApplyRepulsion(sepForce, correction, obsForce);
            }
        }

        using (s_MoveAll.Auto())
        {
            foreach (var e in _enemyList)
            {
                if (!e.IsDead)
                    e.Move(dt);
            }
        }

        FlushPending();
    }
    
    // 장애물 조향 계산
    private bool TryCalculateSteering(Vector3 away, float dist, ISteeringSource item,
        out Vector3 force)
    {
        if (dist < 0.0001f || dist >= item.InfluenceRadius)
        {
            force = Vector3.zero;
            return false;
        }
        
        force = (away / dist) * (1 - dist / item.InfluenceRadius);
        return true;
    }

    private void FlushPending()
    {
        foreach (var e in _pendingRemove)
        {
            _enemyList.Remove(e);
            if(e is IRepulsionReceiver r) _repulsionsReceivers.Remove(r);
        }

        foreach (var g in _pendingGroup)
        {
            _fieldEnemyGroup.Remove(g);
        }
        
        _pendingRemove.Clear();
        _pendingGroup.Clear();
    }
}

[Serializable]
public struct EnemyRegistrySetting
{
    private const string Description = "가장 큰 적의 지름(BodyRadius × 2) 이상이어야 함";
    
    [SerializeField, Min(1), Tooltip(Description)] private int cellSize;
    [SerializeField] private PlayerHull atkTarget;

    public int CellSize => cellSize;
    public PlayerHull AtkTarget => atkTarget;
}