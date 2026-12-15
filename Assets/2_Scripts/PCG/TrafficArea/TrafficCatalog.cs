using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "TrafficCatalog", menuName = "TrafficArea/Catalog")]
public class TrafficCatalog : ScriptableObject
{
    [SerializeField] private List<TrafficConcept> concepts = new();

    public IReadOnlyList<TrafficConcept> Concepts => concepts;

    public void SetConcepts(List<TrafficConcept> concepts)
    {
        this.concepts = concepts;
    }
}
    