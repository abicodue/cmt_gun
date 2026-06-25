using UnityEngine;

public class InventoryCommandRouter : MonoBehaviour
{
    public static bool IsAnyInventoryOpen { get; private set; } // [add]

    [SerializeField]
    private PlayerInputReader inputReader;
    [SerializeField]
    private Inventory inventory;
    [SerializeField]
    private GameObject inventoryUIPanel;
    [SerializeField]
    private InventoryGridUI inventoryGridUI;
    [SerializeField]
    private HotbarUI hotbarUI; // [add]
    [SerializeField]
    private GameObject hotbarUIPanel; // [add]
    [SerializeField]
    private PlayerController3D playerController;
    [SerializeField]
    private PlayerWeaponController playerWeaponController;

    private void Awake()
    {
        if (inputReader == null)
        {
            inputReader = GetComponent<PlayerInputReader>();
        }

        if (playerWeaponController == null)
        {
            playerWeaponController = GetComponent<PlayerWeaponController>();
        }
    }

    private void OnEnable()
    {
        if (inventory != null)
        {
            inventory.InventoryChanged += OnInventoryChanged; // [add]
        }
    }

    private void OnDisable()
    {
        if (inventory != null)
        {
            inventory.InventoryChanged -= OnInventoryChanged; // [add]
        }

        if (inventoryUIPanel != null && inventoryUIPanel.activeSelf) // [add]
        {
            IsAnyInventoryOpen = false; // [add]
        }
    }

    private void Start()
    {
        SyncHotbarVisibility(); // [change]
    }

    private void Update()
    {
        if (inventory == null)
        {
            return;
        }

        if (inputReader == null)
        {
            return;
        }

        if (EscapeMenuController.IsEscapeMenuOpen) // [change]
        {
            return; // [add]
        }

        if (inputReader.ToggleInventoryPressedThisFrame)
        {
            ToggleInventoryPanel();
        }

        HandleHotbarInput(); // [add]

        /*
        if (Input.GetKeyDown(KeyCode.Z))
        {
            inventory.UndoLastPickup();
        }
        */
    }

    private void ToggleInventoryPanel()
    {
        if (inventoryUIPanel == null)
        {
            return;
        }

        bool willShow = !inventoryUIPanel.activeSelf;

        if (willShow)
        {
            inventoryUIPanel.SetActive(true); // [change]
            SetHotbarVisible(false); // [change]
            RefreshInventoryGridIfPossible();
            IsAnyInventoryOpen = true; // [add]

            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            if (playerController != null)
            {
                playerController.LockCameraRotation();
            }

            if (playerWeaponController != null)
            {
                playerWeaponController.enabled = false;
            }

            PlayInventoryToggleSound();
        }
        else
        {
            ClearInventoryTooltipIfPossible(); // [add]
            SetHotbarVisible(true); // [change]
            inventoryUIPanel.SetActive(false); // [change]
            IsAnyInventoryOpen = false; // [add]

            EscapeMenuController.ApplyCursorStateForOpenWindows(); // [change]

            if (playerController != null)
            {
                playerController.UnlockCameraRotation();
            }

            if (playerWeaponController != null)
            {
                playerWeaponController.enabled = true;
            }

            PlayInventoryToggleSound();
        }

    }

    public bool CloseInventoryPanelIfOpen() // [add]
    {
        if (inventoryUIPanel == null || !inventoryUIPanel.activeSelf)
        {
            return false;
        }

        ClearInventoryTooltipIfPossible(); // [add]
        SetHotbarVisible(true); // [add]
        inventoryUIPanel.SetActive(false); // [add]
        IsAnyInventoryOpen = false; // [add]

        EscapeMenuController.ApplyCursorStateForOpenWindows(); // [change]

        if (playerController != null)
        {
            playerController.UnlockCameraRotation(); // [add]
        }

        if (playerWeaponController != null)
        {
            playerWeaponController.enabled = true; // [add]
        }

        PlayInventoryToggleSound();

        return true; // [add]
    }

    private void PlayInventoryToggleSound()
    {
        if (SoundManager.Instance == null)
        {
            return;
        }

        SoundManager.Instance.PlaySFX(
            ResourcePaths.Sounds.InventoryToggle,
            1f,
            Random.Range(0.95f, 1.05f));
    }

    private void RefreshInventoryGridIfPossible()
    {
        InventoryGridUI grid = GetInventoryGridUI(); // [change]

        if (grid != null)
        {
            grid.RefreshDisplay();
        }
    }

    private void ClearInventoryTooltipIfPossible()
    {
        InventoryGridUI grid = GetInventoryGridUI(); // [add]

        if (grid != null)
        {
            grid.ClearTooltip(); // [add]
        }
    }

    private void OnInventoryChanged()
    {
        RefreshInventoryGridIfPossible(); // [add]
        RefreshHotbarIfPossible(); // [add]
    }

    private void HandleHotbarInput()
    {
        if (inventoryUIPanel != null && inventoryUIPanel.activeSelf)
        {
            return;
        }

        InventoryGridUI grid = GetInventoryGridUI();

        if (grid == null)
        {
            return;
        }

        int pressedSlotIndex = inputReader.PressedHotbarSlotIndexThisFrame; // [change]

        if (pressedSlotIndex < 0)
        {
            return;
        }

        grid.UseSlotLikeRightClick(pressedSlotIndex); // [add]
        RefreshHotbarIfPossible(); // [add]
    }

    private void SyncHotbarVisibility()
    {
        bool inventoryOpen = inventoryUIPanel != null && inventoryUIPanel.activeSelf;
        IsAnyInventoryOpen = inventoryOpen; // [add]
        SetHotbarVisible(!inventoryOpen); // [change]
    }

    private void SetHotbarVisible(bool visible)
    {
        EnsureHotbarReference(); // [add]

        if (hotbarUIPanel != null)
        {
            hotbarUIPanel.SetActive(visible); // [add]
        }

        if (visible)
        {
            RefreshHotbarIfPossible(); // [add]
        }
    }

    private void RefreshHotbarIfPossible()
    {
        EnsureHotbarReference(); // [add]

        if (hotbarUI != null)
        {
            hotbarUI.RefreshDisplay(); // [add]
        }
    }

    private InventoryGridUI GetInventoryGridUI()
    {
        if (inventoryGridUI != null)
        {
            return inventoryGridUI;
        }

        if (inventoryUIPanel != null)
        {
            inventoryGridUI =
                inventoryUIPanel.GetComponentInChildren<InventoryGridUI>(true);
        }

        return inventoryGridUI;
    }

    private void EnsureHotbarReference()
    {
        if (hotbarUI == null)
        {
            hotbarUI = FindFirstObjectByType<HotbarUI>();
        }

        if (hotbarUIPanel == null && hotbarUI != null)
        {
            hotbarUIPanel = hotbarUI.gameObject;
        }
    }

}
