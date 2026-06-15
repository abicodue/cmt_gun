using UnityEngine;

public class ShopCommandRouter : MonoBehaviour
{
    [SerializeField]
    private PlayerInputReader inputReader;

    [SerializeField]
    private GameObject shopUIPanel;

    [SerializeField]
    private ShopGridUI shopGridUI;

    [SerializeField]
    private PlayerController3D playerController;

    [SerializeField]
    private PlayerWeaponController playerWeaponController; // [추가]

    [SerializeField]
    private PlayerInteractionDetector interactionDetector;    

    /*
    [SerializeField]
    private KeyCode openKey = KeyCode.E;
    */

    [Header("Input Block Panels")]
    [SerializeField]
    private GameObject[] inputBlockPanels;

    private void Awake()
    {
        if (inputReader == null)
        {
            inputReader = GetComponent<PlayerInputReader>();
        }

        if (interactionDetector == null)
        {
            interactionDetector = GetComponent<PlayerInteractionDetector>();
        }

        if (playerWeaponController == null) // [추가]
        {
            playerWeaponController = GetComponent<PlayerWeaponController>();
        }
    }

    private void Update()
    {
        if (inputReader == null)
        {
            return;
        }

        if (!inputReader.InteractPressedThisFrame)
        {
            return;
        }

        if (shopUIPanel != null && shopUIPanel.activeSelf)
        {
            CloseShopPanel();
            return;
        }

        if (IsInputBlocked())
        {
            return;
        }

        if (interactionDetector == null)
        {
            return;
        }

        IInteractable interactable = interactionDetector.CurrentInteractable;

        Shop targetShop = interactable as Shop;
        
        // Shop targetShop = GetCurrentShop();

        if (targetShop == null)
        {
            return;
        }

        GameObject actor = interactionDetector.Actor;

        if (!interactable.CanInteract(actor))
        {
            return;
        }

        interactable.Interact(actor);
    }

    private Shop GetCurrentShop()
    {
        if (interactionDetector == null)
        {
            return null;
        }

        if (interactionDetector.CurrentShop != null)
        {
            return interactionDetector.CurrentShop;
        }

        if (interactionDetector.CurrentTarget != null)
        {
            return interactionDetector.CurrentTarget.GetComponentInParent<Shop>();
        }

        return null;
    }

    public void OpenShopPanel(Shop targetShop)
    {
        if (shopUIPanel == null || targetShop == null)
        {
            return;
        }

        if (shopGridUI != null)
        {
            shopGridUI.SetShop(targetShop);
        }

        shopUIPanel.SetActive(true);
        RefreshShopGridIfPossible();

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        if (playerController != null)
        {
            playerController.LockCameraRotation();
        }

        if (playerWeaponController != null) // [추가]
        {
            playerWeaponController.enabled = false;
        }
    }

    private void CloseShopPanel()
    {
        if (shopUIPanel == null)
        {
            return;
        }

        shopUIPanel.SetActive(false);

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        if (playerController != null)
        {
            playerController.UnlockCameraRotation();
        }

        if (playerWeaponController != null) // [추가]
        {
            playerWeaponController.enabled = true;
        }
    }

    private void RefreshShopGridIfPossible()
    {
        ShopGridUI grid = shopGridUI;

        if (grid == null && shopUIPanel != null)
        {
            grid = shopUIPanel.GetComponentInChildren<ShopGridUI>(true);
        }

        if (grid != null)
        {
            grid.RefreshDisplay();
        }
    }

    private bool IsInputBlocked()
    {
        if (inputBlockPanels == null)
        {
            return false;
        }

        for (int i = 0; i < inputBlockPanels.Length; i++)
        {
            GameObject panel = inputBlockPanels[i];

            if (panel != null && panel.activeInHierarchy)
            {
                return true;
            }
        }

        return false;
    }
}
