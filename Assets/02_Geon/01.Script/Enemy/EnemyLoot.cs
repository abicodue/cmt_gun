using UnityEngine;

/// <summary>
/// 몬스터 사망 시 아이템 드롭 로직을 전담하는 컴포넌트.
/// EnemyHealth로부터 사망 통보를 받으면, SO_EnemyData의 드롭 테이블을 순회하며
/// 확률 계산 후 필드에 아이템을 생성한다.
/// 
/// [SRP] EnemyController로부터 분리된 단일 책임 컴포넌트.
/// </summary>
public class EnemyLoot : MonoBehaviour
{
    // ─── 외부 컴포넌트 참조 ───
    private EnemyController controller;

    [Header("발헤임 스타일 드롭 연출")]
    [Tooltip("사망 후 아이템이 튀어나오기까지 대기하는 시간 (초)")]
    public float dropDelay = 2.0f;
    [Tooltip("아이템이 튀어나올 때 재생될 파티클/이펙트 프리팹 (선택사항)")]
    public GameObject dropEffectPrefab;

    private void Start()
    {
        controller = GetComponent<EnemyController>();
    }

    // ───────────────────────────────────────────
    //  아이템 드롭
    // ───────────────────────────────────────────

    /// <summary>
    /// EnemyHealth.Die()에서 호출되며, 발헤임 스타일의 지연 드롭 코루틴을 시작한다.
    /// </summary>
    public void DropItems()
    {
        StartCoroutine(DropItemsCoroutine());
    }

    private System.Collections.IEnumerator DropItemsCoroutine()
    {
        Debug.Log($"[EnemyLoot] 드랍 코루틴 시작! 대기 시간: {dropDelay}초");

        // 1. 발헤임 스타일: 사망 후 일정 시간 대기 (적이 소멸되는 연출을 기다림)
        yield return new WaitForSeconds(dropDelay);

        Debug.Log("[EnemyLoot] 대기 시간 완료! 아이템 드랍을 시도합니다.");

        // 2. 아이템이 튀어나오기 직전에 펑 터지는 이펙트 재생 (설정된 경우)
        if (dropEffectPrefab != null)
        {
            Instantiate(dropEffectPrefab, transform.position, Quaternion.identity);
        }

        // 3. 기존 아이템 스폰 로직 실행
        SO_EnemyData data = controller.EnemyData;

        if (data == null)
        {
            Debug.LogError("[EnemyLoot] 실패: EnemyData가 없습니다!");
            yield break;
        }

        if (data.dropTable == null || data.dropTable.Count == 0)
        {
            Debug.LogWarning("[EnemyLoot] 실패: 몬스터의 드랍 테이블이 비어있습니다!");
            yield break;
        }

        Debug.Log($"[EnemyLoot] 드랍 테이블 항목 개수: {data.dropTable.Count}");

        foreach (DropReward drop in data.dropTable)
        {
            // 드롭 확률 체크 (0.0 ~ 100.0)
            float randomChance = Random.Range(0f, 100f);
            Debug.Log($"[EnemyLoot] 확률 굴림: {randomChance:F1} / 요구 확률: {drop.dropChance}");

            // 확률에 당첨되었다면!
            if (randomChance <= drop.dropChance)
            {
                // 예외 처리: 데이터나 프리팹이 안 들어가 있으면 패스
                if (drop.itemData == null)
                {
                    Debug.LogWarning("[EnemyLoot] 스킵: 빈칸(ItemData)이 들어있습니다.");
                    continue;
                }

                if (drop.itemData.worldPrefab == null)
                {
                    Debug.LogError($"[EnemyLoot] 실패: {drop.itemData.name} SO 파일 안에 World Prefab이 비어있습니다!");
                    continue;
                }

                // 최소~최대 개수 사이에서 랜덤으로 드롭할 개수 결정
                int dropAmount = Random.Range(drop.minAmount, drop.maxAmount + 1);
                Debug.Log($"[EnemyLoot] 성공! {drop.itemData.name} 아이템을 총 {dropAmount}개 드랍합니다.");

                // [최적화] 50개를 50개의 3D 모델로 만들면 렉이 걸리므로, 시각적 스폰 개수는 최대 3개로 제한합니다.
                int visualSpawnCount = Mathf.Min(dropAmount, 3);
                int amountPerItem = dropAmount / visualSpawnCount;
                int remainder = dropAmount % visualSpawnCount; // 분배하고 남은 나머지

                // 개수만큼 필드에 생성
                for (int i = 0; i < visualSpawnCount; i++)
                {
                    Vector3 randomOffset = new Vector3(
                        Random.Range(-0.5f, 0.5f),
                        0.5f, // 바닥에 묻히지 않게 살짝 띄움
                        Random.Range(-0.5f, 0.5f)
                    );

                    Vector3 spawnPosition = transform.position + randomOffset;
                    GameObject spawnedItem = Instantiate(drop.itemData.worldPrefab, spawnPosition, Quaternion.identity);

                    // 이 3D 오브젝트가 실제로 품고 있는 '진짜 개수' 계산 (마지막 오브젝트에 나머지 몰아주기)
                    int finalAmount = amountPerItem + (i == visualSpawnCount - 1 ? remainder : 0);

                    // 나중에 팀원분이 WorldItem 스크립트를 이 프리팹에 달아주면, 
                    // 에러 없이 자동으로 내부 개수(Amount)가 50개 등 묶음으로 세팅되도록 안전하게 전달합니다!
                    spawnedItem.SendMessage("SetAmount", finalAmount, SendMessageOptions.DontRequireReceiver);
                }
            }
            else
            {
                Debug.Log("[EnemyLoot] 꽝! 확률에 당첨되지 않았습니다.");
            }
        }
    }
}