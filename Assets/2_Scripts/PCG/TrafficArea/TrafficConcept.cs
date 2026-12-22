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
    [SerializeField] private ConceptConfig config;
    
    public string Name => name;
    public IReadOnlyList<TrafficModule> Passable => passable;
    public IReadOnlyList<TrafficModule> NonPassable => nonPassable;
    public IReadOnlyList<TrafficModule> Fill => fill;
    public ConceptConfig Config => config;

    public TrafficConcept(string name, List<TrafficModule> passable, List<TrafficModule> nonPassable, List<TrafficModule> fill,
        ConceptConfig config)
    {
        this.name = name;
        this.passable = passable;
        this.nonPassable = nonPassable;
        this.fill = fill;
        this.config = config;
    }
}
