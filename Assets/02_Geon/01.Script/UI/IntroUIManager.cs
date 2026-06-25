using UnityEngine;

public class IntroUIManager : MonoBehaviour
{
    [Header("Scene Settings")]
    [Tooltip("새 게임 시작 시 넘어갈 메인 씬의 이름입니다.")]
    [SerializeField] private string mainSceneName = "01_cmt_Main";

    /// <summary>
    /// [새 게임 불러오기] 버튼에 연결할 함수입니다.
    /// 클릭 시 씬 트랜지션 매니저를 통해 메인 씬으로 넘어갑니다.
    /// </summary>
    public void OnNewGameClicked()
    {
        Debug.Log("[IntroUIManager] 새 게임 시작! 메인 씬으로 이동합니다.");

        // SceneTransitionManager가 05_Singleton 폴더에 존재하므로 호출합니다.
        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadScene(mainSceneName);
        }
        else
        {
            Debug.LogWarning("[IntroUIManager] SceneTransitionManager를 찾을 수 없습니다. 다이렉트로 씬을 로드합니다.");
            UnityEngine.SceneManagement.SceneManager.LoadScene(mainSceneName);
        }
    }

    private static bool pendingLoadSave = false;

    /// <summary>
    /// [저장된 게임 불러오기] 버튼에 연결할 함수입니다.
    /// </summary>
    public void OnLoadGameClicked()
    {
        // 1. 세이브 데이터가 있는지 직접 PlayerPrefs로 확인
        if (PlayerPrefs.HasKey("cmt_gun_save_data"))
        {
            Debug.Log("[IntroUIManager] 세이브 확인! 메인 씬 진입 후 데이터를 불러옵니다.");
            pendingLoadSave = true;

            // 2. 씬이 로드되었을 때 세이브를 불러오도록 이벤트 임시 등록
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoadedForSave;

            // 3. 일단 메인 씬으로 이동
            if (SceneTransitionManager.Instance != null)
            {
                SceneTransitionManager.Instance.LoadScene(mainSceneName);
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(mainSceneName);
            }
        }
        else
        {
            Debug.Log("[IntroUIManager] 저장된 세이브 파일이 없습니다!");
        }
    }

    /// <summary>
    /// 씬이 로드된 직후 한 번 실행되며 진짜 세이브 매니저를 통해 데이터를 불러옵니다.
    /// </summary>
    private static void OnSceneLoadedForSave(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        if (pendingLoadSave)
        {
            pendingLoadSave = false;
            // 한 번 실행 후 이벤트 해제
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoadedForSave;

            // 메인 씬에 배치된 진짜 세이브 매니저를 찾아서 로드 실행
            if (GameSaveManager.Instance != null)
            {
                GameSaveManager.Instance.LoadLastSave();
            }
        }
    }

    private void Start()
    {
        // 씬 시작 시 인트로 BGM 재생 (SoundManager가 생성된 직후에 안전하게 재생)
        if (SoundManager.Instance != null)
        {
            // 인트로 씬은 노래가 너무 늦게 나오면 어색하므로 딜레이를 1초로 줍니다.
            SoundManager.Instance.PlayBGM("BGM/IntroBGM", fadeDuration: 2.0f, delay: 1.0f);
        }
    }

    /// <summary>
    /// [소리 조절] 슬라이더에 연결할 함수입니다.
    /// 슬라이더의 OnValueChanged 이벤트에서 Dynamic float 매개변수로 연결해야 합니다.
    /// </summary>
    /// <param name="volume">슬라이더의 현재 값</param>
    public void OnVolumeSliderChanged(float volume)
    {
        // 새로 만든 사운드 매니저의 마스터 볼륨과 즉시 연동!
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.SetMasterVolume(volume);
        }
    }

    /// <summary>
    /// [게임 종료] 버튼에 연결할 함수입니다.
    /// 에디터에서는 플레이 모드를 중지하고, 빌드된 게임에서는 게임을 종료합니다.
    /// </summary>
    public void OnExitGameClicked()
    {
        Debug.Log("[IntroUIManager] 게임을 종료합니다.");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
