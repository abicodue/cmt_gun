using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
public class SceneTransitionManager : MonoBehaviour
{
    private const string DungeonSpawnPointName = "DungeonSpawnPoint"; // [add]

    public static SceneTransitionManager Instance { get; private set; }
    [Header("로딩 UI")]
    [Tooltip("씬 전환 중에 띄울 로딩 UI 화면")]
    public GameObject loadingScreenUI;

    [Header("페이드 설정")]
    [Tooltip("스르륵 어두워지고 밝아지는 속도")]
    public float fadeDuration = 0.5f;

    private CanvasGroup canvasGroup;
    private bool isLoading = false; // [add]
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
        if (loadingScreenUI != null)
        {
            // 부드러운 투명도 조절을 위해 CanvasGroup 자동 추가
            if (loadingScreenUI.transform.parent == null) // [add]
            {
                DontDestroyOnLoad(loadingScreenUI); // [add]
            }

            canvasGroup = loadingScreenUI.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = loadingScreenUI.AddComponent<CanvasGroup>();
            }

            canvasGroup.alpha = 0f;
            loadingScreenUI.SetActive(false);
        }
    }
    public void LoadScene(string sceneName)
    {
        if (isLoading) // [add]
        {
            return; // [add]
        }

        isLoading = true; // [add]
        PrepareSpawnPointForSceneLoad(); // [change]
        StartCoroutine(LoadSceneCoroutine(sceneName));
    }

    public void LoadScene(string sceneName, string spawnPointId) // [add]
    {
        if (isLoading) // [add]
        {
            return; // [add]
        }

        isLoading = true; // [add]
        ScenePlayerSpawnManager.SetNextSpawnPointId(spawnPointId);
        StartCoroutine(LoadSceneCoroutine(sceneName));
    }

    private IEnumerator LoadSceneCoroutine(string sceneName)
    {
        if (loadingScreenUI != null)
        {
            loadingScreenUI.SetActive(true);

            // 1. 페이드 아웃 (화면이 스르륵 어두워짐)
            float timer = 0f;
            while (timer < fadeDuration)
            {
                timer += Time.deltaTime;
                canvasGroup.alpha = Mathf.Lerp(0f, 1f, timer / fadeDuration);
                yield return null;
            }
            canvasGroup.alpha = 1f;
        }
        // 2. 백그라운드 비동기 씬 로딩 시작
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
        asyncLoad.allowSceneActivation = false;
        // [버그 수정 핵심] 무한 1초 대기 늪에 빠지지 않게 막아주는 안전장치
        bool isReadyToActivate = false;
        while (!asyncLoad.isDone)
        {
            if (asyncLoad.progress >= 0.9f && !isReadyToActivate)
            {
                isReadyToActivate = true; // 자물쇠를 걸어서 다시는 반복 못하게 막음!

                // 가짜 로딩 대기 연출 (로딩 아이콘이 돌아가게 둡니다)
                yield return new WaitForSeconds(1.0f);
                asyncLoad.allowSceneActivation = true; // 씬 전환 승인!
            }
            yield return null;
        }
        // 3. 페이드 인 (로딩이 완벽하게 끝나고 씬이 넘어가면 화면이 스르륵 밝아짐)
        // [add] 씬 로드 직후 플레이어와 카메라가 자리잡을 시간을 조금 둔다.
        for (int i = 0; i < 5; i++)
        {
            yield return new WaitForEndOfFrame();
        }

        // [새로 추가] 씬 이름에 맞춰 자동으로 BGM 크로스페이드 전환
        if (SoundManager.Instance != null)
        {
            string lowerSceneName = sceneName.ToLower();
            if (lowerSceneName.Contains("main"))
            {
                SoundManager.Instance.PlayBGM("BGM/MainBGM");
            }
            else if (lowerSceneName.Contains("dungeon"))
            {
                SoundManager.Instance.PlayBGM("BGM/DungeonBGM");
            }
            else if (lowerSceneName.Contains("intro"))
            {
                // 인트로 씬의 BGM은 딜레이를 1초로 짧게 줍니다.
                SoundManager.Instance.PlayBGM("BGM/IntroBGM", fadeDuration: 2.0f, delay: 1.0f);
            }
        }

        if (loadingScreenUI != null)
        {
            float timer = 0f;
            while (timer < fadeDuration)
            {
                timer += Time.deltaTime;
                canvasGroup.alpha = Mathf.Lerp(1f, 0f, timer / fadeDuration);
                yield return null;
            }
            canvasGroup.alpha = 0f;
            loadingScreenUI.SetActive(false);
        }

        isLoading = false; // [add]
    }

    private void PrepareSpawnPointForSceneLoad() // [change]
    {
        PlayerSpawnPoint spawnPoint = FindNearestDungeonSpawnPoint(); // [add]

        if (spawnPoint != null) // [add]
        {
            ScenePlayerSpawnManager.SetNextSpawnPointId(
                GetSpawnPointRequestId(spawnPoint)); // [add]
            return; // [add]
        }

        ScenePlayerSpawnManager.ClearNextSpawnPointId(); // [add]
    }

    private PlayerSpawnPoint FindNearestDungeonSpawnPoint() // [add]
    {
        PlayerSpawnPoint[] spawnPoints =
            FindObjectsByType<PlayerSpawnPoint>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None); // [add]

        Transform playerTransform = FindPlayerTransform(); // [add]
        PlayerSpawnPoint nearestSpawnPoint = null; // [add]
        float nearestDistanceSqr = float.MaxValue; // [add]

        for (int i = 0; i < spawnPoints.Length; i++) // [add]
        {
            PlayerSpawnPoint spawnPoint = spawnPoints[i]; // [add]

            if (spawnPoint == null ||
                spawnPoint.gameObject.name != DungeonSpawnPointName) // [add]
            {
                continue; // [add]
            }

            if (playerTransform == null) // [add]
            {
                return spawnPoint; // [add]
            }

            float distanceSqr =
                (spawnPoint.transform.position -
                playerTransform.position).sqrMagnitude; // [add]

            if (distanceSqr < nearestDistanceSqr) // [add]
            {
                nearestDistanceSqr = distanceSqr; // [add]
                nearestSpawnPoint = spawnPoint; // [add]
            }
        }

        return nearestSpawnPoint; // [add]
    }

    private string GetSpawnPointRequestId(PlayerSpawnPoint spawnPoint) // [add]
    {
        if (spawnPoint == null) // [add]
        {
            return string.Empty; // [add]
        }

        if (!string.IsNullOrWhiteSpace(spawnPoint.SpawnPointId) &&
            spawnPoint.SpawnPointId != "Default") // [add]
        {
            return spawnPoint.SpawnPointId; // [add]
        }

        return spawnPoint.gameObject.name; // [add]
    }

    private Transform FindPlayerTransform() // [add]
    {
        PlayerStatus playerStatus = FindFirstObjectByType<PlayerStatus>(); // [add]

        if (playerStatus != null) // [add]
        {
            return playerStatus.transform; // [add]
        }

        GameObject playerObject = GameObject.FindWithTag("Player"); // [add]
        return playerObject != null ? playerObject.transform : null; // [add]
    }

}
