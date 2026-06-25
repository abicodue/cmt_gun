using System.Reflection; // [add]
using UnityEngine;
using UnityEngine.SceneManagement; // [add]

public class EscapeMenuController : MonoBehaviour
{
    [SerializeField] private PlayerInputReader inputReader; // [add]
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject hotkeyPanel; // [add]
    [SerializeField] private string introSceneName = "Intro";
    [SerializeField] private bool pauseGameWhenOpen = true;
    [SerializeField] private SaveFeedbackUI saveFeedbackUI; // [add]
    [SerializeField] private string savePointOnlyMessage =
        "세이브포인트에서만 저장할 수 있습니다."; // [add]

    private bool isOpen;
    private bool destroyPersistentRootAfterSceneLoad; // [add]

    public static bool IsEscapeMenuOpen { get; private set; } // [change]

    private void Awake()
    {
        if (inputReader == null)
        {
            inputReader = FindFirstObjectByType<PlayerInputReader>(); // [add]
        }

        SetMenuVisible(false);
    }

    private void OnDisable()
    {
        if (destroyPersistentRootAfterSceneLoad) // [add]
        {
            SceneManager.sceneLoaded -= OnIntroSceneLoaded; // [add]
            destroyPersistentRootAfterSceneLoad = false; // [add]
        }

        if (isOpen)
        {
            IsEscapeMenuOpen = false; // [change]
            Time.timeScale = 1f; // [add]
        }
    }

    private void Update()
    {
        if (inputReader == null)
        {
            return;
        }

        if (inputReader.EscapeMenuPressedThisFrame)
        {
            HandleEscapeMenuInput(); // [change]
        }
    }

    public void Continue() // [add]
    {
        ContinueGame();
    }

    public void Save() // [add]
    {
        SaveGame();
    }

    public void Options() // [add]
    {
        OpenSettings();
    }

    public void Hotkeys() // [add]
    {
        OpenHotkeys();
    }

    public void Logout() // [add]
    {
        LogoutToIntro();
    }

    public void Exit() // [add]
    {
        ExitGame();
    }

    public void ContinueGame()
    {
        SetMenuVisible(false);
    }

    public void SaveGame()
    {
        ShowSaveFeedback(savePointOnlyMessage); // [change]
    }

    private void ShowSaveFeedback(string message) // [add]
    {
        if (saveFeedbackUI == null) // [add]
        {
            saveFeedbackUI = FindFirstObjectByType<SaveFeedbackUI>(); // [add]
        }

        if (saveFeedbackUI != null) // [add]
        {
            saveFeedbackUI.Show(message); // [add]
            return; // [add]
        }

        Debug.Log(message); // [add]
    }

    public void OpenSettings()
    {
        if (menuPanel != null)
        {
            menuPanel.SetActive(false); // [add]
        }

        if (hotkeyPanel != null) // [add]
        {
            hotkeyPanel.SetActive(false); // [add]
        }

        if (settingsPanel != null)
        {
            settingsPanel.SetActive(true);
        }
    }

    public void OpenHotkeys() // [add]
    {
        if (menuPanel != null)
        {
            menuPanel.SetActive(false); // [add]
        }

        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false); // [add]
        }

        if (hotkeyPanel != null)
        {
            hotkeyPanel.SetActive(true); // [add]
        }
    }

    public void CloseSettings()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }

        if (menuPanel != null && isOpen)
        {
            menuPanel.SetActive(true); // [add]
        }
    }

    public void CloseHotkeys() // [add]
    {
        if (hotkeyPanel != null)
        {
            hotkeyPanel.SetActive(false); // [add]
        }

        if (menuPanel != null && isOpen)
        {
            menuPanel.SetActive(true); // [add]
        }
    }

    public void LogoutToIntro()
    {
        Time.timeScale = 1f;
        IsEscapeMenuOpen = false; // [change]
        RegisterPersistentRootDestroyAfterSceneLoad(); // [change]

        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadScene(introSceneName); // [change]
            return;
        }

        SceneManager.LoadScene(introSceneName); // [change]
    }

    public void ExitGame()
    {
        GameSaveManager saveManager = GetSaveManager();

        if (saveManager != null)
        {
            saveManager.QuitGame();
            return;
        }

        Application.Quit();
    }

    private void ToggleMenu()
    {
        SetMenuVisible(!isOpen);
    }

    private void HandleEscapeMenuInput() // [add]
    {
        if (isOpen &&
            settingsPanel != null &&
            settingsPanel.activeSelf) // [add]
        {
            CloseSettings(); // [add]
            return; // [add]
        }

        if (isOpen &&
            hotkeyPanel != null &&
            hotkeyPanel.activeSelf) // [add]
        {
            CloseHotkeys(); // [add]
            return; // [add]
        }

        if (CloseOpenWindows())
        {
            return;
        }

        SetMenuVisible(true); // [add]
    }

    private bool CloseOpenWindows() // [add]
    {
        bool closedAnyWindow = false;

        if (isOpen)
        {
            SetMenuVisible(false);
            closedAnyWindow = true;
        }

        if (CloseInventoryWindow())
        {
            closedAnyWindow = true;
        }

        if (CloseShopWindow())
        {
            closedAnyWindow = true;
        }

        if (closedAnyWindow)
        {
            ApplyCursorStateForOpenWindows(); // [change]
        }

        return closedAnyWindow;
    }

    private void RegisterPersistentRootDestroyAfterSceneLoad() // [add]
    {
        if (destroyPersistentRootAfterSceneLoad) // [add]
        {
            return; // [add]
        }

        destroyPersistentRootAfterSceneLoad = true; // [add]
        SceneManager.sceneLoaded += OnIntroSceneLoaded; // [add]
    }

    private void OnIntroSceneLoaded(Scene scene, LoadSceneMode mode) // [add]
    {
        if (scene.name != introSceneName) // [add]
        {
            return; // [add]
        }

        SceneManager.sceneLoaded -= OnIntroSceneLoaded; // [add]
        destroyPersistentRootAfterSceneLoad = false; // [add]
        PersistentRoot.DestroyCurrentRoot(); // [change]
    }

    private bool CloseInventoryWindow() // [add]
    {
        InventoryCommandRouter inventoryCommand =
            FindFirstObjectByType<InventoryCommandRouter>(
                FindObjectsInactive.Include);

        return inventoryCommand != null &&
            inventoryCommand.CloseInventoryPanelIfOpen();
    }

    private bool CloseShopWindow() // [add]
    {
        ShopCommandRouter shopCommand =
            FindFirstObjectByType<ShopCommandRouter>(
                FindObjectsInactive.Include);

        if (shopCommand == null)
        {
            return false;
        }

        FieldInfo shopPanelField = typeof(ShopCommandRouter).GetField(
            "shopUIPanel",
            BindingFlags.Instance |
            BindingFlags.NonPublic);

        GameObject shopPanel =
            shopPanelField != null
                ? shopPanelField.GetValue(shopCommand) as GameObject
                : null;

        if (shopPanel == null || !shopPanel.activeSelf)
        {
            return false;
        }

        MethodInfo closeMethod = typeof(ShopCommandRouter).GetMethod(
            "CloseShopPanel",
            BindingFlags.Instance |
            BindingFlags.NonPublic);

        if (closeMethod != null)
        {
            closeMethod.Invoke(shopCommand, null);
            return true;
        }

        shopPanel.SetActive(false);
        return true;
    }

    public static void ApplyCursorStateForOpenWindows() // [add]
    {
        bool keepCursorVisible =
            IsEscapeMenuOpen ||
            InventoryCommandRouter.IsAnyInventoryOpen ||
            IsShopWindowOpen(); // [change]

        Cursor.visible = keepCursorVisible;
        Cursor.lockState = keepCursorVisible
            ? CursorLockMode.None
            : CursorLockMode.Locked;
    }

    private void SetMenuVisible(bool visible)
    {
        isOpen = visible;
        IsEscapeMenuOpen = visible; // [change]

        if (menuPanel != null)
        {
            menuPanel.SetActive(visible);
        }

        if (!visible && settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }

        if (!visible && hotkeyPanel != null) // [add]
        {
            hotkeyPanel.SetActive(false); // [add]
        }

        if (pauseGameWhenOpen)
        {
            Time.timeScale = visible ? 0f : 1f;
        }

        ApplyCursorStateForOpenWindows(); // [change]
    }

    private static bool IsShopWindowOpen() // [add]
    {
        ShopCommandRouter shopCommand =
            FindFirstObjectByType<ShopCommandRouter>(
                FindObjectsInactive.Include);

        if (shopCommand == null)
        {
            return false;
        }

        FieldInfo shopPanelField = typeof(ShopCommandRouter).GetField(
            "shopUIPanel",
            BindingFlags.Instance |
            BindingFlags.NonPublic);

        GameObject shopPanel =
            shopPanelField != null
                ? shopPanelField.GetValue(shopCommand) as GameObject
                : null;

        return shopPanel != null && shopPanel.activeSelf;
    }

    private static GameSaveManager GetSaveManager()
    {
        if (GameSaveManager.Instance != null)
        {
            return GameSaveManager.Instance;
        }

        GameSaveManager saveManager =
            FindFirstObjectByType<GameSaveManager>(); // [change]

        if (saveManager != null)
        {
            return saveManager; // [add]
        }

        return GameSaveManager.GetOrCreateInstance(); // [add]
    }
}
