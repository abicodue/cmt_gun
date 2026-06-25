using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ShopSlotView : MonoBehaviour, IPointerClickHandler
{
    [SerializeField]
    private Image backgroundImage;

    [SerializeField]
    private Image iconImage;

    [SerializeField]
    private TMP_Text amountText;

    [Header("Icon Settings")]
    [SerializeField]
    [Tooltip("아이콘 원본 크기에서 나눌 비율입니다 (예: 2로 설정하면 절반 크기가 됨)")]
    private float iconScaleDownFactor = 1.0f;

    [Header("Slot Colors")]
    [SerializeField]
    private Color normalBackgroundColor = new Color(0.3f, 0.3f, 0.3f, 0.45f);

    [SerializeField]
    private Color selectedBackgroundColor = new Color(0.2f, 0.48f, 0.85f, 0.65f);

    private bool isSelected = false;

    // 클릭 이벤트 (상점 그리드 매니저에서 수신)
    public event Action<ShopSlotView, PointerEventData.InputButton> OnClicked;

    public void Bind(InventorySlotData slotData, IItemCatalogReader catalogReader)
    {
        if (string.IsNullOrEmpty(slotData.itemId) || catalogReader == null)
        {
            SetEmptyVisual();
            return;
        }

        if (!catalogReader.TryGetItemData(slotData.itemId, out SO_ItemData itemData))
        {
            SetEmptyVisual();
            return;
        }

        // 아이콘 세팅 및 비율 유지 축소 로직
        if (iconImage != null && itemData.icon != null)
        {
            iconImage.enabled = true;
            iconImage.sprite = itemData.icon;
            iconImage.color = Color.white;

            // [수정] SetNativeSize를 쓰면 원본 파일이 너무 클 때 화면을 덮어버립니다.
            // 대신 유니티 내장 기능인 preserveAspect를 켜서 슬롯 네모칸 안에 비율을 유지한 채 쏙 들어가게 만듭니다!
            iconImage.preserveAspect = true;
        }
        else if (iconImage != null)
        {
            iconImage.enabled = false;
        }

        // 수량 텍스트 (상점에서는 패키지 묶음 갯수)
        if (amountText != null)
        {
            amountText.gameObject.SetActive(true);
            amountText.text = slotData.amount > 1 ? slotData.amount.ToString() : string.Empty;
        }

        SetBackgroundVisual();
    }

    private void SetEmptyVisual()
    {
        if (iconImage != null)
        {
            iconImage.enabled = false;
            iconImage.sprite = null;
        }

        if (amountText != null)
        {
            amountText.gameObject.SetActive(false);
            amountText.text = string.Empty;
        }

        SetBackgroundVisual();
    }

    public void SetSelected(bool selected)
    {
        isSelected = selected;
        SetBackgroundVisual();
    }

    private void SetBackgroundVisual()
    {
        if (backgroundImage == null)
        {
            backgroundImage = GetComponent<Image>();
        }

        if (backgroundImage != null)
        {
            backgroundImage.color = isSelected ? selectedBackgroundColor : normalBackgroundColor;
        }
    }

    // 마우스 클릭 이벤트 (드래그 기능은 IPointerClickHandler만 상속받았으므로 원천 차단됨)
    public void OnPointerClick(PointerEventData eventData)
    {
        OnClicked?.Invoke(this, eventData.button);
    }
}
