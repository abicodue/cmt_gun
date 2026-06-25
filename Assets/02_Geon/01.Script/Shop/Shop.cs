using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct ShopSlotData
{
    // [변경] 상점 상품도 SO_ItemData 직접 참조
    public SO_ItemData itemData;

    // [유지] 0 이하로 두면 ItemData.buyPrice 사용
    public int price;

    [Tooltip("묶음 판매 개수 (기본 1)")]
    public int bundleAmount;

    public int BundleAmount => Mathf.Max(1, bundleAmount);

    public SO_ItemData ItemData => itemData;

    public string ItemId
    {
        get
        {
            return itemData != null ? itemData.itemId : string.Empty;
        }
    }

    public string DisplayName
    {
        get
        {
            return itemData != null ? itemData.itemName : string.Empty;
        }
    }

    public int Price
    {
        get
        {
            if (price > 0)
            {
                return price;
            }

            return itemData != null ? itemData.itemPrice : 0;
        }
    }

    public bool IsEmpty
    {
        get
        {
            return itemData == null || string.IsNullOrWhiteSpace(ItemId) || Price <= 0;
        }
    }
}

public struct BuyRecord
{
    // [변경]
    public SO_ItemData itemData;
    public int price;

    public string ItemId
    {
        get
        {
            return itemData != null ? itemData.itemId : string.Empty;
        }
    }

    public string DisplayName
    {
        get
        {
            return itemData != null ? itemData.itemName : string.Empty;
        }
    }
}

public class Shop : MonoBehaviour, IInteractable
{
    /*
    [삭제] Shop 자체에서는 Catalog가 필요 없어짐.
    상점 슬롯이 ItemData를 직접 들고 있음.

    [SerializeField]
    private ItemCatalogManager itemCatalogManager;
    */

    [SerializeField]
    private Inventory playerInventory;

    [SerializeField]
    private int slotCapacity = 10;

    [SerializeField]
    private ShopSlotData[] initialShopSlots;

    [Header("Currency")]
    [SerializeField]
    private string currencyItemId = "item_coin";

    [Header("NPC Voice Sounds")]
    [Tooltip("상점을 열 때 재생되는 환영 인사")]
    public AudioClip interactSound;
    
    [Tooltip("물건을 구매했을 때 재생되는 감사 인사")]
    public AudioClip purchaseSuccessSound;
    
    [Tooltip("돈이나 인벤토리 공간이 부족할 때 재생되는 음성")]
    public AudioClip purchaseFailSound;
    
    [Tooltip("상점을 닫고 나갈 때 재생되는 작별 인사")]
    public AudioClip exitSound;

    [Header("NPC Dialogues (UI Bubble)")]
    [Tooltip("상점 NPC 머리 위 말풍선 (TutorialBubbleUI 컴포넌트 연결)")]
    public TutorialBubbleUI bubbleUI;

    [TextArea(1, 3)]
    public string welcomeMessage = "어서오세요! 좋은 물건이 많습니다.";
    
    [TextArea(1, 3)]
    public string purchaseSuccessMessage = "감사합니다! 탁월한 선택이십니다.";
    
    [TextArea(1, 3)]
    public string purchaseFailMessage = "돈이 부족하거나 가방이 꽉 찼군요.";
    
    [TextArea(1, 3)]
    public string exitMessage = "안녕히 가세요! 다음에 또 오세요.";

    public Queue<string> buyMessages = new Queue<string>();
    public Stack<BuyRecord> undoStack = new Stack<BuyRecord>();

    private readonly List<ShopSlotData> shopSlots = new List<ShopSlotData>();

    public int SlotCapacity => slotCapacity;
    public IReadOnlyList<ShopSlotData> ShopSlots => shopSlots;
    public string CurrencyItemId => currencyItemId;

    private void Awake()
    {
        EnsureInventoryReference();
        InitSlots();
    }

    /*
    [삭제] ItemCatalogEntry 조회 제거

    public bool TryGetCatalogEntry(string itemId, out ItemCatalogEntry entry)
    {
        entry = default;
        return itemCatalogManager != null && itemCatalogManager.TryGetEntry(itemId, out entry);
    }
    */

    public bool CanInteract(GameObject actor)
    {
        if (actor == null)
        {
            return false;
        }

        return actor.GetComponent<ShopCommandRouter>() != null;
    }

    public void Interact(GameObject actor)
    {
        if (actor == null)
        {
            return;
        }

        ShopCommandRouter shopCommandRouter = actor.GetComponent<ShopCommandRouter>();

        if (shopCommandRouter == null)
        {
            return;
        }

        shopCommandRouter.OpenShopPanel(this);
    }

    public string GetInteractPrompt()
    {
        return gameObject.name.Replace("(Clone)", string.Empty).Trim();
    }


    private void InitSlots()
    {
        shopSlots.Clear();

        int safeCapacity = Mathf.Max(0, slotCapacity);

        for (int i = 0; i < safeCapacity; i++)
        {
            if (initialShopSlots != null && i < initialShopSlots.Length)
            {
                shopSlots.Add(initialShopSlots[i]);
            }
            else
            {
                shopSlots.Add(new ShopSlotData
                {
                    itemData = null,
                    price = 0
                });
            }
        }
    }

    private void ClearAllSlots()
    {
        for (int i = 0; i < shopSlots.Count; i++)
        {
            shopSlots[i] = new ShopSlotData
            {
                itemData = null,
                price = 0
            };
        }
    }

    public void ProcessNextMessage()
    {
        if (buyMessages.Count > 0)
        {
            string message = buyMessages.Dequeue();
            Debug.Log(message);
        }
        else
        {
            Debug.Log("no buyMessages left");
        }
    }

    // [변경] string itemId 대신 ItemData를 받음
    public void EnqueueBuyMessage(SO_ItemData itemData, int price)
    {
        if (itemData == null || price <= 0)
        {
            return;
        }

        undoStack.Push(new BuyRecord
        {
            itemData = itemData,
            price = price
        });

        buyMessages.Enqueue($"{itemData.itemName} 구매 / 가격: {price}");
        Debug.Log($"[Shop] {itemData.itemName} 구매 / 가격: {price}");
    }

    private void EnsureInventoryReference()
    {
        if (playerInventory == null)
        {
            playerInventory = FindFirstObjectByType<Inventory>();
        }

        if (playerInventory == null)
        {
            Debug.LogWarning("[Shop] Player Inventory 참조가 없습니다.");
        }
    }

    public void UndoLastBuy()
    {
        if (playerInventory == null)
        {
            return;
        }

        if (undoStack.Count <= 0)
        {
            Debug.Log("Nothing to Undo");
            return;
        }

        BuyRecord lastBuy = undoStack.Pop();

        if (lastBuy.itemData == null)
        {
            return;
        }

        // [주의] Inventory가 SO_ItemData를 받을지 string을 받을지에 따라 에러가 날 수 있음.
        if (playerInventory.TryRemoveItems(lastBuy.itemData.itemId, 1))
        {
            playerInventory.TryAddItems(currencyItemId, lastBuy.price);
            Debug.Log($"[Shop] {lastBuy.DisplayName} 환불 / {lastBuy.price} {currencyItemId} 반환");
        }
        else
        {
            undoStack.Push(lastBuy);
            Debug.Log($"[Shop] 환불 실패: {lastBuy.DisplayName}");
        }
    }

    // [추가] 말풍선 띄우기 헬퍼 함수 (기본 3.5초 뒤 자동 숨김)
    public void ShowBubbleDialogue(string message, float autoHideTime = 3.5f)
    {
        if (bubbleUI != null && !string.IsNullOrEmpty(message))
        {
            bubbleUI.StartDialogue(new string[] { message }, null, null, autoHideTime);
        }
    }
}