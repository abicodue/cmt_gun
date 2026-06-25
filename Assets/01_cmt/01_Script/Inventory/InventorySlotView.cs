using System;
using TMPro;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InventorySlotView : MonoBehaviour,
    IPointerClickHandler,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler
{
    [SerializeField]
    private Image backgroundImage;

    [SerializeField]
    private Image iconImage;

    [SerializeField]
    private TMP_Text amountText;

    [Header("Amount Text")]
    [SerializeField]
    private Color amountTextColor = Color.white; // [add]

    [SerializeField]
    private Color amountTextOutlineColor = Color.black; // [add]

    [SerializeField, Range(0f, 1f)]
    private float amountTextOutlineWidth = 0.35f; // [add]

    [SerializeField]
    private GameObject emptyVisual;

    [Header("Slot Colors")]
    [SerializeField]
    private Color normalBackgroundColor = Color.white; // [change]

    [SerializeField]
    private Color equippedBackgroundColor = new Color(0f, 0.55f, 1f, 0.65f); // [change]

    [SerializeField]
    private Vector4 equippedBackgroundPadding =
        new Vector4(12f, 12f, 18f, 20f); // [change]

    [Header("Cursor Icon")]
    [SerializeField]
    private Vector2 cursorIconOffset = Vector2.zero; // [蹂寃?

    [SerializeField]
    private Vector2 cursorIconSize = new Vector2(48f, 48f);

    private bool isEquipped;
    private bool isHoldingIcon;
    private SO_ItemData currentItemData;
    private Image cursorIconImage;
    private Image equippedBackgroundImage; // [add]
    private string currentAmountDisplayText = string.Empty; // [add]

    public event Action<InventorySlotView, PointerEventData.InputButton> OnClicked;
    public event Action<InventorySlotView, SO_ItemData> OnHoverStarted;
    public event Action<InventorySlotView> OnHoverEnded;
    public event Action<InventorySlotView, InventorySlotView, SO_ItemData> OnLeftReleasedOnSlot; // [異붽?]
    public event Action<InventorySlotView, SO_ItemData> OnLeftReleasedOutside;

    public static bool IsAnyDragging { get; private set; }

    private void Awake()
    {
        if (backgroundImage == null)
        {
            backgroundImage = GetComponent<Image>();
        }

        EnsureEquippedBackgroundImage(); // [add]
        ApplyAmountTextStyle(); // [add]
    }

    private void Update()
    {
        if (cursorIconImage != null)
        {
            cursorIconImage.rectTransform.position =
                (Vector2)Input.mousePosition + cursorIconOffset;
        }

    }

    private void OnDisable()
    {
        EndCursorIcon();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (EscapeMenuController.IsEscapeMenuOpen) // [change]
        {
            return; // [add]
        }

        if (eventData.button == PointerEventData.InputButton.Left)
        {
            Debug.Log("좌클릭"); // [change]
        }
        else if (eventData.button == PointerEventData.InputButton.Right)
        {
            Debug.Log("우클릭"); // [change]
        }

        OnClicked?.Invoke(this, eventData.button);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (EscapeMenuController.IsEscapeMenuOpen ||
            IsAnyDragging)
        {
            return; // [add]
        }

        if (currentItemData != null)
        {
            OnHoverStarted?.Invoke(this, currentItemData);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        OnHoverEnded?.Invoke(this);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (EscapeMenuController.IsEscapeMenuOpen)
        {
            return;
        }

        if (eventData == null ||
            eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        BeginCursorIcon();

        if (isHoldingIcon)
        {
            OnHoverEnded?.Invoke(this);
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData == null ||
            eventData.button != PointerEventData.InputButton.Left ||
            !isHoldingIcon)
        {
            return;
        }

        SO_ItemData releasedItemData = currentItemData;
        InventorySlotView targetSlotView = null;
        bool releasedOnSlot =
            TryGetPointerSlot(eventData, out targetSlotView) &&
            targetSlotView != null;

        EndCursorIcon();

        if (releasedItemData == null)
        {
            return;
        }

        if (releasedOnSlot)
        {
            OnLeftReleasedOnSlot?.Invoke(
                this,
                targetSlotView,
                releasedItemData);
            return;
        }

        OnLeftReleasedOutside?.Invoke(this, releasedItemData);
    }

    public void SetSelected(bool selected)
    {
        SetSelectedVisual();
    }

    public void Bind(
        InventorySlotData slot,
        IItemCatalogReader catalogReader,
        bool equipped = false)
    {
        currentItemData = null;
        isEquipped = equipped;
        currentAmountDisplayText = string.Empty; // [add]

        if (slot.IsEmpty)
        {
            SetEmptyVisual();
            return;
        }

        if (emptyVisual != null)
        {
            emptyVisual.SetActive(false); // [蹂寃? EmptyVisual? ?ъ슜?섏? ?딆쑝誘濡???긽 鍮꾪솢?깊솕
        }

        /*
        [??젣] ItemCatalogEntry 泥댁젣 ?쒓굅

        ItemCatalogEntry entry = default;
        bool hasCatalogEntry = catalogReader != null && catalogReader.TryGetEntry(slot.itemId, out entry);
        */

        // [蹂寃? ItemData 吏곸젒 議고쉶
        SO_ItemData itemData = null;
        bool hasItemData = catalogReader != null && catalogReader.TryGetItemData(slot.itemId, out itemData);
        currentItemData = hasItemData ? itemData : null; // [異붽?]

        if (iconImage != null)
        {
            Sprite iconSprite = hasItemData ? itemData.icon : null;

            iconImage.enabled = iconSprite != null;
            iconImage.sprite = iconSprite;

            if (hasItemData)
            {
                iconImage.color = itemData.IconTint;
            }
            else
            {
                iconImage.color = Color.white;
            }

            SetSelectedVisual();
        }

        if (amountText != null)
        {
            ApplyAmountTextStyle(); // [add]
            currentAmountDisplayText = GetAmountDisplayText(slot, itemData); // [change]
            amountText.text = currentAmountDisplayText; // [change]
            SetAmountTextVisible(!isHoldingIcon); // [add]
        }

        SetBackgroundVisual(); // [異붽?]
    }

    private void SetEmptyVisual()
    {
        currentItemData = null;
        isEquipped = false;
        currentAmountDisplayText = string.Empty; // [add]
        EndCursorIcon();

        if (iconImage != null)
        {
            iconImage.enabled = false;
            iconImage.sprite = null;
            iconImage.color = Color.white;
        }

        if (amountText != null)
        {
            amountText.gameObject.SetActive(false);
            amountText.text = string.Empty;
        }

        if (emptyVisual != null)
        {
            emptyVisual.SetActive(false); // [蹂寃? EmptyVisual? ?ъ슜?섏? ?딆쑝誘濡?鍮??щ’?먯꽌??鍮꾪솢?깊솕
        }

        SetBackgroundVisual(); // [異붽?]
    }

    private void ApplyAmountTextStyle()
    {
        if (amountText == null)
        {
            return;
        }

        amountText.color = amountTextColor; // [add]
        amountText.fontStyle |= FontStyles.Bold; // [add]
        amountText.outlineColor = amountTextOutlineColor; // [add]
        amountText.outlineWidth = amountTextOutlineWidth; // [add]
        amountText.textWrappingMode = TextWrappingModes.NoWrap; // [add]
        amountText.extraPadding = true; // [add]
        amountText.raycastTarget = false; // [add]
    }

    private string GetAmountDisplayText(
        InventorySlotData slot,
        SO_ItemData itemData)
    {
        if (slot.IsEmpty || itemData == null)
        {
            return string.Empty;
        }

        if (itemData.itemType == ItemType.Weapon ||
            itemData.itemType == ItemType.Armor)
        {
            return string.Empty;
        }

        int maxStack = Mathf.Max(1, itemData.MaxStack);

        if (maxStack <= 1)
        {
            return slot.amount > 1 ? slot.amount.ToString() : string.Empty;
        }

        return $"{slot.amount}/{maxStack}"; // [change]
    }

    private void SetSelectedVisual()
    {
        SetSourceIconVisible(!isHoldingIcon); // [蹂寃?
        SetAmountTextVisible(!isHoldingIcon); // [add]
        SetBackgroundVisual(); // [異붽?]
    }

    private void SetSourceIconVisible(bool visible)
    {
        if (iconImage == null)
        {
            return;
        }

        if (currentItemData == null || iconImage.sprite == null)
        {
            iconImage.enabled = false;
            return;
        }

        iconImage.enabled = visible;
    }

    private void SetAmountTextVisible(bool visible) // [add]
    {
        if (amountText == null)
        {
            return;
        }

        amountText.gameObject.SetActive(
            visible &&
            !string.IsNullOrEmpty(currentAmountDisplayText)); // [add]
    }

    private void SetBackgroundVisual()
    {
        if (backgroundImage == null)
        {
            backgroundImage = GetComponent<Image>(); // [add]
        }

        if (backgroundImage == null)
        {
            return;
        }

        backgroundImage.color = normalBackgroundColor; // [change]
        SetEquippedBackgroundVisible(isEquipped && !isHoldingIcon); // [add]
    }

    private void EnsureEquippedBackgroundImage() // [add]
    {
        if (equippedBackgroundImage != null)
        {
            return;
        }

        Transform existingTransform = transform.Find("EquippedBackground"); // [add]

        if (existingTransform != null)
        {
            equippedBackgroundImage =
                existingTransform.GetComponent<Image>(); // [add]
        }

        if (equippedBackgroundImage == null)
        {
            GameObject backgroundObject = new GameObject(
                "EquippedBackground",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image)); // [add]

            backgroundObject.transform.SetParent(transform, false);
            equippedBackgroundImage =
                backgroundObject.GetComponent<Image>(); // [add]
        }

        RectTransform rectTransform =
            equippedBackgroundImage.rectTransform; // [add]

        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin =
            new Vector2(
                equippedBackgroundPadding.x,
                equippedBackgroundPadding.y); // [change]
        rectTransform.offsetMax =
            new Vector2(
                -equippedBackgroundPadding.z,
                -equippedBackgroundPadding.w); // [change]

        equippedBackgroundImage.sprite = null;
        equippedBackgroundImage.color = equippedBackgroundColor;
        equippedBackgroundImage.raycastTarget = false;
        equippedBackgroundImage.gameObject.SetActive(false);
    }

    private void SetEquippedBackgroundVisible(bool visible) // [add]
    {
        EnsureEquippedBackgroundImage(); // [add]

        if (equippedBackgroundImage == null)
        {
            return;
        }

        equippedBackgroundImage.color = equippedBackgroundColor;
        equippedBackgroundImage.gameObject.SetActive(visible);
    }

    private void BeginCursorIcon()
    {
        if (currentItemData == null ||
            iconImage == null ||
            iconImage.sprite == null ||
            cursorIconImage != null)
        {
            return;
        }

        Canvas parentCanvas = GetComponentInParent<Canvas>();

        if (parentCanvas == null)
        {
            return;
        }

        GameObject cursorIconObject = new GameObject(
            "InventoryCursorIcon",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));

        cursorIconObject.transform.SetParent(parentCanvas.transform, false);

        cursorIconImage = cursorIconObject.GetComponent<Image>();
        cursorIconImage.sprite = iconImage.sprite;
        Color cursorIconColor = iconImage.color;
        cursorIconColor.a = 1f;
        cursorIconImage.color = cursorIconColor;
        cursorIconImage.raycastTarget = false;
        cursorIconImage.rectTransform.pivot = new Vector2(0.5f, 0.5f); // [異붽?]
        cursorIconImage.rectTransform.sizeDelta = GetCursorIconSize(); // [蹂寃?
        cursorIconImage.transform.SetAsLastSibling(); // [異붽?]

        isHoldingIcon = true;
        IsAnyDragging = true;
        SetSelectedVisual();
    }

    private void EndCursorIcon()
    {
        if (cursorIconImage != null)
        {
            Destroy(cursorIconImage.gameObject);
            cursorIconImage = null;
        }

        isHoldingIcon = false;
        IsAnyDragging = false;
        SetSelectedVisual();
    }

    private Vector2 GetCursorIconSize()
    {
        if (iconImage != null)
        {
            RectTransform iconRectTransform = iconImage.rectTransform;
            Vector2 iconSize = iconRectTransform.rect.size;

            if (iconSize.x > 0f && iconSize.y > 0f)
            {
                return iconSize;
            }

            iconSize = iconRectTransform.sizeDelta;

            if (iconSize.x > 0f && iconSize.y > 0f)
            {
                return iconSize;
            }
        }

        return cursorIconSize;
    }

    private bool TryGetPointerSlot(
        PointerEventData eventData,
        out InventorySlotView slotView)
    {
        slotView = null;

        if (eventData == null)
        {
            return false;
        }

        if (eventData.pointerEnter != null)
        {
            slotView =
                eventData.pointerEnter.GetComponentInParent<InventorySlotView>();

            if (slotView != null)
            {
                return true;
            }
        }

        if (EventSystem.current == null)
        {
            return false;
        }

        List<RaycastResult> raycastResults = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, raycastResults);

        for (int i = 0; i < raycastResults.Count; i++)
        {
            slotView =
                raycastResults[i].gameObject.GetComponentInParent<InventorySlotView>();

            if (slotView != null)
            {
                return true;
            }
        }

        return slotView != null;
    }
}
