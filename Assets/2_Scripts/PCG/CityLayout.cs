using System.Collections.Generic;
using UnityEngine;

public class CityLayout
{
    public int Seed { get; private set; }
    public int Width { get; private set; }
    public int Height { get; private set; }
    public RectInt PlayableBounds { get; }
    public int CellSize { get; private set; }
    public List<(int startPos, int width)> HorizontalRoad {get; private set;}
    public List<(int startPos, int width)> VerticalRoad {get; private set;}
    public List<TrafficArea> TrafficAreas { get; private set;}
    public readonly ECellType[,] Cells;
    
    public CityLayout(int seed, int playableWidth, int playableHeight, int marginPerSide, int cellSize)
    {
        Seed = seed;
        Width = playableWidth + (marginPerSide * 2);
        Height = playableHeight + (marginPerSide * 2);
        CellSize = cellSize;
        
        PlayableBounds = new RectInt(marginPerSide, marginPerSide, 
            playableWidth, playableHeight);
        
        Cells = new ECellType[Width, Height];
    }

    public Vector3 ConvertCellPosToWorld(int x, int y)
    {
        return new Vector3(x * CellSize, 0f, y * CellSize);
    }

    public static Vector3 ConvertCellPosToWorld(int x, int y, int cellSize)
    {
        return new Vector3(x * cellSize, 0f, y * cellSize);
    }

    public Vector2Int ConvertWorldToCellPos(Vector3 pos)
    {
        return new Vector2Int(Mathf.RoundToInt(pos.x / CellSize), Mathf.RoundToInt(pos.z / CellSize));
    }
    
    public Vector3 ConvertCellPosToPoint(int x, int y)
    {
        var pos = ConvertCellPosToWorld(x, y);
        var point = new Vector3(pos.x - CellSize / 2f, pos.y, pos.z - CellSize / 2f);
        
        return point;
    }

    public void SetRoad(List<(int startPos, int width)> horizontalRoad, List<(int startPos, int width)> verticalRoad)
    {
        HorizontalRoad = horizontalRoad;
        VerticalRoad = verticalRoad;
    }
    
    public void SetTrafficArea(List<TrafficArea> trafficArea) => TrafficAreas = trafficArea;
    
    public Vector2Int? NearRoadDirection(int x, int y, int depth, System.Random rng)
    {
        Vector2Int[] dirs =
        {
            Vector2Int.up,
            Vector2Int.down,
            Vector2Int.left,
            Vector2Int.right
        };

        for (var i = 1; i <= depth; ++i)
        {
            var candidates = new List<Vector2Int>();

            foreach (var dir in dirs)
            {
                var cx = x + dir.x * i;
                var cy = y + dir.y * i;
                
                if(cx < 0 || cy < 0 || cx >= Width || cy >= Height) continue;
                if(Cells[cx, cy] is ECellType.Road or ECellType.CatWalk) candidates.Add(dir);
            }
            
            if(candidates.Count > 0)
                return candidates[rng.Next(candidates.Count)];
        }

        return null;
    }
}
