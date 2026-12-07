using UnityEngine;

public class Registry : MonoBehaviour
{
    [SerializeField] private EnemyRegistrySetting enemySetting;
    [SerializeField] private ObstacleSetting obstacleSetting;

    public static EnemyRegistry Enemy => Instance?._enemyRegistry;
    public static ObstacleRegistry Obs => Instance?._obstacleRegistry;
    
    private static Registry _instance;
    private static bool _isDestroy = false;

    private EnemyRegistry _enemyRegistry;
    private ObstacleRegistry _obstacleRegistry;
    
    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Debug.LogError("Registry가 씬에 둘 이상 존재.");
            return;
        }
        
        _isDestroy = false;
        _instance = this;
        EnsureInit();
    }

    private void Update()
    {
        _enemyRegistry.Tick(Time.deltaTime);
    }
    
    private static Registry Instance
    {
        get
        {
            if (_isDestroy)
                return null;
            
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<Registry>();
                
                if (_instance == null)
                {
                    Debug.LogError($"{nameof(Registry)} not found.");
                    return null;
                }
            }
            
            _instance.EnsureInit();
            return _instance;
        }
    }
    
    private void EnsureInit()
    {
        if (_obstacleRegistry != null)
            return;
        
        _obstacleRegistry = new ObstacleRegistry(obstacleSetting);
        _enemyRegistry = new EnemyRegistry(enemySetting, _obstacleRegistry);
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
            _isDestroy = true;
        }
    }

    private void OnValidate()
    {
        if (enemySetting.AtkTarget == null)
        {
            Debug.LogWarning("Enemy의 공격 대상이 비어있습니다");
        }
    }
}
