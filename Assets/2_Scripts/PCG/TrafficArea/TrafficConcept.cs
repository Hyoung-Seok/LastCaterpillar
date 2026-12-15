using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class TrafficConcept
{
    [SerializeField] private string name;
    [SerializeField] private List<TrafficModule> passable;
    [SerializeField] private List<TrafficModule> nonPassable;
    [SerializeField] private List<TrafficModule> fill;
    
    public string Name => name;
    public IReadOnlyList<TrafficModule> Passable => passable;
    public IReadOnlyList<TrafficModule> NonPassable => nonPassable;
    public IReadOnlyList<TrafficModule> Fill => fill;

    public TrafficConcept(string name, List<TrafficModule> passable, List<TrafficModule> nonPassable, List<TrafficModule> fill)
    {
        this.name = name;
        this.passable = passable;
        this.nonPassable = nonPassable;
        this.fill = fill;
    }
}
