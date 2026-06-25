using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameSaveManager : MonoBehaviour
{
    [Serializable]
    private class SaveData
    {
        public string sceneName;
        public Vector3 playerPosition;
        public Vector3 playerEulerAngles;
        public float playerHp; // [add]
        public float playerStamina; // [add]
        public List<InventorySlotData> inventorySlots; // [add]
        public EquipmentSaveData equipment; // [add]
        public List<WorldItemSaveData> worldItems; // [add]
        public string sessionId; // [add]
    }

    private const string SaveKey = "cmt_gun_save_data"; // [add]
    private static string currentSessionId; // [add]

    [Serializable]
    private class EquipmentSaveData // [add]
    {
        public string mainWeaponId;
        public string shieldId;
        public string helmetId;
        public string chestId;
        public string pantsId;
        public string bootsId;
    }

    [Serializable]
    private class WorldItemSaveData // [add]
    {
        public string hierarchyPath;
        public string itemId;
        public int amount;
        public Vector3 position;
        public Vector3 eulerAngles;
        public Vector3 scale;
    }

    public static GameSaveManager Instance { get; private set; }

    [Header("World Item Restore")]
    [SerializeField] private WorldItem worldItemPrefab; // [add]
    [SerializeField] private Transform worldItemRoot; // [add]

    [Header("Initial Game State")]
    [SerializeField] private bool captureInitialStateOnStart = true; // [add]

    private SaveData pendingLoadData;
    private SaveData initialGameData; // [add]

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState() // [add]
    {
        Instance = null; // [add]
        currentSessionId = Guid.NewGuid().ToString(); // [add]
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap() // [add]
    {
        EnsureCurrentSessionId(); // [add]

        if (FindPersistentRoot() == null &&
            FindFirstObjectByType<GameSaveManager>() == null) // [add]
        {
            return; // [add]
        }

        EnsureInstance(); // [add]
    }

    public static GameSaveManager GetOrCreateInstance() // [add]
    {
        return EnsureInstance(); // [add]
    }

    private static GameSaveManager EnsureInstance() // [add]
    {
        if (Instance != null)
        {
            AttachToPersistentRoot(Instance, FindPersistentRoot()); // [add]
            return Instance;
        }

        PersistentRoot persistentRoot = FindPersistentRoot(); // [add]

        GameSaveManager existingManager =
            FindFirstObjectByType<GameSaveManager>();

        if (existingManager != null)
        {
            Instance = existingManager;
            AttachToPersistentRoot(existingManager, persistentRoot); // [change]
            return Instance;
        }

        if (persistentRoot != null) // [add]
        {
            Instance = persistentRoot.GetComponent<GameSaveManager>(); // [add]

            if (Instance == null) // [add]
            {
                Instance =
                    persistentRoot.gameObject.AddComponent<GameSaveManager>(); // [add]
            }

            return Instance; // [add]
        }

        return null; // [change]
    }

    private static void EnsureCurrentSessionId() // [add]
    {
        if (string.IsNullOrWhiteSpace(currentSessionId)) // [add]
        {
            currentSessionId = Guid.NewGuid().ToString(); // [add]
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        AttachToPersistentRoot(this, FindPersistentRoot()); // [change]
    }

    private static PersistentRoot FindPersistentRoot() // [add]
    {
        if (PersistentRoot.Instance != null) // [add]
        {
            return PersistentRoot.Instance; // [add]
        }

        return FindFirstObjectByType<PersistentRoot>(); // [add]
    }

    private static void AttachToPersistentRoot( // [add]
        GameSaveManager manager,
        PersistentRoot persistentRoot)
    {
        if (manager == null) // [add]
        {
            return; // [add]
        }

        if (persistentRoot != null) // [add]
        {
            if (manager.transform.root != persistentRoot.transform) // [add]
            {
                manager.transform.SetParent(persistentRoot.transform); // [add]
            }

            return; // [add]
        }

        Debug.LogWarning(
            "[Save] PersistentRoot was not found. " +
            "GameSaveManager will not be marked DontDestroyOnLoad."); // [change]
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnDestroy() // [add]
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private IEnumerator Start() // [add]
    {
        if (!captureInitialStateOnStart)
        {
            yield break;
        }

        yield return null;
        CaptureInitialGameStateIfNeeded();
    }

    public bool SaveCurrentGame()
    {
        EnsureCurrentSessionId(); // [add]

        Transform playerTransform = FindPlayerTransform();

        if (playerTransform == null)
        {
            Debug.LogWarning("[Save] Player was not found.");
            return false;
        }

        SaveData saveData = CreateSaveDataFromCurrentState(playerTransform); // [add]

        string json = JsonUtility.ToJson(saveData);
        PlayerPrefs.SetString(SaveKey, json);
        PlayerPrefs.Save();

        Debug.Log(
            $"[Save] Saved: {saveData.sceneName} / " +
            $"{saveData.playerPosition}");

        return true;
    }

    public bool LoadLastSave()
    {
        if (!TryLoadSaveData(out SaveData saveData))
        {
            Debug.LogWarning("[Save] Save data was not found.");
            return false;
        }

        pendingLoadData = saveData;
        Time.timeScale = 1f;
        ScenePlayerSpawnManager.SuppressNextSpawn(); // [add]

        LoadScene(saveData.sceneName);
        return true;
    }

    public bool LoadLastSaveOrInitialState() // [add]
    {
        if (TryLoadSaveData(out SaveData saveData) &&
            IsCurrentSessionSaveData(saveData)) // [change]
        {
            pendingLoadData = saveData;
            Time.timeScale = 1f;
            ScenePlayerSpawnManager.SuppressNextSpawn(); // [add]

            LoadScene(saveData.sceneName);
            return true;
        }

        return LoadInitialGameState();
    }

    public bool LoadInitialGameState() // [add]
    {
        if (initialGameData == null)
        {
            Debug.LogWarning("[Save] Initial game state was not found.");
            return false;
        }

        pendingLoadData = CloneSaveData(initialGameData);
        Time.timeScale = 1f;
        ScenePlayerSpawnManager.SuppressNextSpawn(); // [add]

        LoadScene(pendingLoadData.sceneName);
        return true;
    }

    public void LoadScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogWarning("[Save] Scene name is empty.");
            return;
        }

        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadScene(sceneName);
            return;
        }

        SceneManager.LoadScene(sceneName);
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public bool HasSave()
    {
        return PlayerPrefs.HasKey(SaveKey);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (pendingLoadData == null)
        {
            StartCoroutine(CaptureInitialGameStateAfterFrame()); // [add]
            return;
        }

        if (scene.name != pendingLoadData.sceneName)
        {
            return;
        }

        StartCoroutine(RestorePlayerAfterFrame(pendingLoadData));
        pendingLoadData = null;
    }

    private IEnumerator RestorePlayerAfterFrame(SaveData saveData)
    {
        yield return null;

        Transform playerTransform = FindPlayerTransform();

        if (playerTransform == null)
        {
            Debug.LogWarning("[Save] Player to restore was not found.");
            yield break;
        }

        playerTransform.SetPositionAndRotation(
            saveData.playerPosition,
            Quaternion.Euler(saveData.playerEulerAngles));

        SnapPlayerViewDirection(playerTransform, Vector3.forward); // [add]

        RestorePlayerRuntimeState(playerTransform.gameObject, saveData); // [change]
        RestoreWorldItems(saveData); // [add]
    }

    private IEnumerator CaptureInitialGameStateAfterFrame() // [add]
    {
        yield return null;
        CaptureInitialGameStateIfNeeded();
    }

    private void CaptureInitialGameStateIfNeeded() // [add]
    {
        if (!captureInitialStateOnStart || initialGameData != null)
        {
            return;
        }

        Transform playerTransform = FindPlayerTransform();

        if (playerTransform == null)
        {
            return;
        }

        initialGameData = CreateSaveDataFromCurrentState(playerTransform);

        Debug.Log(
            $"[Save] Captured initial state: " +
            $"{initialGameData.sceneName} / " +
            $"{initialGameData.playerPosition}");
    }

    private SaveData CreateSaveDataFromCurrentState( // [add]
        Transform playerTransform)
    {
        SaveData saveData = new SaveData
        {
            sceneName = SceneManager.GetActiveScene().name,
            playerPosition = playerTransform.position,
            playerEulerAngles = playerTransform.eulerAngles,
            playerHp = 0f,
            playerStamina = 0f,
            inventorySlots = new List<InventorySlotData>(),
            equipment = new EquipmentSaveData(),
            worldItems = CaptureWorldItems(),
            sessionId = currentSessionId // [add]
        };

        CapturePlayerState(playerTransform.gameObject, saveData);
        return saveData;
    }

    private static SaveData CloneSaveData(SaveData source) // [add]
    {
        if (source == null)
        {
            return null;
        }

        string json = JsonUtility.ToJson(source);
        return JsonUtility.FromJson<SaveData>(json);
    }

    private void RestorePlayerRuntimeState( // [change]
        GameObject playerObject,
        SaveData saveData)
    {
        if (playerObject == null)
        {
            return;
        }

        Rigidbody rb = playerObject.GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.isKinematic = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        RestoreAnimatorState(playerObject); // [add]

        Collider[] colliders = playerObject.GetComponentsInChildren<Collider>();

        for (int i = 0; i < colliders.Length; i++)
        {
            colliders[i].enabled = true;
        }

        Cursor.visible = false; // [add]
        Cursor.lockState = CursorLockMode.Locked; // [add]

        PlayerDeathHandler deathHandler =
            playerObject.GetComponent<PlayerDeathHandler>(); // [add]

        if (deathHandler != null) // [add]
        {
            deathHandler.RestoreAfterLoad(); // [add]
        }

        PlayerStatus playerStatus = playerObject.GetComponent<PlayerStatus>();

        if (playerStatus != null)
        {
            playerStatus.RestoreSavedStatus( // [change]
                saveData.playerHp,
                saveData.playerStamina);
        }

        Inventory inventory = playerObject.GetComponent<Inventory>(); // [add]

        if (inventory != null)
        {
            inventory.RestoreSaveSlots(saveData.inventorySlots); // [add]
        }

        PlayerEquipmentController equipmentController =
            playerObject.GetComponent<PlayerEquipmentController>(); // [add]

        if (equipmentController == null) // [add]
        {
            equipmentController =
                playerObject.AddComponent<PlayerEquipmentController>(); // [add]
        }

        ItemCatalogManager catalog = FindFirstObjectByType<ItemCatalogManager>(); // [add]

        SetComponentEnabled<PlayerWeaponController>(playerObject, true); // [add]
        SetComponentEnabled<MeleeSweepAttack>(playerObject, true); // [add]
        SetComponentEnabled<UnarmedComboAttack>(playerObject, true); // [add]
        SetComponentEnabled<BowAttack>(playerObject, true); // [add]

        if (equipmentController != null && saveData.equipment != null)
        {
            equipmentController.RestoreEquipment( // [add]
                catalog,
                saveData.equipment.mainWeaponId,
                saveData.equipment.shieldId,
                saveData.equipment.helmetId,
                saveData.equipment.chestId,
                saveData.equipment.pantsId,
                saveData.equipment.bootsId);
        }

        RefreshInventoryViews(); // [add]

        SetComponentEnabled<PlayerController3D>(playerObject, true);
        SetComponentEnabled<PlayerWeaponController>(playerObject, true); // [add]
        SetComponentEnabled<MeleeSweepAttack>(playerObject, true);
        SetComponentEnabled<UnarmedComboAttack>(playerObject, true); // [add]
        SetComponentEnabled<BowAttack>(playerObject, true); // [add]
        SetComponentEnabled<InventoryCommandRouter>(playerObject, true);
        SetComponentEnabled<ShopCommandRouter>(playerObject, true);
        SetComponentEnabled<ItemPickupCollector>(playerObject, true);
    }

    private static void RefreshInventoryViews() // [add]
    {
        InventoryGridUI[] grids =
            FindObjectsByType<InventoryGridUI>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None); // [add]

        for (int i = 0; i < grids.Length; i++) // [add]
        {
            if (grids[i] != null) // [add]
            {
                grids[i].RefreshDisplay(); // [add]
            }
        }

        HotbarUI[] hotbars =
            FindObjectsByType<HotbarUI>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None); // [add]

        for (int i = 0; i < hotbars.Length; i++) // [add]
        {
            if (hotbars[i] != null) // [add]
            {
                hotbars[i].RefreshDisplay(); // [add]
            }
        }
    }

    private static void RestoreAnimatorState(GameObject playerObject) // [add]
    {
        if (playerObject == null) // [add]
        {
            return; // [add]
        }

        Animator animator = playerObject.GetComponentInChildren<Animator>(); // [add]

        if (animator == null) // [add]
        {
            return; // [add]
        }

        animator.enabled = true; // [add]

        AnimatorControllerParameter[] parameters = animator.parameters; // [add]

        for (int i = 0; i < parameters.Length; i++) // [add]
        {
            AnimatorControllerParameter parameter = parameters[i]; // [add]

            if (parameter.type == AnimatorControllerParameterType.Trigger) // [add]
            {
                animator.ResetTrigger(parameter.nameHash); // [add]
            }
        }

        animator.Rebind(); // [add]
        animator.Update(0f); // [add]
    }

    private bool TryLoadSaveData(out SaveData saveData)
    {
        saveData = null;

        if (!PlayerPrefs.HasKey(SaveKey))
        {
            return false;
        }

        string json = PlayerPrefs.GetString(SaveKey);

        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        saveData = JsonUtility.FromJson<SaveData>(json);
        return saveData != null &&
            !string.IsNullOrWhiteSpace(saveData.sceneName);
    }

    private static bool IsCurrentSessionSaveData(SaveData saveData) // [add]
    {
        EnsureCurrentSessionId(); // [add]

        return saveData != null &&
            !string.IsNullOrWhiteSpace(saveData.sessionId) &&
            saveData.sessionId == currentSessionId; // [add]
    }

    private static void CapturePlayerState( // [add]
        GameObject playerObject,
        SaveData saveData)
    {
        if (playerObject == null || saveData == null)
        {
            return;
        }

        PlayerStatus playerStatus = playerObject.GetComponent<PlayerStatus>();

        if (playerStatus != null)
        {
            saveData.playerHp = playerStatus.CurrentHp;
            saveData.playerStamina = playerStatus.CurrentStamina;
        }

        Inventory inventory = playerObject.GetComponent<Inventory>();

        if (inventory != null)
        {
            saveData.inventorySlots = inventory.CreateSaveSlots();
        }

        PlayerEquipmentController equipmentController =
            playerObject.GetComponent<PlayerEquipmentController>();

        if (equipmentController != null)
        {
            saveData.equipment = new EquipmentSaveData
            {
                mainWeaponId = equipmentController.EquippedMainWeaponId,
                shieldId = equipmentController.EquippedShieldId,
                helmetId = equipmentController.GetEquippedArmorId(
                    ArmorType.Helmet),
                chestId = equipmentController.GetEquippedArmorId(
                    ArmorType.Chestplate),
                pantsId = equipmentController.GetEquippedArmorId(
                    ArmorType.Leggings),
                bootsId = equipmentController.GetEquippedArmorId(
                    ArmorType.Boots)
            };
        }

        FillMissingEquipmentFromRuntime(playerObject, saveData.equipment); // [add]
    }

    private static void FillMissingEquipmentFromRuntime( // [add]
        GameObject playerObject,
        EquipmentSaveData equipment)
    {
        if (playerObject == null || equipment == null) // [add]
        {
            return; // [add]
        }

        PlayerWeaponController weaponController =
            playerObject.GetComponent<PlayerWeaponController>(); // [add]

        if (weaponController != null) // [add]
        {
            if (string.IsNullOrWhiteSpace(equipment.mainWeaponId)) // [add]
            {
                equipment.mainWeaponId =
                    GetItemId(weaponController.CurrentWeaponData); // [add]
            }

            if (string.IsNullOrWhiteSpace(equipment.shieldId)) // [add]
            {
                equipment.shieldId =
                    GetItemId(weaponController.CurrentShieldData); // [add]
            }
        }

        PlayerArmorController armorController =
            playerObject.GetComponent<PlayerArmorController>(); // [add]

        if (armorController == null) // [add]
        {
            return; // [add]
        }

        if (string.IsNullOrWhiteSpace(equipment.helmetId)) // [add]
        {
            equipment.helmetId =
                GetArmorId(armorController, ArmorType.Helmet); // [add]
        }

        if (string.IsNullOrWhiteSpace(equipment.chestId)) // [add]
        {
            equipment.chestId =
                GetArmorId(armorController, ArmorType.Chestplate); // [add]
        }

        if (string.IsNullOrWhiteSpace(equipment.pantsId)) // [add]
        {
            equipment.pantsId =
                GetArmorId(armorController, ArmorType.Leggings); // [add]
        }

        if (string.IsNullOrWhiteSpace(equipment.bootsId)) // [add]
        {
            equipment.bootsId =
                GetArmorId(armorController, ArmorType.Boots); // [add]
        }
    }

    private static string GetArmorId( // [add]
        PlayerArmorController armorController,
        ArmorType armorType)
    {
        if (armorController == null) // [add]
        {
            return string.Empty; // [add]
        }

        return GetItemId(armorController.GetEquippedArmor(armorType)); // [add]
    }

    private static string GetItemId(SO_ItemData itemData) // [add]
    {
        return itemData != null ? itemData.Id : string.Empty; // [add]
    }

    private List<WorldItemSaveData> CaptureWorldItems() // [add]
    {
        List<WorldItemSaveData> result = new List<WorldItemSaveData>();
        WorldItem[] worldItems =
            FindObjectsByType<WorldItem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        for (int i = 0; i < worldItems.Length; i++)
        {
            WorldItem worldItem = worldItems[i];

            if (worldItem == null ||
                worldItem.ItemData == null ||
                string.IsNullOrWhiteSpace(worldItem.ItemId))
            {
                continue;
            }

            Transform itemTransform = worldItem.transform;

            result.Add(new WorldItemSaveData
            {
                hierarchyPath = GetHierarchyPath(itemTransform),
                itemId = worldItem.ItemId,
                amount = worldItem.Amount,
                position = itemTransform.position,
                eulerAngles = itemTransform.eulerAngles,
                scale = itemTransform.localScale
            });
        }

        return result;
    }

    private void RestoreWorldItems(SaveData saveData) // [add]
    {
        if (saveData == null || saveData.worldItems == null)
        {
            return;
        }

        ItemCatalogManager catalog = FindFirstObjectByType<ItemCatalogManager>();
        Dictionary<string, WorldItemSaveData> savedByPath =
            new Dictionary<string, WorldItemSaveData>();

        for (int i = 0; i < saveData.worldItems.Count; i++)
        {
            WorldItemSaveData savedItem = saveData.worldItems[i];

            if (savedItem == null ||
                string.IsNullOrWhiteSpace(savedItem.hierarchyPath) ||
                string.IsNullOrWhiteSpace(savedItem.itemId))
            {
                continue;
            }

            savedByPath[savedItem.hierarchyPath] = savedItem;
        }

        WorldItem[] sceneItems =
            FindObjectsByType<WorldItem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        HashSet<string> restoredPaths = new HashSet<string>();

        for (int i = 0; i < sceneItems.Length; i++)
        {
            WorldItem sceneItem = sceneItems[i];

            if (sceneItem == null)
            {
                continue;
            }

            string path = GetHierarchyPath(sceneItem.transform);

            if (!savedByPath.TryGetValue(path, out WorldItemSaveData savedItem))
            {
                Destroy(sceneItem.gameObject);
                continue;
            }

            ApplySavedWorldItem(sceneItem, savedItem, catalog);
            restoredPaths.Add(path);
        }

        for (int i = 0; i < saveData.worldItems.Count; i++)
        {
            WorldItemSaveData savedItem = saveData.worldItems[i];

            if (savedItem == null ||
                restoredPaths.Contains(savedItem.hierarchyPath))
            {
                continue;
            }

            CreateSavedWorldItem(savedItem, catalog);
        }
    }

    private void ApplySavedWorldItem( // [add]
        WorldItem worldItem,
        WorldItemSaveData savedItem,
        ItemCatalogManager catalog)
    {
        if (worldItem == null || savedItem == null)
        {
            return;
        }

        if (catalog != null &&
            catalog.TryGetItemData(savedItem.itemId, out SO_ItemData itemData))
        {
            worldItem.SetItemData(itemData, savedItem.amount);
        }

        worldItem.transform.SetPositionAndRotation(
            savedItem.position,
            Quaternion.Euler(savedItem.eulerAngles));
        worldItem.transform.localScale = savedItem.scale;
    }

    private void CreateSavedWorldItem( // [add]
        WorldItemSaveData savedItem,
        ItemCatalogManager catalog)
    {
        if (savedItem == null ||
            catalog == null ||
            !catalog.TryGetItemData(savedItem.itemId, out SO_ItemData itemData))
        {
            return;
        }

        GameObject prefabObject = itemData.worldPrefab; // [add]

        if (prefabObject == null && worldItemPrefab != null) // [add]
        {
            prefabObject = worldItemPrefab.gameObject; // [add]
        }

        if (prefabObject == null) // [add]
        {
            Debug.LogWarning(
                $"[Save] WorldItem prefab is missing: {savedItem.itemId}"); // [add]
            return; // [add]
        }

        Transform parent = worldItemRoot != null
            ? worldItemRoot
            : FindWorldItemRoot();

        GameObject worldItemObject = Instantiate( // [change]
            prefabObject,
            savedItem.position,
            Quaternion.Euler(savedItem.eulerAngles),
            parent);

        worldItemObject.transform.localScale = savedItem.scale; // [change]

        WorldItem worldItem =
            worldItemObject.GetComponent<WorldItem>() ??
            worldItemObject.GetComponentInChildren<WorldItem>(); // [add]

        if (worldItem == null) // [add]
        {
            Debug.LogWarning(
                $"[Save] WorldItem component is missing: {savedItem.itemId}"); // [add]
            Destroy(worldItemObject); // [add]
            return; // [add]
        }

        worldItem.SetItemData(itemData, savedItem.amount);
    }

    private static Transform FindWorldItemRoot() // [add]
    {
        GameObject rootObject = GameObject.Find("WorldItemRoot");
        return rootObject != null ? rootObject.transform : null;
    }

    private static string GetHierarchyPath(Transform target) // [add]
    {
        if (target == null)
        {
            return string.Empty;
        }

        string path = $"{target.name}[{target.GetSiblingIndex()}]";
        Transform parent = target.parent;

        while (parent != null)
        {
            path =
                $"{parent.name}[{parent.GetSiblingIndex()}]/" +
                path;
            parent = parent.parent;
        }

        return path;
    }

    private static Transform FindPlayerTransform()
    {
        PlayerStatus playerStatus = FindFirstObjectByType<PlayerStatus>();

        if (playerStatus != null)
        {
            return playerStatus.transform;
        }

        GameObject playerObject = GameObject.FindWithTag("Player");
        return playerObject != null ? playerObject.transform : null;
    }

    private static void SnapPlayerViewDirection( // [add]
        Transform playerTransform,
        Vector3 worldForward)
    {
        if (playerTransform == null) // [add]
        {
            return; // [add]
        }

        worldForward.y = 0f; // [add]

        if (worldForward.sqrMagnitude < 0.0001f) // [add]
        {
            worldForward = Vector3.forward; // [add]
        }

        Quaternion rotation =
            Quaternion.LookRotation(worldForward.normalized, Vector3.up); // [add]

        Rigidbody rb = playerTransform.GetComponent<Rigidbody>(); // [add]

        if (rb != null) // [add]
        {
            rb.rotation = rotation; // [add]
        }

        PlayerController3D playerController =
            playerTransform.GetComponent<PlayerController3D>(); // [add]

        if (playerController != null) // [add]
        {
            playerController.SnapViewToWorldForward(worldForward); // [add]
            return; // [add]
        }

        playerTransform.rotation = rotation; // [add]
    }

    private static void SetComponentEnabled<T>(
        GameObject target,
        bool enabled)
        where T : Behaviour
    {
        T component = target.GetComponent<T>();

        if (component != null)
        {
            component.enabled = enabled;
        }
    }
}
