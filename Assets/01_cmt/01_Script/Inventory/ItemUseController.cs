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

        if (catalog == null || !catalog.TryGetItemData(itemId, out ItemData itemData))
        {
            Debug.Log($"[ItemUse] ��ϵ��� ���� �������Դϴ�: {itemId}");
            return false;
        }

        if (!itemData.canUse)
        {
            Debug.Log($"[ItemUse] {itemData.DisplayName}��/�� ����� �� ���� �������Դϴ�.");
            return false;
        }

        if (itemData.effects == null || itemData.effects.Count == 0)
        {
            Debug.Log($"[ItemUse] {itemData.DisplayName}�� ��� ȿ���� �����ϴ�.");
            return false;
        }

        bool appliedAnyEffect = false;

        for (int i = 0; i < itemData.effects.Count; i++)
        {
            ItemEffect effect = itemData.effects[i];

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

