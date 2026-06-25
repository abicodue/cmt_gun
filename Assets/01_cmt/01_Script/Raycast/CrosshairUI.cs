using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CrosshairUI : MonoBehaviour
{
    [SerializeField]
    private PlayerInputReader inputReader;

    [SerializeField]
    private PlayerInteractionDetector interactionDetector;

    [SerializeField]
    private CanvasGroup infoCanvasGroup;

    [SerializeField]
    private TMP_Text promptText;

    [SerializeField]
    private string interactActionDisplayName = "Interact";

    [SerializeField]
    private TMP_Text descriptionText;

    [SerializeField]
    private string promptFormat = defaultPromptFormat;

    private const string defaultPromptFormat = "[{0}] {1}";

    /*
    [SerializeField]
    private string promptFormat = "[E] {0}";
    */

    // [SerializeField]
    // private bool showItemDescription = true;

    [Header("Crosshair")]
    [SerializeField]
    private Image horizontalLineImage;

    [SerializeField]
    private Image verticalLineImage;

    [SerializeField]
    private Color normalCrosshairColor = Color.white;

    [SerializeField]
    private Color interactableCrosshairColor = Color.yellow;

    [SerializeField]
    private GameObject crosshairRoot;

    [Header("Hide When Active")]
    [SerializeField]
    private GameObject[] hideWhenActivePanels;

    private void Awake()
    {
        if (inputReader == null)
        {
            inputReader = FindFirstObjectByType<PlayerInputReader>();
        }

        if (interactionDetector == null)
        {
            interactionDetector = FindFirstObjectByType<PlayerInteractionDetector>();
        }

        if (infoCanvasGroup == null)
        {
            infoCanvasGroup = GetComponentInChildren<CanvasGroup>();
        }

        HideInfo();
        SetCrosshairColor(false);
    }

    private void Update()
    {
        if (IsAnyHidePanelActive())
        {
            HideInfo();
            SetCrosshairColor(false);
            SetCrosshairVisible(false);
            return;
        }
        else
        {
            SetCrosshairVisible(true);
        }

        if (interactionDetector == null)
        {
            HideInfo();
            SetCrosshairColor(false);
            return;
        }

        if (TryBuildInfo(out string prompt, out string description))
        {
            Show(prompt, description);
            SetCrosshairColor(true);
        }
        else
        {
            HideInfo();
            SetCrosshairColor(false);
        }
    }

    private bool TryBuildInfo(out string prompt, out string description)
    {
        prompt = string.Empty;
        description = string.Empty;

        WorldItem worldItem = interactionDetector.CurrentWorldItem; // [add]

        if (worldItem != null) // [add]
        {
            if (!worldItem.CanInteract(interactionDetector.Actor)) // [add]
            {
                return false; // [add]
            }

            prompt = FormatPrompt(worldItem.GetInteractPrompt()); // [add]
            description = worldItem.Description; // [add]

            return true; // [add]
        }

        IInteractable interactable = interactionDetector.CurrentInteractable;

        if (interactable == null)
        {
            return false;
        }

        if (!interactable.CanInteract(interactionDetector.Actor))
        {
            return false;
        }

        prompt = FormatPrompt(interactable.GetInteractPrompt());
        description = string.Empty;

        return true;


        /*
        WorldItem worldItem = interactionDetector.CurrentWorldItem;

        if (worldItem != null)
        {
            string itemName = worldItem.DisplayName;

            if (string.IsNullOrWhiteSpace(itemName))
            {
                itemName = GetCleanName(worldItem.gameObject);
            }

            prompt = worldItem.CanPickup
                ? FormatPrompt(itemName)
                : $"{itemName}";

            description = showItemDescription ? worldItem.Description : string.Empty;

            return true;
        }

        GameObject target = interactionDetector.CurrentTarget;

        if (target == null)
        {
            return false;
        }

        MerchantInteractable merchant = target.GetComponentInParent<MerchantInteractable>();

        if (merchant != null)
        {
            prompt = FormatPrompt(GetCleanName(merchant.gameObject));
            description = string.Empty;
            return true;
        }

        Shop shop = interactionDetector.CurrentShop;

        if (shop != null)
        {
            prompt = FormatPrompt(GetCleanName(shop.gameObject));
            description = string.Empty;
            return true;
        }

        prompt = FormatPrompt(GetCleanName(target));
        description = string.Empty;

        return true;
        */
    }

    private void Show(string prompt, string description)
    {
        if (infoCanvasGroup != null)
        {
            infoCanvasGroup.alpha = 1f;
            infoCanvasGroup.interactable = false;
            infoCanvasGroup.blocksRaycasts = false;
        }

        if (promptText != null)
        {
            promptText.gameObject.SetActive(true); // [add]
            promptText.text = prompt;
        }

        if (descriptionText != null)
        {
            bool hasDescription = !string.IsNullOrWhiteSpace(description);

            descriptionText.gameObject.SetActive(hasDescription);
            descriptionText.text = hasDescription ? description : string.Empty;
        }
    }

    private void HideInfo()
    {
        if (infoCanvasGroup != null)
        {
            infoCanvasGroup.alpha = 0f;
            infoCanvasGroup.interactable = false;
            infoCanvasGroup.blocksRaycasts = false;
        }

        if (promptText != null)
        {
            promptText.text = string.Empty;
            promptText.gameObject.SetActive(false); // [add]
        }

        if (descriptionText != null)
        {
            descriptionText.text = string.Empty;
            descriptionText.gameObject.SetActive(false);
        }
    }

    private void SetCrosshairColor(bool hasInteractableTarget)
    {
        Color targetColor = hasInteractableTarget
            ? interactableCrosshairColor
            : normalCrosshairColor;
        
        if (horizontalLineImage != null)
        {
            horizontalLineImage.color = targetColor;
        }

        if (verticalLineImage != null)
        {
            verticalLineImage.color = targetColor;
        }
    }

    private void SetCrosshairVisible(bool visible)
    {
        if (crosshairRoot != null)
        {
            crosshairRoot.SetActive(visible);
        }
    }

    private bool IsAnyHidePanelActive()
    {
        if (hideWhenActivePanels == null)
        {
            return false;
        }

        for (int i = 0; i < hideWhenActivePanels.Length; i++)
        {
            GameObject panel = hideWhenActivePanels[i];

            if (panel != null && panel.activeInHierarchy)
            {
                return true;
            }
        }

        return false;
    }

    private string FormatPrompt(string targetName)
    {
        if (string.IsNullOrWhiteSpace(targetName))
        {
            targetName = $"Target";
        }

        string actionDisplayName = inputReader != null ? inputReader.InteractActionKey : interactActionDisplayName;

        if (string.IsNullOrWhiteSpace(actionDisplayName))
        {
            actionDisplayName = "Interact";
        }

        string format = promptFormat;

        if (string.IsNullOrWhiteSpace(promptFormat))
        {
            format = defaultPromptFormat;
        }

        return string.Format(format, actionDisplayName, targetName);
    }

    private string GetCleanName(GameObject target)
    {
        if (target == null)
        {
            return string.Empty;
        }

        string result = target.name;
        result = result.Replace("(Clone)", string.Empty);
        result = result.Trim();

        return result;
    }
}
