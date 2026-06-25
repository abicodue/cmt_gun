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

    private InteractionRange currentInteractionRange;
    private Shop currentOpenedShop; // [추가] 현재 열려있는 상점 참조 유지

    public void OpenShopPanel(Shop targetShop)
    {
        if (shopUIPanel == null || targetShop == null)
        {
            return;
        }

        // [수정] shopGridUI가 비어있다면 shopUIPanel에서 자동으로 찾아서 넣어줍니다.
        if (shopGridUI == null && shopUIPanel != null)
        {
            shopGridUI = shopUIPanel.GetComponentInChildren<ShopGridUI>(true);
        }

        // [추가] 열려있는 상점 저장 및 환영 인사 재생 (말 끊기 방식 + 말풍선)
        currentOpenedShop = targetShop;
        if (currentOpenedShop != null)
        {
            if (currentOpenedShop.interactSound != null && SoundManager.Instance != null)
            {
                SoundManager.Instance.PlayVoice(currentOpenedShop.interactSound);
            }
            currentOpenedShop.ShowBubbleDialogue(currentOpenedShop.welcomeMessage);
        }

        // [수정] UI 패널을 먼저 활성화(SetActive)해야 새로 생성되는 슬롯들의 TextMeshPro Awake()가 정상 작동하여 에러가 나지 않습니다.
        shopUIPanel.SetActive(true);

        if (shopGridUI != null)
        {
            shopGridUI.SetShop(targetShop);
        }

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

        // [추가] NPC에서 멀어지면 상점 닫기 이벤트 구독
        currentInteractionRange = targetShop.GetComponent<InteractionRange>();
        if (currentInteractionRange != null)
        {
            // 중복 구독 방지를 위해 한 번 빼주고 다시 구독
            currentInteractionRange.OnPlayerLeave.RemoveListener(CloseShopPanel);
            currentInteractionRange.OnPlayerLeave.AddListener(CloseShopPanel);
        }
    }

    private void CloseShopPanel()
    {
        if (shopUIPanel == null)
        {
            return;
        }

        // [추가] 작별 인사 재생 (말 끊기 방식 + 말풍선)
        if (currentOpenedShop != null)
        {
            if (currentOpenedShop.exitSound != null && SoundManager.Instance != null)
            {
                SoundManager.Instance.PlayVoice(currentOpenedShop.exitSound);
            }
            currentOpenedShop.ShowBubbleDialogue(currentOpenedShop.exitMessage);
        }
        currentOpenedShop = null; // 초기화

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

        // [추가] 구독 해제
        if (currentInteractionRange != null)
        {
            currentInteractionRange.OnPlayerLeave.RemoveListener(CloseShopPanel);
            currentInteractionRange = null;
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
