using UnityEngine;
using UnityEngine.Events;

public class InteractionRange : MonoBehaviour
{
    [Tooltip("플레이어가 범위를 벗어날 때 호출되는 이벤트입니다.")]
    public UnityEvent OnPlayerLeave;

    private void OnTriggerExit(Collider other)
    {
        // 씬 이동 트리거나 무기 충돌체가 아니라 '플레이어'가 나갔는지 확인
        if (other.CompareTag("Player"))
        {
            OnPlayerLeave?.Invoke();
        }
    }
}
