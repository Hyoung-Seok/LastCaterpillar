using UnityEngine;

[RequireComponent(typeof(CityGenerator))]
public class CityCollisionBuilder : MonoBehaviour
{
    [Header("Boundary Wall")]
    [SerializeField] private Transform boundaryWallParent;
    [SerializeField] private GameObject boundaryWall;
    [SerializeField, Min(1)] private float wallHeight = 10f;

    [Header("Structure Area Collider Config")] 
    [SerializeField] private Transform blockColliderParent;
    [SerializeField] private float blockColliderHeight = 10f;

    private CityLayout _cityLayout;
    
    public void Create(CityLayout layout)
    {
        _cityLayout = layout;
        
        CreateBoundaryWalls(_cityLayout.PlayableBounds);
        CreateBlockColliders(_cityLayout.PlayableBounds);
    }

    public void Clear()
    {
        for (var i = boundaryWallParent.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(boundaryWallParent.GetChild(i).gameObject);
        }
        
        for (var i = blockColliderParent.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(blockColliderParent.GetChild(i).gameObject);
        }
    }
    
    private void CreateBoundaryWalls(RectInt bounds)
    {
        var leftBottom = _cityLayout.ConvertCellPosToPoint(bounds.xMin, bounds.yMin);
        var leftTop = _cityLayout.ConvertCellPosToPoint(bounds.xMin, bounds.yMax);
        var rightBottom = _cityLayout.ConvertCellPosToPoint(bounds.xMax, bounds.yMin);
        var rightTop = _cityLayout.ConvertCellPosToPoint(bounds.xMax, bounds.yMax);
        
        CreateBoundaryWall(leftBottom, leftTop, "LeftWall");
        CreateBoundaryWall(leftTop, rightTop, "TopWall");
        CreateBoundaryWall(rightTop, rightBottom, "RightWall");
        CreateBoundaryWall(rightBottom, leftBottom, "BottomWall");
    }
    
    private void CreateBoundaryWall(Vector3 start, Vector3 end, string objName)
    {
        var direction =  end - start;
        var wallWidth = direction.magnitude;
        
        var center = (start + end) * 0.5f;
        center.y = wallHeight * 0.5f;

        var wall = Instantiate(boundaryWall, boundaryWallParent);
        wall.transform.SetPositionAndRotation(center, Quaternion.LookRotation(Vector3.Cross(direction, Vector3.up)));
        wall.transform.localScale = new Vector3(wallWidth, wallHeight, 1);
        wall.name = objName;
    }
    
    private void CreateBlockColliders(RectInt bounds)
    {
        var visited = new bool[bounds.xMax * bounds.yMax];
        var yOffset = blockColliderHeight * 0.5f;
        var cSize = _cityLayout.CellSize;
        
        for (var y = bounds.yMin; y < bounds.yMax; y++)
        {
            for (var x = bounds.xMin; x < bounds.xMax; x++)
            {
                if(!IsBlockCell(x,y) || visited[y * bounds.xMax + x])
                    continue;
                
                var area = FindBlockRect(x, y);
                
                var minCellPos = _cityLayout.ConvertCellPosToPoint(area.xMin, area.yMin);
                var maxCellPos = _cityLayout.ConvertCellPosToPoint(area.xMax, area.yMax);
                
                var center = (minCellPos + maxCellPos) * 0.5f;
                center.y = yOffset;
                
                var col = new GameObject($"BlockCollider_{x}_{y}").AddComponent<BoxCollider>();
                col.transform.parent = blockColliderParent;
                col.transform.SetPositionAndRotation(center, Quaternion.identity);
                col.size = new Vector3(area.width * cSize, blockColliderHeight, area.height * cSize);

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

    private RectInt FindBlockRect(int x, int y)
    {
        var ex = x;
        var ey = y;

        while (ex < _cityLayout.PlayableBounds.xMax && IsBlockCell(ex, y))
            ex++;

        while (ey < _cityLayout.PlayableBounds.yMax && IsBlockCell(x, ey))
            ey++;
        
        return new RectInt(x, y, ex - x, ey - y);
    }

    private bool IsBlockCell(int x, int y) => _cityLayout.Cells[x, y] is not
        (ECellType.Road or ECellType.CatWalk);
}
