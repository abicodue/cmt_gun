using System.Collections.Generic;
using System.Text; // [add]
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InventoryGridUI : MonoBehaviour
{
    [SerializeField]
    private Inventory inventory;

    [SerializeField]
    private ItemCatalogManager itemCatalogManager;

    [SerializeField]
    private RectTransform slotContainer;

    [SerializeField]
    private InventorySlotView slotPrefab;

    [SerializeField]
    private ItemUseController itemUseController;

    [SerializeField]
    private PlayerEquipmentController equipmentController;

    [Header("Hotbar Numbers")]
    [SerializeField]
    private int hotbarNumberSlotCount = 5; // [add]

    [SerializeField]
    private Vector2 hotbarNumberOffset = new Vector2(6f, -4f); // [change]

    [SerializeField]
    private int hotbarNumberFontSize = 18; // [add]

    [Header("Tooltip")]
    [SerializeField]
    private RectTransform tooltipPanel;

    [SerializeField]
    private TMP_Text tooltipNameText;

    [SerializeField]
    private TMP_Text tooltipDescriptionText;

    [SerializeField]
    private TMP_FontAsset tooltipFontAsset; // [add]

    [Header("Drop")]
    [SerializeField]
    private WorldItem defaultWorldItemPrefab;

    [SerializeField]
    private Transform dropOrigin;

    [SerializeField]
    private Transform droppedItemParent;

    [SerializeField]
    private Transform aimPivot; // [異붽?]

    [SerializeField]
    private float dropAimRayDistance = 20f; // [異붽?]

    [SerializeField]
    private LayerMask dropAimMask = ~0; // [異붽?]

    [SerializeField]
    private float dropThrowForce = 6f; // [異붽?]

    [SerializeField]
    private float dropThrowUpForce = 1.5f; // [異붽?]

    [SerializeField]
    private bool addRigidbodyIfMissing = true; // [異붽?]

    private int selectedSlotIndex = -1;
    private SO_ItemData hoveredItemData;

    private readonly List<InventorySlotView> slotViewInstances = new List<InventorySlotView>();

    private void Awake()
    {
        EnsureEquipmentController(); // [異붽?]
        ResolveTooltipFontAsset(); // [add]
    }

    private void Start()
    {
        BuildSlotViews();
        RedrawAllSlots();
    }

    private void OnEnable()
    {
        if (inventory != null)
        {
            inventory.InventoryChanged += OnInventoryChanged;
        }

        if (slotViewInstances.Count > 0)
        {
            RedrawAllSlots();
        }
    }

    private void OnDisable()
    {
        if (inventory != null)
        {
            inventory.InventoryChanged -= OnInventoryChanged;
        }

        ClearTooltip(); // [add]
    }

    private void Update() // [add]
    {
        if (EscapeMenuController.IsEscapeMenuOpen) // [change]
        {
            ClearTooltip(); // [add]
            return; // [add]
        }
    }

    private void LateUpdate()
    {
        if (hoveredItemData != null && tooltipPanel != null)
        {
            tooltipPanel.position = Input.mousePosition;
        }
    }

    private void OnInventoryChanged()
    {
        RedrawAllSlots();
    }

    public void RefreshDisplay()
    {
        RedrawAllSlots();
    }

    public void ClearTooltip()
    {
        hoveredItemData = null; // [add]
        HideTooltip(); // [add]
    }

    public void UseSlotLikeRightClick(int slotIndex)
    {
        if (EscapeMenuController.IsEscapeMenuOpen) // [change]
        {
            return; // [add]
        }

        HandleRightClickSlot(slotIndex); // [add]
        RedrawAllSlots(); // [add]
    }

    private void RedrawAllSlots()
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

            // [change] Bind 안에서 ItemData SO를 조회하는 구조 유지

            bool isEquipped = IsSlotItemEquipped(slotData); // [add]

            slotViewInstances[viewIndex].Bind(
                slotData,
                itemCatalogManager,
                isEquipped); // [蹂寃?
            slotViewInstances[viewIndex].SetSelected(viewIndex == selectedSlotIndex);
        }
    }

    private void BuildSlotViews()
    {
        if (slotContainer == null || slotPrefab == null)
        {
            Debug.Log("slotContainer == null || slotPrefab == null");
            return;
        }

        if (inventory == null)
        {
            Debug.Log("inventory == null");
            return;
        }

        for (int childIndex = slotContainer.childCount - 1; childIndex >= 0; childIndex--)
        {
            Destroy(slotContainer.GetChild(childIndex).gameObject);
        }

        slotViewInstances.Clear();

        int capacity = Mathf.Max(0, inventory.SlotCapacity);

        for (int slotIndex = 0; slotIndex < capacity; slotIndex++)
        {
            InventorySlotView slotInstance = Instantiate(slotPrefab, slotContainer);
            slotInstance.gameObject.name = $"Slot_{slotIndex:D2}";

            int capturedIndex = slotIndex;
            slotInstance.OnClicked += (slotView, button) => OnSlotClicked(capturedIndex, button);
            slotInstance.OnHoverStarted += OnSlotHoverStarted; // [異붽?]
            slotInstance.OnHoverEnded += OnSlotHoverEnded; // [異붽?]
            slotInstance.OnLeftReleasedOnSlot +=
                (fromSlotView, toSlotView, itemData) =>
                    MoveSlotItem(capturedIndex, toSlotView); // [異붽?]
            slotInstance.OnLeftReleasedOutside +=
                (slotView, itemData) =>
                    DropSlotItem(capturedIndex, itemData); // [異붽?]

            if (slotIndex < hotbarNumberSlotCount)
            {
                CreateHotbarNumberText(
                    slotInstance.transform,
                    slotIndex + 1); // [add]
            }

            slotViewInstances.Add(slotInstance);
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
        rectTransform.anchorMin = new Vector2(0f, 1f); // [change]
        rectTransform.anchorMax = new Vector2(0f, 1f); // [change]
        rectTransform.pivot = new Vector2(0f, 1f); // [change]
        rectTransform.anchoredPosition = hotbarNumberOffset;
        rectTransform.sizeDelta = new Vector2(24f, 24f);

        TMP_Text text = textObject.GetComponent<TMP_Text>();
        text.text = number.ToString();
        text.fontSize = hotbarNumberFontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.TopLeft; // [change]
        text.color = Color.white;
        text.raycastTarget = false;
    }

    private void OnSlotClicked(int slotIndex, PointerEventData.InputButton button)
    {
        if (EscapeMenuController.IsEscapeMenuOpen) // [change]
        {
            return; // [add]
        }

        if (button == PointerEventData.InputButton.Left)
        {
            SelectSlot(slotIndex); // [change]
        }
        else if (button == PointerEventData.InputButton.Right)
        {
            HandleRightClickSlot(slotIndex); // [蹂寃?
        }
    }

    private void SelectSlot(int slotIndex)
    {
        selectedSlotIndex = slotIndex;

        for (int i = 0; i < slotViewInstances.Count; i++)
        {
            slotViewInstances[i].SetSelected(i == selectedSlotIndex);
        }
    }

    private void HandleRightClickSlot(int slotIndex)
    {
        if (inventory == null)
        {
            return;
        }

        if (slotIndex < 0 || slotIndex >= inventory.InventorySlots.Count)
        {
            return;
        }

        InventorySlotData slotData = inventory.InventorySlots[slotIndex];

        if (slotData.IsEmpty)
        {
            return;
        }

        if (itemCatalogManager == null ||
            !itemCatalogManager.TryGetItemData(
                slotData.itemId,
                out SO_ItemData itemData))
        {
            return;
        }

        if (itemData.itemType == ItemType.Weapon ||
            itemData.itemType == ItemType.Armor)
        {
            ToggleEquipSlotItem(itemData);
            return;
        }

        UseConsumableSlotItem(slotData, itemData);
    }

    private void ToggleEquipSlotItem(SO_ItemData itemData)
    {
        EnsureEquipmentController(); // [異붽?]

        if (equipmentController == null)
        {
            return;
        }

        equipmentController.ToggleEquip(itemData);
        RedrawAllSlots();
    }

    private void UseConsumableSlotItem(
        InventorySlotData slotData,
        SO_ItemData itemData)
    {
        if (itemUseController == null)
        {
            return;
        }

        if (itemData == null || itemData.itemType != ItemType.Consumable)
        {
            return;
        }

        if (itemUseController.UseItem(slotData.itemId))
        {
            inventory.TryRemoveItems(slotData.itemId, 1);
        }
    }

    private void DropSlotItem(int slotIndex, SO_ItemData itemData)
    {
        if (inventory == null || itemData == null)
        {
            return;
        }

        if (slotIndex < 0 || slotIndex >= inventory.InventorySlots.Count)
        {
            return;
        }

        InventorySlotData slotData = inventory.InventorySlots[slotIndex];

        if (slotData.IsEmpty || slotData.itemId != itemData.Id)
        {
            return;
        }

        if (!TryCreateDroppedWorldItem(itemData, 1))
        {
            return;
        }

        EnsureEquipmentController(); // [異붽?]

        if (equipmentController != null)
        {
            equipmentController.UnequipIfEquipped(itemData);
        }

        if (!inventory.TryRemoveItems(itemData.Id, 1))
        {
            return;
        }

        PlayDropSound();
        RedrawAllSlots();
    }

    private void MoveSlotItem(
        int fromSlotIndex,
        InventorySlotView targetSlotView)
    {
        if (inventory == null || targetSlotView == null)
        {
            return;
        }

        int toSlotIndex = slotViewInstances.IndexOf(targetSlotView);

        if (toSlotIndex < 0)
        {
            return;
        }

        if (inventory.TryMoveSlot(fromSlotIndex, toSlotIndex))
        {
            selectedSlotIndex = toSlotIndex;
            RedrawAllSlots();
        }
    }

    private bool TryCreateDroppedWorldItem(SO_ItemData itemData, int amount)
    {
        GameObject prefabObject = itemData.worldPrefab;

        if (prefabObject == null && defaultWorldItemPrefab != null)
        {
            prefabObject = defaultWorldItemPrefab.gameObject;
        }

        if (prefabObject == null)
        {
            Debug.LogWarning("[InventoryDrop] WorldItem ?꾨━?뱀씠 ?놁뒿?덈떎.");
            return false;
        }

        GameObject droppedObject = Instantiate(
            prefabObject,
            GetDropSpawnPosition(),
            Quaternion.identity,
            GetDroppedItemParent()); // [蹂寃?

        droppedObject.SetActive(true); // [異붽?]

        WorldItem worldItem =
            droppedObject.GetComponent<WorldItem>() ??
            droppedObject.GetComponentInChildren<WorldItem>();

        if (worldItem == null)
        {
            Debug.LogWarning("[InventoryDrop] ?꾨━?뱀뿉 WorldItem???놁뒿?덈떎.");
            Destroy(droppedObject);
            return false;
        }

        worldItem.SetItemData(itemData, Mathf.Max(1, amount));
        droppedObject.name = $"{itemData.DisplayName}_Drop";
        ThrowDroppedWorldItem(droppedObject); // [異붽?]

        Debug.Log(
            $"[InventoryDrop] Dropped {itemData.DisplayName} at {droppedObject.transform.position}"); // [異붽?]

        return true;
    }

    private void PlayDropSound()
    {
        if (SoundManager.Instance == null)
        {
            return;
        }

        SoundManager.Instance.PlaySFX(
            ResourcePaths.Sounds.ItemDrop,
            1f,
            Random.Range(0.95f, 1.05f));
    }

    private Transform GetDroppedItemParent()
    {
        if (droppedItemParent == null)
        {
            return null;
        }

        if (!droppedItemParent.gameObject.activeInHierarchy)
        {
            Debug.LogWarning(
                "[InventoryDrop] Dropped Item Parent媛 鍮꾪솢?깊솕?섏뼱 ?덉뼱 遺紐??놁씠 ?앹꽦?⑸땲??");
            return null;
        }

        return droppedItemParent;
    }

    private Vector3 GetDropSpawnPosition()
    {
        Transform origin = GetDropOrigin();

        if (origin == null)
        {
            return transform.position;
        }

        return origin.position; // [蹂寃? ?붾뱶?꾩씠?쒖? AimPivot ?꾩튂?먯꽌 ?뺥솗???앹꽦
    }

    private void ThrowDroppedWorldItem(GameObject droppedObject)
    {
        if (droppedObject == null)
        {
            return;
        }

        Rigidbody rigidbody =
            droppedObject.GetComponent<Rigidbody>() ??
            droppedObject.GetComponentInChildren<Rigidbody>();

        if (rigidbody == null && addRigidbodyIfMissing)
        {
            rigidbody = droppedObject.AddComponent<Rigidbody>();
        }

        if (rigidbody == null)
        {
            Debug.LogWarning("[InventoryDrop] Rigidbody媛 ?놁뼱 ?꾩씠?쒖쓣 ?섏쭏 ???놁뒿?덈떎.");
            return;
        }

        Transform origin = GetDropOrigin();
        Vector3 direction = GetDropDirection(origin);
        Vector3 force =
            direction * dropThrowForce +
            Vector3.up * dropThrowUpForce;

        rigidbody.isKinematic = false;
        rigidbody.useGravity = true;
        rigidbody.AddForce(force, ForceMode.Impulse);
    }

    private Transform GetDropOrigin()
    {
        if (aimPivot != null)
        {
            return aimPivot;
        }

        if (dropOrigin != null)
        {
            return dropOrigin;
        }

        GameObject aimPivotObject = GameObject.Find("AimPivot");

        if (aimPivotObject != null)
        {
            aimPivot = aimPivotObject.transform;
            return aimPivot;
        }

        if (equipmentController != null)
        {
            return equipmentController.transform;
        }

        return Camera.main != null ? Camera.main.transform : null;
    }

    private Vector3 GetDropDirection(Transform origin)
    {
        if (origin == null)
        {
            return transform.forward;
        }

        Vector3 direction = origin.forward;

        if (Physics.Raycast(
            origin.position,
            origin.forward,
            out RaycastHit hit,
            dropAimRayDistance,
            dropAimMask,
            QueryTriggerInteraction.Ignore))
        {
            direction = hit.point - origin.position;
        }

        if (direction.sqrMagnitude <= 0.001f)
        {
            direction = origin.forward;
        }

        return direction.normalized;
    }

    private bool IsSlotItemEquipped(InventorySlotData slotData)
    {
        EnsureEquipmentController(); // [異붽?]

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

    private void EnsureEquipmentController()
    {
        if (equipmentController != null)
        {
            return;
        }

        equipmentController = FindFirstObjectByType<PlayerEquipmentController>();

        if (equipmentController != null)
        {
            return;
        }

        PlayerWeaponController weaponController =
            FindFirstObjectByType<PlayerWeaponController>();

        if (weaponController == null)
        {
            return;
        }

        GameObject playerObject = weaponController.gameObject;

        if (playerObject.GetComponent<PlayerArmorController>() == null)
        {
            playerObject.AddComponent<PlayerArmorController>();
        }

        equipmentController = playerObject.GetComponent<PlayerEquipmentController>();

        if (equipmentController == null)
        {
            equipmentController = playerObject.AddComponent<PlayerEquipmentController>();
        }
    }

    private void OnSlotHoverStarted(
        InventorySlotView slotView,
        SO_ItemData itemData)
    {
        if (EscapeMenuController.IsEscapeMenuOpen ||
            InventorySlotView.IsAnyDragging)
        {
            ClearTooltip();
            return; // [add]
        }

        hoveredItemData = itemData;
        ShowTooltip(itemData);
    }

    private void OnSlotHoverEnded(InventorySlotView slotView)
    {
        hoveredItemData = null;
        HideTooltip();
    }

    private void ShowTooltip(SO_ItemData itemData)
    {
        if (itemData == null)
        {
            HideTooltip();
            return;
        }

        EnsureTooltipPanel();

        if (tooltipPanel == null)
        {
            return;
        }

        if (tooltipNameText != null)
        {
            ApplyTooltipFont(tooltipNameText); // [add]
            tooltipNameText.text = itemData.DisplayName;
        }

        if (tooltipDescriptionText != null)
        {
            ApplyTooltipFont(tooltipDescriptionText); // [add]
            tooltipDescriptionText.text = BuildStatTooltipText(itemData); // [change]
        }

        tooltipPanel.gameObject.SetActive(true);
        tooltipPanel.position = Input.mousePosition;
    }

    private string BuildStatTooltipText(SO_ItemData itemData) // [add]
    {
        if (itemData == null)
        {
            return string.Empty;
        }

        StringBuilder builder = new StringBuilder();

        if (itemData is SO_WeaponData weaponData)
        {
            AppendStatLine(builder, "Attack", weaponData.damage);
            AppendStatLine(builder, "Block Defense", weaponData.blockDefense);
            AppendStatLine(builder, "Stamina Cost", weaponData.staminaCost); // [add]
        }
        else if (itemData is SO_ArmorData armorData)
        {
            AppendStatLine(builder, "Defense", armorData.armorDefense);
        }

        if (builder.Length <= 0)
        {
            return "No stat change";
        }

        return builder.ToString();
    }

    private void AppendStatLine(
        StringBuilder builder,
        string statName,
        float statValue) // [add]
    {
        if (Mathf.Approximately(statValue, 0f))
        {
            return;
        }

        if (builder.Length > 0)
        {
            builder.AppendLine();
        }

        builder.Append(statName);
        builder.Append(": ");
        builder.Append(FormatStatNumber(statValue));
    }

    private string FormatStatNumber(float value) // [add]
    {
        if (Mathf.Approximately(value, Mathf.Round(value)))
        {
            return Mathf.RoundToInt(value).ToString();
        }

        return value.ToString("0.##");
    }

    private void HideTooltip()
    {
        if (tooltipPanel != null)
        {
            tooltipPanel.gameObject.SetActive(false);
        }
    }

    private void EnsureTooltipPanel()
    {
        if (tooltipPanel != null)
        {
            return;
        }

        Canvas parentCanvas = GetComponentInParent<Canvas>();

        if (parentCanvas == null)
        {
            return;
        }

        GameObject panelObject = new GameObject(
            "ItemTooltip",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));

        panelObject.transform.SetParent(parentCanvas.transform, false);

        tooltipPanel = panelObject.GetComponent<RectTransform>();
        tooltipPanel.sizeDelta = new Vector2(260f, 130f); // [change]
        tooltipPanel.pivot = new Vector2(0f, 1f);

        Image panelImage = panelObject.GetComponent<Image>();
        panelImage.color = new Color(0.08f, 0.08f, 0.08f, 0.92f);
        panelImage.raycastTarget = false;

        tooltipNameText = CreateTooltipText(
            "NameText",
            tooltipPanel,
            new Vector2(10f, -10f), // [change]
            22); // [change]

        tooltipDescriptionText = CreateTooltipText(
            "DescriptionText",
            tooltipPanel,
            new Vector2(10f, -44f), // [change]
            18); // [change]

        tooltipPanel.gameObject.SetActive(false);
    }

    private TMP_Text CreateTooltipText(
        string objectName,
        RectTransform parent,
        Vector2 anchoredPosition,
        int fontSize)
    {
        GameObject textObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));

        textObject.transform.SetParent(parent, false);

        RectTransform rectTransform = textObject.GetComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0f, 1f);
        rectTransform.anchorMax = new Vector2(1f, 1f);
        rectTransform.pivot = new Vector2(0f, 1f);
        rectTransform.anchoredPosition = anchoredPosition;
        rectTransform.sizeDelta = new Vector2(-20f, 76f); // [change]

        TMP_Text text = textObject.GetComponent<TMP_Text>();
        ApplyTooltipFont(text); // [add]
        text.fontSize = fontSize;
        text.color = Color.white;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.Normal; // [change]

        return text;
    }

    private void ApplyTooltipFont(TMP_Text text) // [add]
    {
        if (text == null)
        {
            return;
        }

        if (tooltipFontAsset == null)
        {
            ResolveTooltipFontAsset();
        }

        if (tooltipFontAsset != null)
        {
            text.font = tooltipFontAsset;
        }
    }

    private void ResolveTooltipFontAsset() // [add]
    {
        if (tooltipFontAsset != null)
        {
            return;
        }

        TMP_Text[] texts =
            FindObjectsByType<TMP_Text>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

        for (int i = 0; i < texts.Length; i++)
        {
            TMP_Text text = texts[i];

            if (text == null || text.font == null)
            {
                continue;
            }

            if (text.font.name.Contains("Nanum"))
            {
                tooltipFontAsset = text.font;
                return;
            }
        }
    }
}
