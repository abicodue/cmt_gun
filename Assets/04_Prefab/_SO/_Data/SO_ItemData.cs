using System.Collections.Generic;
using UnityEngine;

public enum ItemType
{
    Weapon,
    Armor,
    Consumable,
    Miscellaneous,
    Arrow // [add]
}

/// <summary>
/// 모든 아이템 SO의 공통 추상 베이스 클래스.
/// 직접 인스턴스 생성 불가 — 반드시 하위 클래스(SO_WeaponData, SO_ConsumableData 등)를 통해 사용.
/// </summary>
public abstract class SO_ItemData : ScriptableObject
{
    [Header("=== 공통 기본 정보 ===")]
    [Tooltip("연동용 고유 식별 ID")]
    public string itemId;
    [Tooltip("기존 인벤토리 시스템(Catalog/UI) 연동용 이름")]
    public string itemName;
    public ItemType itemType;
    [Tooltip("인벤토리 UI용 아이콘")]
    public Sprite itemIcon;
    [Tooltip("월드 드롭 시 배치될 프리팹")]
    public GameObject worldPrefab;
    [TextArea(3, 5)]
    public string description;

    [Header("=== 경제 시스템 설정 ===")]
    public int itemPrice;


    [Header("=== 슬롯 중첩 설정 ===")]
    [Tooltip("한 슬롯에 최대 몇 개까지 겹칠 수 있는지 설정")]
    public int maxStack = 20;

    [Header("=== [팀원 인벤토리 호환용 변수] ===")]
    public int sellPrice;
    public bool canPickup = true;
    public bool canUse;
    public bool canStack = true;
    public List<ItemEffect> effects = new List<ItemEffect>();
    public Color iconTint = Color.white;
    public Material mat;

    // --- [팀원 인벤토리 호환용 프로퍼티] ---
    public string Id
    {
        get
        {
            if (string.IsNullOrWhiteSpace(itemId)) return name;
            return itemId.Trim();
        }
    }

    public string DisplayName
    {
        get
        {
            if (string.IsNullOrWhiteSpace(itemName)) return Id;
            return itemName;
        }
    }

    public int MaxStack
    {
        get
        {
            if (!canStack) return 1;
            return Mathf.Max(1, maxStack);
        }
    }

    // 팀원 코드가 icon을 찾을 때 유저님의 itemIcon을 반환하도록 연결
    public Sprite icon => itemIcon;

    public Color IconTint
    {
        get { return iconTint.a < 0.01f ? Color.white : iconTint; }
    }

    // 팀원 코드가 BuyPrice를 찾을 때 유저님의 itemPrice를 반환하도록 연결
    public int BuyPrice => Mathf.Max(0, itemPrice);
    public int SellPrice => Mathf.Max(0, sellPrice);
}
