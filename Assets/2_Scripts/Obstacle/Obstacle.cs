using System;
using UnityEngine;

public class Obstacle : MonoBehaviour, IRepulsionSource, ISteeringSource
{
    public Vector3 Position => transform.position;
    public float InfluenceRadius => influenceRadius;
    public float BodyRadius => bodyRadius;

    [SerializeField] private float influenceRadius = 1f;
    [SerializeField] private float bodyRadius = 0.3f;

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, InfluenceRadius);
        
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, BodyRadius);
    }

    private void OnEnable()
    {
        Registry.Obs.Register(this);
    }

    private void OnDisable()
    {
        Registry.Obs?.UnRegister(this);
    }
}
