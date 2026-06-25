using UnityEngine;

public class WeatherFollowPlayer : MonoBehaviour
{
    [Tooltip("비구름이 떠 있을 기본 높이 (플레이어 머리 위로 얼마나 띄울지)")]
    public float heightOffset = 15f;

    private Transform playerTransform;

    private void Start()
    {
        // 씬에서 Player 태그를 가진 오브젝트를 찾아서 타겟으로 설정합니다.
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            playerTransform = player.transform;
        }
        else
        {
            Debug.LogWarning("[WeatherFollowPlayer] 씬에서 'Player' 태그를 가진 오브젝트를 찾을 수 없습니다.");
        }
    }

    private void LateUpdate()
    {
        if (playerTransform != null)
        {
            // 플레이어의 X, Z 좌표를 따라가되, 높이(Y)는 고정된 오프셋을 유지합니다.
            Vector3 targetPosition = new Vector3(
                playerTransform.position.x, 
                playerTransform.position.y + heightOffset, 
                playerTransform.position.z
            );
            
            transform.position = targetPosition;
            
            // 구름이 돌아가면 어색하므로 회전은 항상 0으로 고정합니다.
            transform.rotation = Quaternion.identity; 
        }
    }
}
