using UnityEngine;

/// <summary>
/// 소비 아이템(소모품) 사용을 제어하는 컨트롤러.
/// PlayerInventory에서 아이템 ID로 조회 → SO_ConsumableData의 effectList를 순회하며 Apply()를 호출한다.
/// </summary>
/*
public class ItemUseController : MonoBehaviour
{
    [Header("=== 참조 연결 ===")]
    [SerializeField] private PlayerInventory playerInventory;

    private void Start()
    {
        if (playerInventory == null)
        {
            playerInventory = PlayerInventory.Instance;
        }

        if (playerInventory == null)
        {
            Debug.LogWarning("[ItemUseController] PlayerInventory를 찾을 수 없습니다.");
        }
    }

    /// <summary>
    /// 인벤토리의 특정 슬롯에 있는 아이템을 사용한다.
    /// 소비 아이템(SO_ConsumableData)만 사용 가능하며, effectList에 등록된 모든 효과를 순차 발동한다.
    /// </summary>
    /// <param name="itemId">사용할 아이템의 고유 식별 ID</param>
    /// <returns>사용 성공 여부</returns>
    public bool TryUseItem(string itemId)
    {
        if (playerInventory == null || string.IsNullOrWhiteSpace(itemId))
            return false;

        // 1. 인벤토리에 아이템이 최소 1개 있는지 확인
        if (!playerInventory.HasAtLeast(itemId, 1))
        {
            Debug.Log($"[ItemUseController] 아이템 '{itemId}'이(가) 인벤토리에 없습니다.");
            return false;
        }

        // 2. 카탈로그에서 SO 데이터를 조회
        if (!playerInventory.TryGetEntry(itemId, out SO_ItemData itemData))
        {
            Debug.LogWarning($"[ItemUseController] 카탈로그에 '{itemId}'이(가) 등록되어 있지 않습니다.");
            return false;
        }

        // 3. 소비 아이템인지 타입 검사
        SO_ConsumableData consumable = itemData as SO_ConsumableData;
        if (consumable == null)
        {
            Debug.Log($"[ItemUseController] '{itemId}'은(는) 소비 아이템이 아닙니다.");
            return false;
        }

        // 4. effectList가 비어있는지 검사
        if (consumable.effectList == null || consumable.effectList.Length == 0)
        {
            Debug.LogWarning($"[ItemUseController] '{itemId}'의 effectList가 비어있습니다.");
            return false;
        }

        // 5. effectList 순회 → 각 효과를 플레이어에게 적용
        bool anyEffectApplied = false;
        foreach (ItemEffect effect in consumable.effectList)
        {
            if (effect == null) continue;

            if (effect.Apply(gameObject))
            {
                anyEffectApplied = true;
            }
        }

        // 6. 효과가 하나라도 성공했으면 인벤토리에서 1개 차감
        if (anyEffectApplied)
        {
            playerInventory.TryRemoveItems(itemId, 1);
            Debug.Log($"🧪 아이템 사용 완료: {itemId}");
        }

        return anyEffectApplied;
    }
}
*/
