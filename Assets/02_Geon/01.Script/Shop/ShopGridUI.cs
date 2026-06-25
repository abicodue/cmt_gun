using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using TMPro; // [추가] TextMeshPro 사용을 위해 추가

public class ShopGridUI : MonoBehaviour
{
    [Header("Core References")]
    [SerializeField]
    private Inventory playerInventory;

    [SerializeField]
    private ItemCatalogManager itemCatalogManager;

    [SerializeField]
    private RectTransform slotContainer;

    [SerializeField]
    private ShopSlotView slotPrefab;

    [Header("Info Panel UI")]
    [SerializeField] private TextMeshProUGUI itemNameText;
    [SerializeField] private TextMeshProUGUI itemDescriptionText;
    [SerializeField] private TextMeshProUGUI itemPriceText;
    [SerializeField] private TextMeshProUGUI playerGoldText;

    [Header("Quantity UI")]
    [SerializeField] private TextMeshProUGUI buyQuantityText;
    
    private int currentBuyQuantity = 1;

    private Shop shop;

    private int selectedSlotIndex = -1;

    private readonly List<ShopSlotView> slotViewInstances = new List<ShopSlotView>();

    private void Start()
    {
        // [변경] shop이 연결된 뒤 SetShop에서 슬롯을 만들기 때문에 여기서는 null일 수 있음
        if (shop != null)
        {
            BuildSlotViews();
            RedrawAllSlots();
        }
    }

    public void RefreshDisplay()
    {
        RedrawAllSlots();
        UpdatePlayerGoldUI();
    }

    private void UpdatePlayerGoldUI()
    {
        if (playerGoldText != null && playerInventory != null && shop != null)
        {
            int currentGold = playerInventory.GetItemCount(shop.CurrencyItemId);
            playerGoldText.text = $"보유 골드: {currentGold} G";
        }
    }

    private void RedrawAllSlots()
    {
        if (shop == null) return;

        int capacity = Mathf.Max(0, shop.SlotCapacity);
        ShopCatalogReader reader = new ShopCatalogReader(shop); // [추가]

        for (int i = 0; i < capacity; i++)
        {
            if (i < shop.ShopSlots.Count)
            {
                ShopSlotData shopSlot = shop.ShopSlots[i];
                InventorySlotData invSlot = new InventorySlotData
                {
                    itemId = shopSlot.ItemId,
                    amount = shopSlot.BundleAmount // [변경] 슬롯 화면에는 가격 대신 번들 수량(ex: 100)을 띄움
                };
                slotViewInstances[i].Bind(invSlot, reader); // [변경]
            }
            else
            {
                slotViewInstances[i].Bind(new InventorySlotData { itemId = string.Empty, amount = 0 }, null);
            }
            
            bool isSelected = (i == selectedSlotIndex);
            slotViewInstances[i].SetSelected(isSelected);
        }

        UpdatePlayerGoldUI();
    }

    private void BuildSlotViews()
    {
        if (slotContainer == null || slotPrefab == null)
        {
            Debug.Log("slotContainer == null || slotPrefab == null");
            return;
        }

        if (shop == null)
        {
            Debug.Log("shop == null");
            return;
        }

        for (int childIndex = slotContainer.childCount - 1; childIndex >= 0; childIndex--)
        {
            Destroy(slotContainer.GetChild(childIndex).gameObject);
        }

        slotViewInstances.Clear();

        int capacity = Mathf.Max(0, shop.SlotCapacity);

        for (int slotIndex = 0; slotIndex < capacity; slotIndex++)
        {
            ShopSlotView slotInstance = Instantiate(slotPrefab, slotContainer);
            slotInstance.gameObject.name = $"ShopSlot_{slotIndex:D2}";

            int capturedIndex = slotIndex;
            slotInstance.OnClicked += (slotView, button) => OnSlotClicked(capturedIndex, button);
            
            // [변경] 팀원 코드를 수정하지 않고, 상점 슬롯 전용 호버 스크립트를 동적으로 부착하여 사용
            ShopSlotHoverHandler hoverHandler = slotInstance.gameObject.AddComponent<ShopSlotHoverHandler>();
            hoverHandler.slotIndex = capturedIndex;
            hoverHandler.OnHoverEntered += OnSlotHovered;
            hoverHandler.OnHoverExited += OnSlotUnhovered;

            slotViewInstances.Add(slotInstance);
        }
    }

    private void OnSlotClicked(int slotIndex, PointerEventData.InputButton button)
    {
        if (button == PointerEventData.InputButton.Left)
        {
            SelectSlot(slotIndex);
        }
    }

    // [수정] 마우스 호버 시 해당 슬롯의 정보를 보여줌 (단, 이미 클릭한 아이템이 있다면 무시)
    private void OnSlotHovered(int slotIndex)
    {
        // 이미 선택된(클릭한) 아이템이 있다면 다른 아이템에 마우스를 올려도 정보창이 바뀌지 않게 고정
        if (selectedSlotIndex != -1) return;

        UpdateItemInfoPanel(slotIndex);
    }

    // [수정] 마우스가 빠져나가면 다시 선택(클릭)되어 있던 아이템 정보로 되돌림
    private void OnSlotUnhovered(int slotIndex)
    {
        // 선택된 아이템이 없을 때만 마우스가 빠져나가면 빈 화면으로 초기화
        if (selectedSlotIndex != -1) return;

        UpdateItemInfoPanel(selectedSlotIndex);
    }

    private void SelectSlot(int slotIndex)
    {
        selectedSlotIndex = slotIndex;
        currentBuyQuantity = 1; // [추가] 슬롯 선택 시 구매 수량 1로 초기화

        for (int i = 0; i < slotViewInstances.Count; i++)
        {
            slotViewInstances[i].SetSelected(i == selectedSlotIndex);
        }

        UpdateItemInfoPanel(selectedSlotIndex);
    }

    private void UpdateItemInfoPanel(int displayIndex)
    {
        if (displayIndex < 0 || shop == null || displayIndex >= shop.ShopSlots.Count)
        {
            ClearItemInfoPanel();
            return;
        }

        ShopSlotData slotData = shop.ShopSlots[displayIndex];
        if (slotData.IsEmpty || slotData.itemData == null)
        {
            ClearItemInfoPanel();
            return;
        }

        int bundle = slotData.BundleAmount;
        string bundleText = bundle > 1 ? $" (x{bundle} 묶음)" : "";
        
        if (itemNameText != null) itemNameText.text = slotData.itemData.DisplayName + bundleText;
        if (itemDescriptionText != null) itemDescriptionText.text = slotData.itemData.description;
        
        UpdateQuantityUI(); // [변경] 가격과 수량 표시를 한 곳에서 처리
    }

    private void ClearItemInfoPanel()
    {
        if (itemNameText != null) itemNameText.text = "아이템 선택";
        if (itemDescriptionText != null) itemDescriptionText.text = "아이템을 선택하면 설명이 표시됩니다.";
        if (itemPriceText != null) itemPriceText.text = "- G";
        
        currentBuyQuantity = 1;
        if (buyQuantityText != null) buyQuantityText.text = "1";
    }

    private void BuySlotItem(int slotIndex)
    {
        if (shop == null || playerInventory == null)
        {
            return;
        }

        if (slotIndex < 0 || slotIndex >= shop.ShopSlots.Count)
        {
            return;
        }

        ShopSlotData slotData = shop.ShopSlots[slotIndex];

        if (slotData.IsEmpty)
        {
            return;
        }

        string currencyItemId = shop.CurrencyItemId;
        int totalPrice = slotData.Price * currentBuyQuantity; // [변경] 총 가격 = 단가 * 수량

        if (!playerInventory.HasAtLeast(currencyItemId, totalPrice))
        {
            Debug.Log("돈이 충분하지 않습니다.");
            // [추가] 돈 부족 사운드 및 말풍선
            if (shop.purchaseFailSound != null && SoundManager.Instance != null)
            {
                SoundManager.Instance.PlayVoice(shop.purchaseFailSound);
            }
            shop.ShowBubbleDialogue(shop.purchaseFailMessage);
            return;
        }

        int realAddAmount = currentBuyQuantity * slotData.BundleAmount; // [변경] 번들 개수 반영 (ex: 3번 클릭 * 100개 = 300개)

        if (!playerInventory.TryAddItems(slotData.ItemId, realAddAmount)) // [변경] 번들 수량만큼 추가
        {
            Debug.Log("인벤토리에 공간이 충분하지 않습니다.");
            // [추가] 공간 부족 사운드 및 말풍선
            if (shop.purchaseFailSound != null && SoundManager.Instance != null)
            {
                SoundManager.Instance.PlayVoice(shop.purchaseFailSound);
            }
            shop.ShowBubbleDialogue(shop.purchaseFailMessage);
            return;
        }

        playerInventory.TryRemoveItems(currencyItemId, totalPrice);
        shop.EnqueueBuyMessage(slotData.itemData, totalPrice);
        
        // [추가] 구매 성공 사운드 및 말풍선
        if (shop.purchaseSuccessSound != null && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayVoice(shop.purchaseSuccessSound);
        }
        shop.ShowBubbleDialogue(shop.purchaseSuccessMessage);
        
        // [추가] 구매 직후 골드 표시 갱신
        RefreshDisplay();
    }

    public void BuySelectedItem()
    {
        if (selectedSlotIndex < 0)
        {
            return;
        }

        BuySlotItem(selectedSlotIndex);
    }

    // [추가] 구매 수량 증가 버튼에 연결될 함수
    public void IncreaseQuantity()
    {
        if (selectedSlotIndex < 0) return;
        currentBuyQuantity++;
        UpdateQuantityUI();
    }

    // [추가] 구매 수량 감소 버튼에 연결될 함수
    public void DecreaseQuantity()
    {
        if (selectedSlotIndex < 0) return;
        if (currentBuyQuantity > 1)
        {
            currentBuyQuantity--;
            UpdateQuantityUI();
        }
    }

    // [추가] 화면에 수량과 총 가격을 갱신해주는 함수
    private void UpdateQuantityUI()
    {
        if (buyQuantityText != null) buyQuantityText.text = currentBuyQuantity.ToString();

        if (selectedSlotIndex >= 0 && shop != null && selectedSlotIndex < shop.ShopSlots.Count)
        {
            ShopSlotData slotData = shop.ShopSlots[selectedSlotIndex];
            if (itemPriceText != null) itemPriceText.text = $"{slotData.Price * currentBuyQuantity} G";
        }
    }

    public void UndoLastBuy()
    {
        if (shop == null || playerInventory == null)
        {
            return;
        }

        shop.UndoLastBuy();
    }

    // [추가] 팀원 스크립트 수정 없이 아이콘을 띄우기 위해 상점용 가짜 카탈로그를 생성합니다.
    private class ShopCatalogReader : IItemCatalogReader
    {
        private readonly Shop shop;
        public ShopCatalogReader(Shop shop) { this.shop = shop; }

        public bool TryGetItemData(string itemId, out SO_ItemData itemData)
        {
            foreach (var slot in shop.ShopSlots)
            {
                if (slot.ItemId == itemId)
                {
                    itemData = slot.ItemData;
                    return true;
                }
            }
            itemData = null;
            return false;
        }

        public bool IsRegistered(string itemId) => TryGetItemData(itemId, out _);
        public int GetMaxStack(string itemId) => 99;
        public string ResolveDisplayName(string itemId) => itemId;
    }

    public void SetShop(Shop targetShop)
    {
        shop = targetShop;
        selectedSlotIndex = -1;

        BuildSlotViews();
        RedrawAllSlots();
        ClearItemInfoPanel(); // [추가] 상점을 열었을 때 기본 텍스트 지우기
    }
}