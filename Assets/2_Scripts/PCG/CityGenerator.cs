using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

public class CityGenerator : MonoBehaviour
{
    public CityLayout CityLayout { get; private set; }
    public bool LiveDebugMode => liveDebugMode;
    public const int NormalRoadWidth = 2;
    public const int WideRoadWidth = 4;
    
    [Header("Debug")] 
    [SerializeField] private bool liveDebugMode;
    [SerializeField] private bool isGenerateBuilding;
    
    [Header("Components")]
    [SerializeField] private CityBuilder cityBuilder;
    [SerializeField] private RoadGenerator roadGenerator;

    [Header("City Config")] 
    [SerializeField] private int seed;
    [SerializeField, Min(1)] private int width;
    [SerializeField, Min(2)] private int height;
    [SerializeField, Min(0)] private int marginPerSide;
    [SerializeField, Min(1)] private int cellSize;
    [SerializeField, Min(0)] private int roadStartDepth;

    [Header("Road Config")] 
    [SerializeField, Min(1)] private int roadMinGap;
    [SerializeField, Min(1)] private int roadMaxGap;
    [SerializeField, Min(1)] private int buildingBandDepth = 3;

    [Header("Area Config")]
    [SerializeField] private AreaConfig areaConfig;

    [Header("Ground Config")] 
    [SerializeField] private Renderer cityGround;
    [SerializeField, Min(1f)] private float tileSize;
    [SerializeField] private float groundYPos = 0f;
    
    [Header("Boundary Wall")]
    [SerializeField] private GameObject boundaryWall;
    [SerializeField, Min(1)] private float wallYScale = 10f;

    [Header("Structure Area Collider Config")] 
    [SerializeField] private Transform structureColliderParent;
    [SerializeField] private float structureColliderYScale = 10f;

    
    private Random _prng;

    private void Awake()
    {
        GenerateCity();
    }

    public void GenerateCity()
    {
        DestroyStructure();
        
        _prng = new Random(seed);
        CityLayout = new CityLayout(seed, width, height, marginPerSide, cellSize);
        var areaGenerator = new AreaGenerator(_prng, CityLayout, areaConfig, buildingBandDepth);
        
        GenerateRoad();
        areaGenerator.GenerateArea();
        
        if(isGenerateBuilding)
            cityBuilder.GenerateBuilding(CityLayout, buildingBandDepth);
        
        PlaceGround();
        CreateWalls(CityLayout.PlayableBounds);
        CreateStructureAreaCollider(CityLayout.PlayableBounds);
    }

    public void DestroyStructure()
    {
        var roadParent = roadGenerator.RoadParent;
        var buildingParent = cityBuilder.BuildingParent;

        for (var i = roadParent.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(roadParent.GetChild(i).gameObject);
        }

        for (var i = buildingParent.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(buildingParent.GetChild(i).gameObject);
        }

        for (var i = structureColliderParent.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(structureColliderParent.GetChild(i).gameObject);
        }
    }

    public void UpdateAssetData()
    {
        cityBuilder.UpdateAssetData();
    }

    private void GenerateRoad()
    {
        var horizontal = ChoseRoadLine(CityLayout.Height);
        var vertical = ChoseRoadLine(CityLayout.Width);

        var horizontalHash = new HashSet<int>();
        var verticalHash = new HashSet<int>();
        
        foreach (var h in horizontal)
        {
            for (var w = 0; w < h.width; ++w)
            {
                var yy = h.startPos + w;
                horizontalHash.Add(yy);
                
                if(yy >= CityLayout.Height) continue;
                
                for (var x = 0; x < CityLayout.Width; ++x)
                {
                    CityLayout.Cells[x, yy] = ECellType.Road;
                }
            }
        }

        foreach (var v in vertical)
        {
            for (var w = 0; w < v.width; ++w)
            {
                var xx = v.startPos + w;
                verticalHash.Add(xx);
                
                if(xx >= CityLayout.Width) continue;

                for (var y = 0; y < CityLayout.Height; ++y)
                {
                    CityLayout.Cells[xx, y] = ECellType.Road;
                }
            }
        }

        foreach (var h in horizontal)
        {
            for (var x = 0; x < CityLayout.Width; ++x)
            {
                var up = h.startPos + h.width;
                var down = h.startPos - 1;
                
                if (up < CityLayout.Height && CityLayout.Cells[x, up] == ECellType.Empty) 
                    CityLayout.Cells[x, up] = ECellType.CatWalk;
                if (down >= 0 && CityLayout.Cells[x, down] == ECellType.Empty)
                    CityLayout.Cells[x, down] = ECellType.CatWalk;
            }
        }

        foreach (var v in vertical)
        {
            for (var y = 0; y < CityLayout.Height; ++y)
            {
                var left = v.startPos - 1;
                var right = v.startPos + v.width;

                if (left >= 0 && CityLayout.Cells[left, y] == ECellType.Empty)
                    CityLayout.Cells[left, y] = ECellType.CatWalk;
                if (right < CityLayout.Width && CityLayout.Cells[right, y] == ECellType.Empty)
                    CityLayout.Cells[right, y] = ECellType.CatWalk;
            }
        }

        roadGenerator.GenerateRoad(horizontal, verticalHash, false, CityLayout);
        roadGenerator.GenerateRoad(vertical, horizontalHash, true, CityLayout);
        roadGenerator.GenerateCrossRoad(horizontal, vertical, cellSize);
        roadGenerator.GenerateCatWalk(CityLayout);
    }
    
    private List<(int startPos, int width)> ChoseRoadLine(int length)
    {
        var result = new List<(int startPos, int width)>();
        var cur = roadStartDepth;

        while (cur < length - roadStartDepth)
        {
            var roadWidth = _prng.Next(0, 2) == 0 ? NormalRoadWidth : WideRoadWidth;

            if (cur + roadWidth > length)
            {
                roadWidth = NormalRoadWidth;
            }
            
            result.Add((cur, roadWidth));
            cur += _prng.Next(roadMinGap, roadMaxGap + 1) + roadWidth;
        }

        return result;
    }

    private void PlaceGround()
    {
        if (cityGround == null)
            return;
        
        var sizeX = CityLayout.Width * cellSize;
        var sizeZ = CityLayout.Height * cellSize;
        var halfCellSize = cellSize / 2f;
        var center = new Vector3((CityLayout.Width - 1) * halfCellSize, groundYPos, (CityLayout.Height - 1) * halfCellSize);
        
        cityGround.transform.SetPositionAndRotation(center, Quaternion.Euler(90f, 0f, 0f));
        cityGround.transform.localScale = new Vector3(sizeX, sizeZ, 1);

        var mpb = new MaterialPropertyBlock();
        
        cityGround.GetPropertyBlock(mpb);
        mpb.SetVector(Shader.PropertyToID("_BaseMap_ST"), 
            new Vector4(sizeX / tileSize, sizeZ / tileSize, 0f, 0f));
        cityGround.SetPropertyBlock(mpb);
    }

    private void CreateWalls(RectInt bounds)
    {
        var leftBottom = CityLayout.ConvertCellPosToPoint(bounds.xMin, bounds.yMin);
        var leftTop = CityLayout.ConvertCellPosToPoint(bounds.xMin, bounds.yMax);
        var rightBottom = CityLayout.ConvertCellPosToPoint(bounds.xMax, bounds.yMin);
        var rightTop = CityLayout.ConvertCellPosToPoint(bounds.xMax, bounds.yMax);
        
        CreateWall(leftBottom, leftTop, "LeftWall");
        CreateWall(leftTop, rightTop, "TopWall");
        CreateWall(rightTop, rightBottom, "RightWall");
        CreateWall(rightBottom, leftBottom, "BottomWall");
    }
    
    private void CreateWall(Vector3 start, Vector3 end, string objName)
    {
        var direction =  end - start;
        var wallWidth = direction.magnitude;
        
        var center = (start + end) * 0.5f;
        center.y = wallYScale * 0.5f;

        var wall = Instantiate(boundaryWall, cityBuilder.BuildingParent);
        wall.transform.SetPositionAndRotation(center, Quaternion.LookRotation(Vector3.Cross(direction, Vector3.up)));
        wall.transform.localScale = new Vector3(wallWidth, wallYScale, 1);
        wall.name = objName;
    }

    private void CreateStructureAreaCollider(RectInt bounds)
    {
        var visited = new bool[bounds.xMax * bounds.yMax];
        var yOffset = structureColliderYScale * 0.5f;
        var cSize = CityLayout.CellSize;
        
        for (var y = bounds.yMin; y < bounds.yMax; y++)
        {
            for (var x = bounds.xMin; x < bounds.xMax; x++)
            {
                if(!IsStructureCell(x,y) || visited[y * bounds.xMax + x])
                    continue;
                
                var area = FindStructureArea(x, y);
                
                var minCellPos = CityLayout.ConvertCellPosToPoint(area.xMin, area.yMin);
                var maxCellPos = CityLayout.ConvertCellPosToPoint(area.xMax, area.yMax);
                
                var center = (minCellPos + maxCellPos) * 0.5f;
                center.y = yOffset;
                
                var col = new GameObject($"BlockCollider_{x}_{y}").AddComponent<BoxCollider>();
                col.transform.parent = structureColliderParent;
                col.transform.SetPositionAndRotation(center, Quaternion.identity);
                col.size = new Vector3(area.width * cSize, structureColliderYScale, area.height * cSize);

                for (var vx = area.xMin; vx < area.xMax; vx++)
                {
                    for (var vy = area.yMin; vy < area.yMax; vy++)
                    {
                        visited[vy * bounds.xMax + vx] = true;
                    }
                }
            }
        }
    }

    private RectInt FindStructureArea(int x, int y)
    {
        var ex = x;
        var ey = y;

        while (ex < CityLayout.PlayableBounds.xMax && IsStructureCell(ex, y))
            ex++;

        while (ey < CityLayout.PlayableBounds.yMax && IsStructureCell(x, ey))
            ey++;
        
        return new RectInt(x, y, ex - x, ey - y);
    }

    private bool IsStructureCell(int x, int y) => CityLayout.Cells[x, y] is not
        (ECellType.Road or ECellType.CatWalk);
    
    private void OnValidate()
    {
        if (roadMinGap > roadMaxGap)
        {
            roadMinGap = roadMaxGap;
        }
    }
}

[Serializable]
public class SeedConfig
{
    public ECellType Type;
    [Range(0.1f, 1f)] public float Weight = 0.1f;
}
