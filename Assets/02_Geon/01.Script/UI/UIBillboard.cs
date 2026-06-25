using UnityEngine;

/// <summary>
/// 월드 스페이스 UI(말풍선 등)가 항상 메인 카메라를 바라보도록(빌보드 효과) 만들어주는 스크립트입니다.
/// </summary>
public class UIBillboard : MonoBehaviour
{
    private Camera mainCamera;

    private void Start()
    {
        // 최적화를 위해 시작 시점에 메인 카메라를 캐싱해 둡니다.
        mainCamera = Camera.main;
    }

    private void LateUpdate()
    {
        // 카메라가 파괴되었거나 아직 없다면 무시합니다.
        if (mainCamera == null) return;

        // 캔버스의 앞면이 항상 카메라를 정면으로 바라보도록 회전값을 고정시킵니다.
        // (UI는 기본적으로 반대 방향을 바라보기 때문에 카메라의 방향과 똑같이 맞춰주는 것이 정석입니다.)
        transform.rotation = mainCamera.transform.rotation;
    }
}
