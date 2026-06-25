using UnityEngine;

public class PlayerSpawnPoint : MonoBehaviour
{
    [Header("Spawn Point")]
    [SerializeField] private string spawnPointId = "Default"; // [add]
    [SerializeField] private bool isDefault = true; // [add]

    public string SpawnPointId => spawnPointId;
    public bool IsDefault => isDefault;

    public void MovePlayerHere(Transform playerTransform) // [add]
    {
        if (playerTransform == null)
        {
            return;
        }

        Rigidbody rb = playerTransform.GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = transform.position;
            rb.rotation = transform.rotation;
        }

        playerTransform.SetPositionAndRotation(
            transform.position,
            transform.rotation);

        PlayerController3D playerController =
            playerTransform.GetComponent<PlayerController3D>(); // [add]

        if (playerController != null) // [add]
        {
            playerController.SnapViewToWorldForward(transform.forward); // [add]
        }

        Physics.SyncTransforms();
    }
}
