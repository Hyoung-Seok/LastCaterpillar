using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

public static class PcgUtility
{
    public static readonly Vector2Int[] Dirs =
    {
        Vector2Int.up,
        Vector2Int.down,
        Vector2Int.left,
        Vector2Int.right
    };
    
    public static void Shuffle<T>(List<T> list, Random prng)
    {
        for (var i = list.Count - 1; i > 0; --i)
        {
            var j = prng.Next(0, i + 1);
            
            (list[i],  list[j]) = (list[j], list[i]);
        }
    }
}
