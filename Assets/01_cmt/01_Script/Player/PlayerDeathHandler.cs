using System.Collections;
using UnityEngine;

public class PlayerDeathHandler : MonoBehaviour
{
    [SerializeField] private PlayerStatus playerStatus;
    [SerializeField] private GameObject ui;
    [SerializeField] private Animator animator;
    [SerializeField] private string dieTriggerName = "Die";
    [SerializeField] private bool loadLastSaveOnDeath = true; // [add]
    [SerializeField] private float loadLastSaveDelay = 1.5f; // [add]

    private int dieTriggerHash;

    private void Awake()
    {
        if (playerStatus == null)
        {
            playerStatus = GetComponent<PlayerStatus>();
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        dieTriggerHash = Animator.StringToHash(dieTriggerName);
    }

    private void OnEnable()
    {
        if (playerStatus != null)
        {
            playerStatus.OnDied += HandleDied;
        }
    }

    private void OnDisable()
    {
        if (playerStatus != null)
        {
            playerStatus.OnDied -= HandleDied;
        }
    }

    private void HandleDied()
    {
        if (animator != null)
        {
            animator.SetTrigger(dieTriggerHash);
        }

        PlayerController3D controller = GetComponent<PlayerController3D>();
        if (controller != null)
        {
            controller.enabled = false;
        }

        MeleeSweepAttack meleeSweepAttack = GetComponent<MeleeSweepAttack>();
        if (meleeSweepAttack != null)
        {
            meleeSweepAttack.enabled = false;
        }

        UnarmedComboAttack unarmedComboAttack =
            GetComponent<UnarmedComboAttack>(); // [add]

        if (unarmedComboAttack != null) // [add]
        {
            unarmedComboAttack.enabled = false; // [add]
        }

        InventoryCommandRouter inventoryCommand = GetComponent<InventoryCommandRouter>();
        if (inventoryCommand != null)
        {
            inventoryCommand.enabled = false;
        }

        ShopCommandRouter shopCommand = GetComponent<ShopCommandRouter>();
        if (shopCommand != null)
        {
            shopCommand.enabled = false;
        }

        ItemPickupCollector itemPickup = GetComponent<ItemPickupCollector>();
        if (itemPickup != null)
        {
            itemPickup.enabled = false;
        }

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        Collider[] colliders = GetComponentsInChildren<Collider>();
        foreach (Collider collider in colliders)
        {
            collider.enabled = false;
        }

        if (ui != null)
        {
            ui.SetActive(false);
        }

        if (loadLastSaveOnDeath)
        {
            StartCoroutine(LoadLastSaveAfterDelay()); // [add]
        }

        Debug.Log($"<color=red>{gameObject.name}</color> has died");
    }

    public void RestoreAfterLoad() // [add]
    {
        if (ui != null) // [add]
        {
            ui.SetActive(true); // [add]
        }
    }

    private IEnumerator LoadLastSaveAfterDelay()
    {
        yield return new WaitForSecondsRealtime(loadLastSaveDelay); // [change]

        GameSaveManager saveManager = GameSaveManager.Instance;

        if (saveManager == null)
        {
            saveManager = GameSaveManager.GetOrCreateInstance(); // [change]
        }

        if (saveManager == null || !saveManager.LoadLastSaveOrInitialState()) // [change]
        {
            Debug.LogWarning(
                "[Death] Failed to load last save or initial state."); // [change]
        }
    }
}
