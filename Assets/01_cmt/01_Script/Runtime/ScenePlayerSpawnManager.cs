using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ScenePlayerSpawnManager : MonoBehaviour
{
    private static ScenePlayerSpawnManager instance;
    private static string nextSpawnPointId;
    private static bool hasPendingSpawnPoint; // [add]
    private static bool suppressNextSpawn;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState() // [add]
    {
        instance = null; // [add]
        nextSpawnPointId = string.Empty; // [add]
        hasPendingSpawnPoint = false; // [add]
        suppressNextSpawn = false; // [add]
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap() // [add]
    {
        EnsureInstance();
    }

    public static void SetNextSpawnPointId(string spawnPointId) // [add]
    {
        nextSpawnPointId = spawnPointId;
        hasPendingSpawnPoint = true; // [add]
        EnsureInstance();
    }

    public static void ClearNextSpawnPointId() // [add]
    {
        nextSpawnPointId = string.Empty;
        hasPendingSpawnPoint = false; // [add]
        EnsureInstance();
    }

    public static void SuppressNextSpawn() // [add]
    {
        suppressNextSpawn = true;
        EnsureInstance();
    }

    private static void EnsureInstance() // [add]
    {
        if (instance != null)
        {
            return;
        }

        PersistentRoot persistentRoot = PersistentRoot.Instance; // [change]

        if (persistentRoot == null) // [add]
        {
            persistentRoot = FindFirstObjectByType<PersistentRoot>(); // [add]
        }

        if (persistentRoot == null) // [add]
        {
            return; // [add]
        }

        instance = persistentRoot.GetComponent<ScenePlayerSpawnManager>(); // [change]

        if (instance == null) // [add]
        {
            instance =
                persistentRoot.gameObject.AddComponent<ScenePlayerSpawnManager>(); // [add]
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) // [add]
    {
        if (suppressNextSpawn)
        {
            suppressNextSpawn = false;
            nextSpawnPointId = string.Empty;
            hasPendingSpawnPoint = false; // [add]
            return;
        }

        if (!hasPendingSpawnPoint) // [add]
        {
            return; // [add]
        }

        StartCoroutine(MovePlayerAfterFrame(scene.name));
    }

    private IEnumerator MovePlayerAfterFrame(string sceneName) // [add]
    {
        yield return null;

        PlayerSpawnPoint spawnPoint = FindSpawnPoint();

        if (spawnPoint == null)
        {
            nextSpawnPointId = string.Empty; // [add]
            hasPendingSpawnPoint = false; // [add]
            yield break;
        }

        Transform playerTransform = FindPlayerTransform();

        if (playerTransform == null)
        {
            Debug.LogWarning(
                $"[SceneSpawn] Player was not found in {sceneName}.");
            nextSpawnPointId = string.Empty; // [add]
            hasPendingSpawnPoint = false; // [add]
            yield break;
        }

        spawnPoint.MovePlayerHere(playerTransform);

        Debug.Log(
            $"[SceneSpawn] Player moved to " +
            $"{spawnPoint.name} in {sceneName}.");

        nextSpawnPointId = string.Empty;
        hasPendingSpawnPoint = false; // [add]
    }

    private static PlayerSpawnPoint FindSpawnPoint() // [add]
    {
        PlayerSpawnPoint[] spawnPoints =
            FindObjectsByType<PlayerSpawnPoint>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);

        if (spawnPoints == null || spawnPoints.Length <= 0)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(nextSpawnPointId))
        {
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                if (spawnPoints[i].SpawnPointId == nextSpawnPointId ||
                    spawnPoints[i].gameObject.name == nextSpawnPointId) // [change]
                {
                    return spawnPoints[i];
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(nextSpawnPointId)) // [add]
        {
            Debug.LogWarning(
                $"[SceneSpawn] Spawn point was not found: " +
                $"{nextSpawnPointId}"); // [change]
        }

        for (int i = 0; i < spawnPoints.Length; i++) // [add]
        {
            if (spawnPoints[i] != null && spawnPoints[i].IsDefault) // [add]
            {
                return spawnPoints[i]; // [add]
            }
        }

        if (spawnPoints[0] != null) // [add]
        {
            return spawnPoints[0]; // [add]
        }

        return null; // [change]
    }

    private static Transform FindPlayerTransform() // [add]
    {
        PlayerStatus playerStatus = FindFirstObjectByType<PlayerStatus>();

        if (playerStatus != null)
        {
            return playerStatus.transform;
        }

        GameObject playerObject = GameObject.FindWithTag("Player");
        return playerObject != null ? playerObject.transform : null;
    }
}
