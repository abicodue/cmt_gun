using System.Collections.Generic;
using UnityEngine;

public class ItemUseController : MonoBehaviour
{
    [SerializeField]
    private PlayerStatus playerStatus;

    [SerializeField]
    private ItemCatalogManager catalog;

    private void Awake()
    {
        if (catalog == null)
        {
            catalog = FindFirstObjectByType<ItemCatalogManager>();
        }

        if (playerStatus == null)
        {
            playerStatus = GetComponent<PlayerStatus>();
        }
    }

    public bool UseItem(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            return false;
        }

        /*
        [����] ���� �ϵ��ڵ� ��� ���

        if (itemId == "hp_potion")
        {
            playerStatus.RecoverHp(10);
            return true;
        }

        if (itemId == "stamina_potion")
        {
            playerStatus.RecoverStamina(5);
            return true;
        }
        */

        if (catalog == null || !catalog.TryGetItemData(itemId, out SO_ItemData itemData))
        {
            Debug.Log($"[ItemUse] ��ϵ��� ���� �������Դϴ�: {itemId}");
            return false;
        }

        if (!itemData.canUse)
        {
            Debug.Log($"[ItemUse] {itemData.DisplayName}/    Դϴ.");
            return false;
        }

        List<ItemEffect> targetEffects = new List<ItemEffect>();
        
        if (itemData.effects != null)
        {
            targetEffects.AddRange(itemData.effects);
        }

        if (itemData is SO_ConsumableData consumableData && consumableData.effectList != null)
        {
            targetEffects.AddRange(consumableData.effectList);
        }

        if (targetEffects.Count == 0)
        {
            Debug.Log($"[ItemUse] {itemData.DisplayName}에 아무 효과가 없습니다.");
            return false;
        }

        // [add] 모든 효과에 대해 사전 검사한다. 하나라도 불가능하면 아이템 사용 전체를 취소한다.
        foreach (ItemEffect effect in targetEffects)
        {
            if (effect is IItemEffectApplyCondition condition &&
                !condition.CanApply(gameObject))
            {
                Debug.Log($"[ItemUse] {itemData.DisplayName}의 버프가 이미 적용 중이라 먹을 수 없습니다.");
                return false; // [add] 소비 취소
            }
        }

        bool appliedAnyEffect = false;

        for (int i = 0; i < targetEffects.Count; i++)
        {
            ItemEffect effect = targetEffects[i];

            if (effect == null)
            {
                continue;
            }

            // switch문과 .value 체크를 전부 삭제하고, 
            // 효과(Effect) 에셋이 스스로 플레이어(gameObject)에게 적용
            if (effect.Apply(gameObject))
            {
                appliedAnyEffect = true;
            }
        }

        if (appliedAnyEffect)
        {
            Debug.Log($"[ItemUse] {itemData.DisplayName}��/�� ����߽��ϴ�.");
            return true;
        }

        Debug.Log($"[ItemUse] {itemData.DisplayName} ��� ȿ�� ���� ����");
        return false;
    }
}

