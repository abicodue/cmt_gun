using System;
using UnityEngine;
using Microlight.MicroBar;

public class FloatingHpUI : MonoBehaviour, IEnemyHpUI
{
    [Header("UI Components")]
    public MicroBar microBar;
    
    [Header("Positioning")]
    public Vector3 offset = new Vector3(0, 2f, 0);

    [Header("Visibility Settings")]
    [Tooltip("피격 후 체력바가 화면에 유지되는 시간 (초)")]
    public float hideDelay = 5f;
    private float showTimer = 0f;

    private Transform targetTransform;
    private Action<FloatingHpUI> onReleaseCallback;
    private Camera mainCamera;

    private void Awake()
    {
        mainCamera = Camera.main;
        if (microBar == null)
        {
            microBar = GetComponent<MicroBar>();
        }
    }

    /// <summary>
    /// 매니저(Pool)에서 이 UI를 꺼낼 때 호출합니다.
    /// </summary>
    public void SetupPoolCallback(Action<FloatingHpUI> releaseAction)
    {
        this.onReleaseCallback = releaseAction;
    }

    public void Initialize(Transform target, float maxHp)
    {
        this.targetTransform = target;
        this.showTimer = 0f; // 처음 생성될 때는 보이지 않게 설정
        
        // MicroBar 에셋 초기화
        if (microBar != null)
        {
            microBar.Initialize(maxHp);
        }
    }

    public void UpdateHp(float currentHp)
    {
        if (microBar != null)
        {
            microBar.UpdateBar(currentHp);
        }
        
        // 피격 시 타이머를 리셋하여 체력바를 다시 보여줌
        showTimer = hideDelay;
    }

    public void RemoveBar()
    {
        targetTransform = null;
        
        // 풀에 스스로를 반납
        if (onReleaseCallback != null)
        {
            onReleaseCallback.Invoke(this);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void KeepVisible()
    {
        // 피격 딜레이 시간을 계속 초기화하여 화면에 유지시킴
        showTimer = hideDelay;
    }

    private void LateUpdate()
    {
        if (targetTransform == null || mainCamera == null)
            return;

        if (showTimer > 0f)
        {
            showTimer -= Time.deltaTime;
        }

        // 1. 타겟의 3D 월드 좌표를 2D 스크린 좌표로 변환
        Vector3 screenPos = mainCamera.WorldToScreenPoint(targetTransform.position + offset);

        // [버그 수정/최적화] 카메라 등 뒤에 있거나 설정된 최대 렌더링 거리를 벗어났거나, 피격 타이머가 끝났다면 숨김 처리
        float maxDist = EnemyHpUIManager.Instance != null ? EnemyHpUIManager.Instance.maxVisibleDistance : 30f;
        
        if (screenPos.z < 0 || screenPos.z > maxDist || showTimer <= 0f)
        {
            // 화면 밖으로 멀리 던져버려 렌더링 연산을 완전히 제외시킵니다.
            transform.position = new Vector3(-9999, -9999, 0);
        }
        else
        {
            // 3. 정상적으로 화면 앞쪽에 있다면 해당 위치로 UI 이동
            transform.position = screenPos;
        }
    }
}
