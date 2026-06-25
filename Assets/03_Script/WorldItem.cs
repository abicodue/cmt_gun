using UnityEngine;

public class WorldItem : MonoBehaviour, IInteractable
{
    /*
    // ���� Catalog + ���ڿ� ������ ���

    [SerializeField]
    private ItemCatalogManager itemCatalogManager;

    public string itemId;
    public string itemDisplayName;
    */

    [Header("Item Data")]
    [SerializeField]
    private SO_ItemData itemData; // ���� �������� ItemData SO�� ���� ����

    [SerializeField]
    private int amount = 1;

    private MeshRenderer meshRenderer;

    public SO_ItemData ItemData => itemData;

    public string ItemId
    {
        get
        {
            return itemData != null ? itemData.Id : string.Empty;
        }
    }

    public string DisplayName
    {
        get
        {
            return itemData != null ? itemData.DisplayName : string.Empty;
        }
    }

    public string Description
    {
        get
        {
            return itemData != null ? itemData.description : string.Empty;
        }
    }

    public bool CanPickup
    {
        get
        {
            return itemData != null && itemData.canPickup;
        }
    }

    public int Amount => Mathf.Max(1, amount);

    private void Awake()
    {
        CacheRenderer();
        ApplyItemVisual();
    }

    private void OnValidate()
    {
        amount = Mathf.Max(1, amount);

        CacheRenderer();
        ApplyItemVisual();
    }

    public bool CanInteract(GameObject actor)
    {
        if (!CanPickup)
        {
            return false;
        }

        if (actor == null)
        {
            return false;
        }

        return actor.GetComponent<ItemPickupCollector>() != null;
    }

    public void Interact(GameObject actor)
    {
        if (actor == null)
        {
            return;
        }

        ItemPickupCollector pickupCollector = actor.GetComponent<ItemPickupCollector>();

        if (pickupCollector == null)
        {
            return;
        }

        pickupCollector.TryPickup(this);

    }

    public string GetInteractPrompt()
    {
        if (!string.IsNullOrWhiteSpace(DisplayName))
        {
            return DisplayName;
        }

        return gameObject.name.Replace("(Clone)", string.Empty).Trim();
    }

    // ��� ������ ���� �� SO�� ������ �����ϱ� ���� �Լ�
    public void SetItemData(SO_ItemData data, int newAmount)
    {
        itemData = data;
        amount = Mathf.Max(1, newAmount);

        ApplyItemVisual();
    }

    // �κ��丮 ���� �������� �Ϻθ� ȹ������ �� ���� ���� ����
    public void SetAmount(int newAmount)
    {
        amount = Mathf.Max(1, newAmount);
    }

    /*
    [����] ���� Catalog ��ȸ ���

    public void SetMeshRenderer()
    {
        if (itemCatalogManager.TryGetEntry(itemId, out ItemCatalogEntry entry))
        {
            meshRenderer.material = entry.mat;
        }
    }
    */

    // ItemData.mat�� ���� ���
    public void ApplyItemVisual()
    {
        if (meshRenderer == null || itemData == null || itemData.mat == null)
        {
            return;
        }

        meshRenderer.sharedMaterial = itemData.mat;
    }

    private void CacheRenderer()
    {
        if (meshRenderer == null)
        {
            meshRenderer = GetComponentInChildren<MeshRenderer>();
        }
    }
}