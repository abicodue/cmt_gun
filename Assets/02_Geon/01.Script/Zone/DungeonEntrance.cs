using UnityEngine;

/// <summary>
/// 목초지 등 필드에 배치되는 던전 입구용 상호작용 오브젝트.
/// 플레이어가 E키를 누르면 SceneTransitionManager를 통해 대상 씬으로 이동합니다.
/// </summary>
public class DungeonEntrance : MonoBehaviour, IInteractable
{
    [Header("이동할 씬 설정")]
    [Tooltip("이 입구를 탔을 때 로딩할 씬의 정확한 이름 (예: Geon_Dungeon)")]
    public string targetSceneName = "Geon_Dungeon";

    [Header("선택 옵션")]
    [Tooltip("체크하면 아직 오픈되지 않은 던전 입구로 작동하지 않습니다.")]
    public bool isLocked = false;

    [Header("사운드 설정 (Drag & Drop)")]
    [Tooltip("상호작용 시 재생할 입장 효과음 (Basic RPG Sounds 등)")]
    public AudioClip entranceSound;

    [Tooltip("사운드 재생 최대 길이 (초). 이 시간이 지나면 소리가 강제로 멈춥니다. (0이면 끝까지 재생)")]
    public float maxSoundDuration = 2.0f;

    // 상호작용이 가능한 대상인지 판별 (IInteractable 필수 구현)
    public bool CanInteract(GameObject actor)
    {
        // 1. 입구가 잠겨있다면 상호작용 불가
        if (isLocked)
        {
            return false;
        }

        // 2. 플레이어(actor)가 존재해야 함
        if (actor == null)
        {
            return false;
        }

        return true;
    }

    // 플레이어가 E키를 눌렀을 때 실행되는 실제 로직 (IInteractable 필수 구현)
    public void Interact(GameObject actor)
    {
        if (!CanInteract(actor))
        {
            return;
        }

        // [수정] 입장 사운드 재생 (AudioClip, 길이 제한 적용)
        if (entranceSound != null && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFXLimited(entranceSound, maxSoundDuration, volumeMultiplier: 1.0f);
        }

        // 씬 매니저가 씬에 배치되어 있는지 확인 후 이동 명령
        if (SceneTransitionManager.Instance != null)
        {
            Debug.Log($"[DungeonEntrance] '{targetSceneName}' 씬으로 이동을 시작합니다...");
            SceneTransitionManager.Instance.LoadScene(targetSceneName);
        }
        else
        {
            Debug.LogError("[DungeonEntrance] 씬에 SceneTransitionManager가 없습니다! 캔버스와 매니저를 배치해주세요.");
        }
    }

    // 화면(크로스헤어)에 띄워줄 상호작용 안내 텍스트 (IInteractable 필수 구현)
    public string GetInteractPrompt()
    {
        if (isLocked)
        {
            return "굳게 잠긴 입구";
        }

        return "던전으로 입장 (E)";
    }
}
