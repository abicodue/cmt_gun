using UnityEngine;
using UnityEngine.Pool;

public class EnemyHpUIManager : MonoBehaviour
{
    public static EnemyHpUIManager Instance { get; private set; }

    [Header("Settings")]
    [Tooltip("씬에 배치해둔 FloatingHpUI 프리팹을 연결하세요.")]
    public FloatingHpUI hpUiPrefab;

    [Tooltip("체력바들이 생성될 부모 Canvas (보통 스크린 스페이스 캔버스)")]
    public Transform canvasContainer;

    [Header("Distance Culling")]
    [Tooltip("카메라와의 거리가 이 값 이상이면 체력바를 렌더링하지 않습니다.")]
    public float maxVisibleDistance = 30f;

    // 유니티 공식 ObjectPool (버전 2021+)
    private IObjectPool<FloatingHpUI> hpPool;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            InitializePool();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void InitializePool()
    {
        hpPool = new ObjectPool<FloatingHpUI>(
            createFunc: CreatePooledItem,
            actionOnGet: OnTakeFromPool,
            actionOnRelease: OnReturnedToPool,
            actionOnDestroy: OnDestroyPoolObject,
            collectionCheck: false,
            defaultCapacity: 20,
            maxSize: 100
        );
    }

    // 1. 새 오브젝트 생성 (최초에 모자랄 때만 호출됨)
    private FloatingHpUI CreatePooledItem()
    {
        FloatingHpUI uiInstance = Instantiate(hpUiPrefab, canvasContainer);
        // 반납용 콜백 연결 (UI가 자기 자신을 반납할 수 있게 함)
        uiInstance.SetupPoolCallback(ReleaseHpBar);
        return uiInstance;
    }

    // 2. 풀에서 꺼낼 때
    private void OnTakeFromPool(FloatingHpUI uiInstance)
    {
        uiInstance.gameObject.SetActive(true);
    }

    // 3. 풀로 반납할 때 (Zero GC의 핵심)
    private void OnReturnedToPool(FloatingHpUI uiInstance)
    {
        uiInstance.gameObject.SetActive(false);
    }

    // 4. 최대 용량(maxSize) 초과 시 파괴
    private void OnDestroyPoolObject(FloatingHpUI uiInstance)
    {
        Destroy(uiInstance.gameObject);
    }

    /// <summary>
    /// 외부(EnemyHealth)에서 체력바를 요청할 때 호출합니다.
    /// </summary>
    public IEnemyHpUI GetHpBar()
    {
        return hpPool.Get();
    }

    /// <summary>
    /// UI 내부에서 호출하여 자신을 반납합니다.
    /// </summary>
    private void ReleaseHpBar(FloatingHpUI uiInstance)
    {
        hpPool.Release(uiInstance);
    }
}
