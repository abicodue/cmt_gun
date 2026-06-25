using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable] // [add]
public struct InventorySlotData
{
    // [?좎?] ?몃깽?좊━ ?щ’? ??μ슜?쇰줈 itemId留?蹂닿?
    public string itemId;
    public int amount;

    public bool IsEmpty => string.IsNullOrEmpty(itemId) || amount <= 0;
}

public class Inventory : MonoBehaviour
{
    [SerializeField]
    private ItemCatalogManager itemCatalogManager;

    [SerializeField]
    private int slotCapacity = 10;

    public List<string> itemIds = new List<string>();
    public Queue<string> pickUpMessages = new Queue<string>();
    public Stack<string> undoStack = new Stack<string>();
    public Dictionary<string, int> itemCountById = new Dictionary<string, int>();

    public event Action InventoryChanged;

    private readonly List<InventorySlotData> inventorySlots = new List<InventorySlotData>();

    public int SlotCapacity => slotCapacity;
    public IReadOnlyList<InventorySlotData> InventorySlots => inventorySlots;

    private void Awake()
    {
        EnsureCatalogReference();
        InitSlots();
    }

    /*
    [??젣] ItemCatalogEntry 議고쉶 ?쒓굅

    public bool TryGetCatalogEntry(string itemId, out ItemCatalogEntry entry)
    {
        entry = default;
        return itemCatalogManager != null && itemCatalogManager.TryGetEntry(itemId, out entry);
    }
    */

    // [蹂寃? ItemData 吏곸젒 議고쉶
    public bool TryGetItemData(string itemId, out SO_ItemData itemData)
    {
        itemData = null;
        return itemCatalogManager != null && itemCatalogManager.TryGetItemData(itemId, out itemData);
    }

    // [異붽?] 湲곗〈 TryGetEntry ?몄텧遺 ?명솚??
    public bool TryGetEntry(string itemId, out SO_ItemData itemData) // [change]
    {
        return TryGetItemData(itemId, out itemData);
    }

    // [異붽?] SO瑜?吏곸젒 ?섍꺼???몃깽?좊━??異붽??????덇쾶 ??
    public bool TryAddItems(SO_ItemData itemData, int amount) // [change]
    {
        if (itemData == null)
        {
            return false;
        }

        return TryAddItems(itemData.Id, amount);
    }

    // [異붽?] SO瑜?吏곸젒 ?섍린???띾뱷???⑥닔
    public bool TryAddItemsFromPickup(SO_ItemData itemData, int amount, out int addedAmount)
    {
        addedAmount = 0;

        if (itemData == null)
        {
            return false;
        }

        return TryAddItemsFromPickup(itemData.Id, amount, out addedAmount);
    }

    // [異붽?]
    public bool TryRemoveItems(SO_ItemData itemData, int amount)
    {
        if (itemData == null)
        {
            return false;
        }

        return TryRemoveItems(itemData.Id, amount);
    }

    private void InitSlots()
    {
        inventorySlots.Clear();

        int safeCapacity = Mathf.Max(0, slotCapacity);

        for (int i = 0; i < safeCapacity; i++)
        {
            inventorySlots.Add(new InventorySlotData
            {
                itemId = string.Empty,
                amount = 0
            });
        }
    }

    private void ClearAllSlots()
    {
        for (int i = 0; i < inventorySlots.Count; i++)
        {
            inventorySlots[i] = new InventorySlotData
            {
                itemId = string.Empty,
                amount = 0
            };
        }
    }

    public void UndoLastPickup()
    {
        if (undoStack.Count <= 0)
        {
            Debug.Log("nothing to undo");
            return;
        }

        string lastItemId = undoStack.Pop();

        if (itemIds.Remove(lastItemId))
        {
            RemoveOneUnitFromSlotsFromEnd(lastItemId);
            DecreaseItemCount(lastItemId, 1);

            Debug.Log($"理쒓렐 ?띾뱷 ?꾩씠??痍⑥냼: {lastItemId}");

            PrintInventory();
            RaiseInventoryChanged();
        }
    }

    public void ProcessNextMessage()
    {
        if (pickUpMessages.Count > 0)
        {
            string message = pickUpMessages.Dequeue();
            Debug.Log(message);
        }
        else
        {
            Debug.Log("no pickUpMessages left");
        }
    }

    public void EnqueuePickUpMessage(string itemId, int amount)
    {
        if (string.IsNullOrWhiteSpace(itemId) || amount <= 0)
        {
            return;
        }

        string normalizedId = itemId.Trim();
        string displayName = ResolveDisplayName(normalizedId);

        pickUpMessages.Enqueue($"{displayName} x {amount} ?띾뱷");
        Debug.Log($"[Inventory] {displayName} x {amount} ?띾뱷");
    }

    public bool TryAddItems(string itemId, int amount)
    {
        return TryAddItemsInternal(itemId, amount, false, out int addedAmount) &&
            addedAmount >= amount;
    }

    public bool TryAddItemsFromPickup(string itemId, int amount, out int addedAmount)
    {
        return TryAddItemsInternal(itemId, amount, true, out addedAmount);
    }

    public List<InventorySlotData> CreateSaveSlots() // [add]
    {
        return new List<InventorySlotData>(inventorySlots);
    }

    public void RestoreSaveSlots(List<InventorySlotData> savedSlots) // [add]
    {
        EnsureCatalogReference();
        InitSlots();

        itemIds.Clear();
        itemCountById.Clear();
        undoStack.Clear();
        pickUpMessages.Clear();

        if (savedSlots != null)
        {
            int count = Mathf.Min(savedSlots.Count, inventorySlots.Count);

            for (int i = 0; i < count; i++)
            {
                InventorySlotData slot = savedSlots[i];

                if (slot.IsEmpty || !IsRegisteredItemId(slot.itemId))
                {
                    continue;
                }

                slot.itemId = slot.itemId.Trim();
                slot.amount = Mathf.Max(1, slot.amount);
                inventorySlots[i] = slot;

                for (int j = 0; j < slot.amount; j++)
                {
                    itemIds.Add(slot.itemId);
                }

                IncreaseItemCount(slot.itemId, slot.amount);
            }
        }

        RaiseInventoryChanged();
    }

    private bool TryAddItemsInternal(
        string itemId,
        int amount,
        bool recordPerUnitForUndo,
        out int addedAmount)
    {
        addedAmount = 0;

        if (string.IsNullOrWhiteSpace(itemId) || amount <= 0)
        {
            return false;
        }

        itemId = itemId.Trim();

        if (!IsRegisteredItemId(itemId))
        {
            Debug.LogWarning($"[Inventory] ?깅줉?섏? ?딆? itemId: {itemId}");
            return false;
        }

        int roomInSlots = GetTotalRoomForItemInSlots(itemId);

        if (roomInSlots <= 0)
        {
            return false;
        }

        int toAdd = Mathf.Min(amount, roomInSlots);

        if (toAdd <= 0)
        {
            return false;
        }

        int placed = PlaceAmountIntoSlots(itemId, toAdd);

        if (placed <= 0)
        {
            return false;
        }

        if (placed != toAdd)
        {
            Debug.LogWarning($"[Inventory] placed: {placed}, expected: {toAdd}. 濡쒖쭅 ?뺤씤 ?꾩슂.");
        }

        for (int i = 0; i < placed; i++)
        {
            itemIds.Add(itemId);

            if (recordPerUnitForUndo)
            {
                undoStack.Push(itemId);
            }
        }

        IncreaseItemCount(itemId, placed);

        addedAmount = placed;

        RaiseInventoryChanged();

        return true;
    }

    public bool TryRemoveItems(string itemId, int amount)
    {
        if (string.IsNullOrWhiteSpace(itemId) || amount <= 0)
        {
            return false;
        }

        itemId = itemId.Trim();

        if (GetItemCount(itemId) < amount)
        {
            return false;
        }

        RemoveAmountFromSlots(itemId, amount);
        RemoveFromItemIdList(itemId, amount);
        DecreaseItemCount(itemId, amount);

        RaiseInventoryChanged();

        return true;
    }

    public bool HasAtLeast(string itemId, int amount)
    {
        if (amount <= 0)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(itemId))
        {
            return false;
        }

        return GetItemCount(itemId.Trim()) >= amount;
    }

    public int GetItemCount(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            return 0;
        }

        if (itemCountById.TryGetValue(itemId.Trim(), out int count))
        {
            return count;
        }

        return 0;
    }

    // [異붽?] 醫뚰겢由??쒕옒洹????ㅻⅨ ?щ’???볦븯?????щ’ ?댁슜???대룞/?⑹튂湲?援먰솚
    public bool TryFindFirstItemIdByType(
        ItemType itemType,
        out string foundItemId)
    {
        foundItemId = string.Empty;

        for (int i = 0; i < inventorySlots.Count; i++)
        {
            InventorySlotData slot = inventorySlots[i];

            if (slot.IsEmpty)
            {
                continue;
            }

            if (!TryGetItemData(slot.itemId, out SO_ItemData itemData))
            {
                continue;
            }

            if (itemData.itemType != itemType)
            {
                continue;
            }

            foundItemId = slot.itemId;
            return true;
        }

        return false;
    }

    public bool TryMoveSlot(int fromIndex, int toIndex)
    {
        if (!IsValidSlotIndex(fromIndex) || !IsValidSlotIndex(toIndex))
        {
            return false;
        }

        if (fromIndex == toIndex)
        {
            return true;
        }

        InventorySlotData fromSlot = inventorySlots[fromIndex];

        if (fromSlot.IsEmpty)
        {
            return false;
        }

        InventorySlotData toSlot = inventorySlots[toIndex];

        if (toSlot.IsEmpty)
        {
            inventorySlots[toIndex] = fromSlot;
            inventorySlots[fromIndex] = new InventorySlotData
            {
                itemId = string.Empty,
                amount = 0
            };

            RaiseInventoryChanged();
            return true;
        }

        if (toSlot.itemId == fromSlot.itemId)
        {
            int maxStack = GetMaxStackForItem(fromSlot.itemId);
            int freeAmount = maxStack - toSlot.amount;

            if (freeAmount <= 0)
            {
                return false;
            }

            int moveAmount = Mathf.Min(freeAmount, fromSlot.amount);
            toSlot.amount += moveAmount;
            fromSlot.amount -= moveAmount;

            inventorySlots[toIndex] = toSlot;
            inventorySlots[fromIndex] = fromSlot.amount > 0
                ? fromSlot
                : new InventorySlotData
                {
                    itemId = string.Empty,
                    amount = 0
                };

            RaiseInventoryChanged();
            return true;
        }

        inventorySlots[fromIndex] = toSlot;
        inventorySlots[toIndex] = fromSlot;

        RaiseInventoryChanged();
        return true;
    }

    private void PrintInventory()
    {
        Debug.Log("[Inventory: List]");

        for (int i = 0; i < itemIds.Count; i++)
        {
            Debug.Log(itemIds[i]);
        }

        Debug.Log($"[Inventory Count] : {itemIds.Count}");

        Debug.Log("[Inventory: Dictionary]");

        foreach (KeyValuePair<string, int> pair in itemCountById)
        {
            Debug.Log($"{pair.Key} : {pair.Value}");
        }

        Debug.Log("[Inventory: Slots]");

        for (int i = 0; i < inventorySlots.Count; i++)
        {
            InventorySlotData slot = inventorySlots[i];
            Debug.Log($"[{i}] {(slot.IsEmpty ? "empty" : $"{slot.itemId} x {slot.amount}")}");
        }
    }

    private void RaiseInventoryChanged()
    {
        InventoryChanged?.Invoke();
    }

    private int GetTotalRoomForItemInSlots(string itemId)
    {
        int maxStack = GetMaxStackForItem(itemId);
        long room = 0;

        for (int i = 0; i < inventorySlots.Count; i++)
        {
            InventorySlotData slot = inventorySlots[i];

            if (slot.IsEmpty)
            {
                room += maxStack;
            }
            else if (slot.itemId == itemId)
            {
                room += maxStack - slot.amount;
            }
        }

        if (room >= int.MaxValue)
        {
            return int.MaxValue;
        }

        return (int)room;
    }

    private int FindFirstStackableSlotIndex(string itemId, int maxStack)
    {
        for (int i = 0; i < inventorySlots.Count; i++)
        {
            InventorySlotData slot = inventorySlots[i];

            if (slot.IsEmpty || slot.itemId != itemId)
            {
                continue;
            }

            if (slot.amount < maxStack)
            {
                return i;
            }
        }

        return -1;
    }

    private int FindFirstEmptySlotIndex()
    {
        for (int i = 0; i < inventorySlots.Count; i++)
        {
            if (inventorySlots[i].IsEmpty)
            {
                return i;
            }
        }

        return -1;
    }

    private int PlaceAmountIntoSlots(string itemId, int amount)
    {
        if (amount <= 0)
        {
            return 0;
        }

        int maxStack = GetMaxStackForItem(itemId);
        int remaining = amount;
        int totalPlaced = 0;

        while (remaining > 0)
        {
            int slotIndex = FindFirstStackableSlotIndex(itemId, maxStack);

            if (slotIndex < 0)
            {
                slotIndex = FindFirstEmptySlotIndex();
            }

            if (slotIndex < 0)
            {
                break;
            }

            InventorySlotData slot = inventorySlots[slotIndex];

            int currentInSlot = slot.IsEmpty ? 0 : slot.amount;
            int canFit = maxStack - currentInSlot;

            if (canFit <= 0)
            {
                Debug.LogWarning("[Inventory] Slot room calculation mismatch."); // [change]
                break;
            }

            int put = Mathf.Min(remaining, canFit);

            slot.itemId = itemId;
            slot.amount = currentInSlot + put;

            inventorySlots[slotIndex] = slot;

            remaining -= put;
            totalPlaced += put;
        }

        return totalPlaced;
    }

    private void RemoveAmountFromSlots(string itemId, int amount)
    {
        int remaining = amount;

        for (int i = inventorySlots.Count - 1; i >= 0 && remaining > 0; i--)
        {
            InventorySlotData slot = inventorySlots[i];

            if (slot.IsEmpty || slot.itemId != itemId)
            {
                continue;
            }

            int take = Math.Min(slot.amount, remaining);

            slot.amount -= take;
            remaining -= take;

            if (slot.amount <= 0)
            {
                slot.itemId = string.Empty;
                slot.amount = 0;
            }

            inventorySlots[i] = slot;
        }
    }

    private void RemoveOneUnitFromSlotsFromEnd(string itemId)
    {
        for (int i = inventorySlots.Count - 1; i >= 0; i--)
        {
            InventorySlotData slot = inventorySlots[i];

            if (slot.IsEmpty || slot.itemId != itemId)
            {
                continue;
            }

            slot.amount--;

            if (slot.amount <= 0)
            {
                slot.itemId = string.Empty;
                slot.amount = 0;
            }

            inventorySlots[i] = slot;
            return;
        }
    }

    private bool IsValidSlotIndex(int slotIndex)
    {
        return slotIndex >= 0 && slotIndex < inventorySlots.Count;
    }

    private bool IsRegisteredItemId(string targetId)
    {
        return itemCatalogManager != null && itemCatalogManager.IsRegistered(targetId);
    }

    private int GetMaxStackForItem(string itemId)
    {
        int maxStack = itemCatalogManager != null ? itemCatalogManager.GetMaxStack(itemId) : 1;
        return Mathf.Max(1, maxStack);
    }

    private string ResolveDisplayName(string itemId)
    {
        return itemCatalogManager != null ? itemCatalogManager.ResolveDisplayName(itemId) : itemId;
    }

    private void IncreaseItemCount(string itemId, int amount)
    {
        if (itemCountById.TryGetValue(itemId, out int currentCount))
        {
            itemCountById[itemId] = currentCount + amount;
        }
        else
        {
            itemCountById[itemId] = amount;
        }
    }

    private void DecreaseItemCount(string itemId, int amount)
    {
        if (!itemCountById.TryGetValue(itemId, out int currentCount))
        {
            return;
        }

        int nextCount = currentCount - amount;

        if (nextCount <= 0)
        {
            itemCountById.Remove(itemId);
        }
        else
        {
            itemCountById[itemId] = nextCount;
        }
    }

    private void RemoveFromItemIdList(string itemId, int amount)
    {
        int removed = 0;

        for (int i = itemIds.Count - 1; i >= 0 && removed < amount; i--)
        {
            if (itemIds[i] == itemId)
            {
                itemIds.RemoveAt(i);
                removed++;
            }
        }
    }

    private void EnsureCatalogReference()
    {
        if (itemCatalogManager == null)
        {
            itemCatalogManager = FindFirstObjectByType<ItemCatalogManager>();
        }

        if (itemCatalogManager == null)
        {
            Debug.LogWarning("[Inventory] ItemCatalogManager 李몄“媛 ?놁뒿?덈떎. ?꾩씠???깅줉 寃利앹씠 ?ㅽ뙣?????덉뒿?덈떎.");
        }
    }
}
