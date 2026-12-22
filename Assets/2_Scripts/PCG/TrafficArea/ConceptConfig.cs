using UnityEngine;

[CreateAssetMenu(fileName = "ConceptConfig", menuName = "TrafficArea/ConceptConfig")]
public class ConceptConfig : ScriptableObject
{
    [SerializeField, Range(0, 1f)] private float minFillRatio;
    [SerializeField, Range(0, 1f)] private float maxFillRatio;

    public float MinFillRatio => minFillRatio;
    public float MaxFillRatio => maxFillRatio;

    private void OnValidate()
    {
        if (minFillRatio > maxFillRatio)
        {
            maxFillRatio = Mathf.Max(minFillRatio, maxFillRatio);
        }
    }
}
