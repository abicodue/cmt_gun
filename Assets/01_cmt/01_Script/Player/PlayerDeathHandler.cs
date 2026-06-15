using UnityEngine;

public class PlayerDeathHandler : MonoBehaviour
{
    [SerializeField] private PlayerStatus playerStatus;
    [SerializeField] private GameObject ui;
    [SerializeField] private Animator animator;
    [SerializeField] private string dieTriggerName = "Die";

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

        Debug.Log($"<color=red>{gameObject.name}</color> has died");
    }
}
