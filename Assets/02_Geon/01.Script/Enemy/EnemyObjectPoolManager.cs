using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class PoolInfo
{
    public string poolName;       // 프리팹 이름표 (예: "Arrow_Skeleton", "Arrow_Goblin")
    public GameObject prefab;     // 생성할 원본 프리팹
    public int initialSize = 10;  // 초기에 미리 만들어둘 개수
}

public class EnemyObjectPoolManager : MonoBehaviour
{
    public static EnemyObjectPoolManager Instance { get; private set; }

    [Header("Pool Settings")]
    public List<PoolInfo> pools = new List<PoolInfo>();

    // 딕셔너리: 이름표(string)를 넣으면 해당 큐(Queue)를 찾아줌
    private Dictionary<string, Queue<GameObject>> poolDictionary;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            InitializePools();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void InitializePools()
    {
        poolDictionary = new Dictionary<string, Queue<GameObject>>();

        foreach (PoolInfo pool in pools)
        {
            if (pool.prefab == null) continue;

            Queue<GameObject> objectQueue = new Queue<GameObject>();

            // 지정된 갯수만큼 미리 생성해서 큐에 담아둠
            for (int i = 0; i < pool.initialSize; i++)
            {
                GameObject obj = Instantiate(pool.prefab, transform);
                obj.name = pool.poolName; // 프리팹 원본 이름이나 지정된 이름으로 통일 (반납 시 활용)
                obj.SetActive(false);
                objectQueue.Enqueue(obj);
            }

            poolDictionary.Add(pool.poolName, objectQueue);
        }
    }

    /// <summary>
    /// 이름표를 입력하면 해당 큐에서 꺼내주는 함수
    /// </summary>
    public GameObject GetObject(string poolName)
    {
        if (!poolDictionary.ContainsKey(poolName))
        {
            Debug.LogWarning($"[EnemyObjectPoolManager] '{poolName}' 이라는 이름의 풀이 없습니다!");
            return null;
        }

        Queue<GameObject> objectQueue = poolDictionary[poolName];

        if (objectQueue.Count > 0)
        {
            // 큐에 남은 게 있다면 꺼내서 반환
            GameObject obj = objectQueue.Dequeue();
            obj.SetActive(true);
            obj.transform.SetParent(null); // 최상단으로 분리
            return obj;
        }
        else
        {
            // 큐가 다 비었다면 새롭게 하나 더 만들어서 반환 (유동적인 확장)
            PoolInfo targetPool = pools.Find(p => p.poolName == poolName);
            if (targetPool != null)
            {
                GameObject newObj = Instantiate(targetPool.prefab);
                newObj.name = poolName; // 반납할 때 헷갈리지 않게 이름 통일
                newObj.SetActive(true);
                return newObj;
            }
            return null;
        }
    }

    /// <summary>
    /// 투사체 사용이 끝난 후 다시 딕셔너리 풀에 반납하는 함수
    /// </summary>
    public void ReturnObject(string poolName, GameObject obj)
    {
        if (!poolDictionary.ContainsKey(poolName))
        {
            Debug.LogWarning($"[EnemyObjectPoolManager] '{poolName}' 풀을 찾지 못해 임시 파괴합니다.");
            Destroy(obj);
            return;
        }

        // 비활성화 및 매니저 자식으로 편입
        obj.SetActive(false);
        obj.transform.SetParent(transform);
        obj.transform.position = Vector3.zero;
        
        // 큐에 다시 집어넣기
        poolDictionary[poolName].Enqueue(obj);
    }
}
