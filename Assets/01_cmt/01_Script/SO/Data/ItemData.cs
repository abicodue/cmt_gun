using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;

[CreateAssetMenu(
    fileName = "Item_New",
    menuName = "RPG Data/Item Data")]
public class ItemData : ScriptableObject
{
    public string itemId;
    public string itemName;
    public ItemType itemType;
    public Sprite icon;
    public Material mat;
    public Color iconTint = Color.white;

    [TextArea]
    public string description;

    [Header("���� ����")]
    public int buyPrice;
    public int sellPrice;

    [Header("ȹ�� ����")]
    public bool canPickup = true; // [����] �⺻�� true ����

    [Header("��� ����")]
    public bool canUse;

    public bool canStack = true; // [����] �⺻�� true ����
    public int maxStackCount = 99;

    [Header("��� ȿ��")]
    public List<ItemEffect> effects = new List<ItemEffect>();

    public AssetReferenceGameObject worldPrefab;

    // [�߰�] �ڵ忡�� itemId�� �����ϰ� ���� ���� ������Ƽ
    public string Id
    {
        get
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                return name;
            }

            return itemId.Trim();
        }
    }

    // [�߰�] ǥ�� �̸��� ��� ������ itemId�� ��� ���
    public string DisplayName
    {
        get
        {
            if (string.IsNullOrWhiteSpace(itemName))
            {
                return Id;
            }

            return itemName;
        }
    }

    // [�߰�] canStack�� false�� ������ 1ĭ 1��
    public int MaxStack
    {
        get
        {
            if (!canStack)
            {
                return 1;
            }

            return Mathf.Max(1, maxStackCount);
        }
    }

    // [�߰�] ������ �� ���İ� 0�̸� UI���� �� ���̹Ƿ� white ����
    public Color IconTint
    {
        get
        {
            return iconTint.a < 0.01f ? Color.white : iconTint;
        }
    }

    // [�߰�]
    public int BuyPrice => Mathf.Max(0, buyPrice);
    public int SellPrice => Mathf.Max(0, sellPrice);
}
