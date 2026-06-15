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

    private void Start()
    {
        controller = GetComponent<EnemyController>();
    }

    // ───────────────────────────────────────────
    //  아이템 드롭
    // ───────────────────────────────────────────

    /// <summary>
    /// 드롭 테이블을 순회하며 확률에 따라 아이템을 생성한다.
    /// EnemyHealth.Die()에서 호출된다.
    /// </summary>
    public void DropItems()
    {
        SO_EnemyData data = controller.EnemyData;

        if (data.dropTable == null || data.dropTable.Count == 0) return;

        foreach (DropReward drop in data.dropTable)
        {
            // 1. 드롭 확률 체크 (0.0 ~ 100.0)
            float randomChance = Random.Range(0f, 100f);

            // 확률에 당첨되었다면!
            if (randomChance <= drop.dropChance)
            {
                // 예외 처리: 데이터나 프리팹이 안 들어가 있으면 패스
                if (drop.itemData == null || drop.itemData.worldPrefab == null) continue;

                // 2. 최소~최대 개수 사이에서 랜덤으로 드롭할 개수 결정
                int dropAmount = Random.Range(drop.minAmount, drop.maxAmount + 1);

                // 3. 개수만큼 필드에 생성 (동전이 여러 개 흩어지게 연출)
                for (int i = 0; i < dropAmount; i++)
                {
                    // 몬스터 위치를 기준으로 좁은 반경 안에 흩어지도록 좌표 계산
                    Vector3 randomOffset = new Vector3(
                        Random.Range(-0.5f, 0.5f),
                        0.5f, // 바닥에 묻히지 않게 살짝 띄움
                        Random.Range(-0.5f, 0.5f)
                    );

                    Vector3 spawnPosition = transform.position + randomOffset;

                    // 실제 필드에 아이템(프리팹) 생성
                    Instantiate(drop.itemData.worldPrefab, spawnPosition, Quaternion.identity);
                }
            }
        }
    }
}
