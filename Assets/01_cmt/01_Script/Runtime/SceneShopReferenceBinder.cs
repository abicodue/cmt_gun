using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneShopReferenceBinder : MonoBehaviour
{
    private static SceneShopReferenceBinder instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap() // [add]
    {
        if (instance != null)
        {
            return;
        }

        GameObject binderObject = new GameObject("SceneShopReferenceBinder");
        instance = binderObject.AddComponent<SceneShopReferenceBinder>();
        DontDestroyOnLoad(binderObject);
    }

    private void Awake() // [add]
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable() // [add]
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
        StartCoroutine(BindAfterSceneSettled());
    }

    private void OnDisable() // [add]
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) // [add]
    {
        StartCoroutine(BindAfterSceneSettled());
    }

    private IEnumerator BindAfterSceneSettled() // [add]
    {
        yield return null;
        BindCurrentSceneShopReferences();
    }

    private void BindCurrentSceneShopReferences() // [add]
    {
        ShopCommandRouter shopCommandRouter =
            FindFirstObjectByType<ShopCommandRouter>(
                FindObjectsInactive.Include);

        Inventory inventory =
            FindFirstObjectByType<Inventory>(
                FindObjectsInactive.Include);

        ItemCatalogManager itemCatalogManager =
            FindFirstObjectByType<ItemCatalogManager>(
                FindObjectsInactive.Include);

        ShopGridUI shopGridUI =
            FindFirstObjectByType<ShopGridUI>(
                FindObjectsInactive.Include);

        GameObject shopUIPanel =
            shopGridUI != null ? shopGridUI.gameObject : null;

        if (shopCommandRouter != null)
        {
            SetField(shopCommandRouter, "inputReader",
                shopCommandRouter.GetComponent<PlayerInputReader>());

            SetField(shopCommandRouter, "shopUIPanel", shopUIPanel);
            SetField(shopCommandRouter, "shopGridUI", shopGridUI);

            SetField(shopCommandRouter, "playerController",
                shopCommandRouter.GetComponent<PlayerController3D>());

            SetField(shopCommandRouter, "playerWeaponController",
                shopCommandRouter.GetComponent<PlayerWeaponController>());

            SetField(shopCommandRouter, "interactionDetector",
                shopCommandRouter.GetComponent<PlayerInteractionDetector>());
        }

        if (shopGridUI != null)
        {
            SetField(shopGridUI, "playerInventory", inventory);
            SetField(shopGridUI, "itemCatalogManager", itemCatalogManager);
        }

        Shop[] shops =
            FindObjectsByType<Shop>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

        for (int i = 0; i < shops.Length; i++)
        {
            SetField(shops[i], "playerInventory", inventory);
        }
    }

    private static void SetField<TValue>(object target, string fieldName, TValue value) // [add]
    {
        if (target == null)
        {
            return;
        }

        FieldInfo fieldInfo = target.GetType().GetField(
            fieldName,
            BindingFlags.Instance |
            BindingFlags.Public |
            BindingFlags.NonPublic);

        if (fieldInfo == null)
        {
            return;
        }

        fieldInfo.SetValue(target, value);
    }
}
