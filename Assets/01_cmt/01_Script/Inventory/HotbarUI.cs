using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class HotbarUI : MonoBehaviour
{
    [SerializeField]
    private Inventory inventory; // [add]

    [SerializeField]
    private ItemCatalogManager itemCatalogManager; // [add]

    [SerializeField]
    private PlayerEquipmentController equipmentController; // [add]

    [SerializeField]
    private RectTransform slotContainer; // [add]

    [SerializeField]
    private InventorySlotView slotPrefab; // [add]

    [SerializeField]
    private int hotbarSlotCount = 5; // [add]

    [SerializeField]
    private Vector2 hotbarNumberOffset = new Vector2(6f, -4f); // [add]

    [SerializeField]
    private int hotbarNumberFontSize = 18; // [add]

    private readonly List<InventorySlotView> slotViewInstances =
        new List<InventorySlotView>(); // [add]

    private void Awake()
    {
        EnsureReferences(); // [add]
    }

    private void OnEnable()
    {
        EnsureReferences(); // [add]

        if (inventory != null)
        {
            inventory.InventoryChanged += OnInventoryChanged; // [add]
        }

        RefreshDisplay(); // [add]
    }

    private void OnDisable()
    {
        if (inventory != null)
        {
            inventory.InventoryChanged -= OnInventoryChanged; // [add]
        }
    }

    public void RefreshDisplay()
    {
        EnsureReferences(); // [add]

        if (slotViewInstances.Count == 0)
        {
            BuildSlotViews(); // [add]
        }

        RedrawSlots(); // [add]
    }

    private void OnInventoryChanged()
    {
        RefreshDisplay(); // [add]
    }

    private void BuildSlotViews()
    {
        if (slotContainer == null || slotPrefab == null)
        {
            return;
        }

        for (int childIndex = slotContainer.childCount - 1; childIndex >= 0; childIndex--)
        {
            Destroy(slotContainer.GetChild(childIndex).gameObject);
        }

        slotViewInstances.Clear();

        int safeCount = Mathf.Max(0, hotbarSlotCount);

        for (int slotIndex = 0; slotIndex < safeCount; slotIndex++)
        {
            InventorySlotView slotInstance =
                Instantiate(slotPrefab, slotContainer);

            slotInstance.gameObject.name = $"HotbarSlot_{slotIndex + 1}";
            slotInstance.Bind(
                new InventorySlotData { itemId = string.Empty, amount = 0 },
                itemCatalogManager,
                false); // [add]

            CreateHotbarNumberText(slotInstance.transform, slotIndex + 1); // [add]
            slotViewInstances.Add(slotInstance);
        }
    }

    private void RedrawSlots()
    {
        if (inventory == null || slotViewInstances.Count == 0)
        {
            return;
        }

        IReadOnlyList<InventorySlotData> slots = inventory.InventorySlots;

        for (int viewIndex = 0; viewIndex < slotViewInstances.Count; viewIndex++)
        {
            InventorySlotData slotData =
                viewIndex < slots.Count
                    ? slots[viewIndex]
                    : new InventorySlotData { itemId = string.Empty, amount = 0 };

            bool isEquipped = IsSlotItemEquipped(slotData); // [add]

            slotViewInstances[viewIndex].Bind(
                slotData,
                itemCatalogManager,
                isEquipped); // [add]

            slotViewInstances[viewIndex].SetSelected(false);
        }
    }

    private void CreateHotbarNumberText(Transform parent, int number)
    {
        if (parent == null)
        {
            return;
        }

        GameObject textObject = new GameObject(
            "HotbarNumber",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));

        textObject.transform.SetParent(parent, false);

        RectTransform rectTransform = textObject.GetComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0f, 1f);
        rectTransform.anchorMax = new Vector2(0f, 1f);
        rectTransform.pivot = new Vector2(0f, 1f);
        rectTransform.anchoredPosition = hotbarNumberOffset;
        rectTransform.sizeDelta = new Vector2(24f, 24f);

        TMP_Text text = textObject.GetComponent<TMP_Text>();
        text.text = number.ToString();
        text.fontSize = hotbarNumberFontSize;
        text.fontStyle = FontStyles.Bold;
        text.color = Color.white;
        text.raycastTarget = false;
    }

    private void EnsureReferences()
    {
        if (inventory == null)
        {
            inventory = FindFirstObjectByType<Inventory>();
        }

        if (itemCatalogManager == null)
        {
            itemCatalogManager = FindFirstObjectByType<ItemCatalogManager>();
        }

        if (equipmentController == null)
        {
            equipmentController =
                FindFirstObjectByType<PlayerEquipmentController>();
        }
    }

    private bool IsSlotItemEquipped(InventorySlotData slotData)
    {
        if (slotData.IsEmpty ||
            itemCatalogManager == null ||
            equipmentController == null)
        {
            return false;
        }

        if (!itemCatalogManager.TryGetItemData(
            slotData.itemId,
            out SO_ItemData itemData))
        {
            return false;
        }

        return equipmentController.IsEquipped(itemData);
    }
}
