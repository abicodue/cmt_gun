using UnityEngine;

/// <summary>
/// E키를 누를 필요 없이, 플레이어가 몸을 부딪히기만 하면(트리거 영역에 들어가면)
/// 즉시 씬 전환을 발동시키는 투명 포탈 스크립트입니다.
/// </summary>
public class DungeonExitTrigger : MonoBehaviour
{
    [Header("이동할 씬 설정")]
    [Tooltip("이 영역에 닿았을 때 로딩할 씬의 정확한 이름 (예: Geon_Develop)")]
    public string targetSceneName = "Geon_Develop";

    [Header("사운드 설정 (Drag & Drop)")]
    [Tooltip("상호작용 시 재생할 효과음 (Basic RPG Sounds 등)")]
    public AudioClip exitSound;

    [Tooltip("사운드 재생 최대 길이 (초). 이 시간이 지나면 소리가 강제로 멈춥니다. (0이면 끝까지 재생)")]
    public float maxSoundDuration = 2.0f;

    private void OnTriggerEnter(Collider other)
    {
        // 닿은 대상이 플레이어인지 확인 (태그가 Player로 설정되어 있어야 함)
        if (other.CompareTag("Player"))
        {
            // [수정] 포탈 이동 사운드 재생 (AudioClip, 길이 제한 적용)
            if (exitSound != null && SoundManager.Instance != null)
            {
                SoundManager.Instance.PlaySFXLimited(exitSound, maxSoundDuration, volumeMultiplier: 1.0f);
            }

            if (SceneTransitionManager.Instance != null)
            {
                Debug.Log($"[DungeonExitTrigger] 플레이어가 투명 포탈에 닿았습니다! '{targetSceneName}' 씬으로 이동합니다.");
                SceneTransitionManager.Instance.LoadScene(targetSceneName);
            }
            else
            {
                Debug.LogError("[DungeonExitTrigger] 씬에 SceneTransitionManager가 없습니다!");
            }
        }
    }
}
