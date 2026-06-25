using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

[Serializable]
public class MonsterSpawnData
{
    [Tooltip("몬스터가 스폰될 위치(빈 오브젝트)")]
    public Transform spawnPoint;
    
    [Tooltip("이 위치에 소환할 몬스터 프리팹 (근거리 or 원거리)")]
    public AssetReferenceGameObject monsterPrefab;
}

/// <summary>
/// 던전의 문과 상호작용(E) 시 문이 즉시 사라지고, 지정된 시간 후 Addressables를 이용해 방 안의 몬스터를 스폰합니다.
/// </summary>
public class DungeonDoor : MonoBehaviour, IInteractable
{
    [Header("스폰 설정 (Addressables)")]
    [Tooltip("각 위치마다 소환할 몬스터(근거리/원거리)를 개별적으로 지정할 수 있는 리스트입니다.")]
    public List<MonsterSpawnData> spawnDataList = new List<MonsterSpawnData>();

    [Tooltip("문이 열리고 몬스터가 스폰될 때까지의 대기 시간(초)")]
    public float spawnDelay = 2.0f;

    [Header("선택 옵션")]
    [Tooltip("체크하면 잠긴 문이 되어 열리지 않습니다.")]
    public bool isLocked = false;

    [Header("사운드 설정 (Drag & Drop)")]
    [Tooltip("상호작용(문 열림) 시 재생할 효과음 (Basic RPG Sounds 등)")]
    public AudioClip openSound;

    [Tooltip("사운드 재생 최대 길이 (초). 이 시간이 지나면 소리가 강제로 멈춥니다. (0이면 끝까지 재생)")]
    public float maxSoundDuration = 2.0f;

    // 1번 요청: 스켈레톤 재생성이 안 되도록 하는 완벽한 방어 플래그
    private bool isOpened = false;

    public bool CanInteract(GameObject actor)
    {
        // 문이 이미 열렸거나 잠겨있으면 아예 조준조차 안 됨 (재생성 1차 방어)
        return !isOpened && !isLocked;
    }

    public void Interact(GameObject actor)
    {
        // 만약의 경우를 대비한 재생성 2차 방어코드
        if (isOpened || isLocked) return;
        
        isOpened = true; // 스위치를 내림으로써 두 번 다시 이 코드가 실행되지 않도록 영구 차단

        // [수정] 문 열림 사운드 재생 (AudioClip, 길이 제한 적용)
        if (openSound != null && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFXAtPointLimited(openSound, transform.position, maxSoundDuration, volumeMultiplier: 1.0f);
        }

        // 1. 코루틴이 멈추지 않도록 문짝의 그림(Mesh)과 충돌체(Collider)만 즉시 꺼줍니다.
        HideDoor();

        // 2. 2초 뒤에 몬스터를 스폰하는 코루틴 시작
        StartCoroutine(SpawnEnemiesCoroutine());
    }

    public string GetInteractPrompt()
    {
        if (isLocked)
        {
            return "잠긴 문";
        }
        return "문 열기 (E)";
    }

    /// <summary>
    /// 문을 완전히 SetActive(false)하면 2초 대기 코루틴도 죽어버리므로, 시각/물리적으로만 투명하게 만듭니다.
    /// </summary>
    private void HideDoor()
    {
        // 모든 그림(렌더러) 끄기 (눈에서 즉시 사라짐)
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        foreach (var r in renderers) r.enabled = false;

        // 모든 물리 벽(콜라이더) 끄기 (플레이어가 즉시 통과 가능)
        Collider[] colliders = GetComponentsInChildren<Collider>();
        foreach (var c in colliders) c.enabled = false;
    }

    /// <summary>
    /// 지정된 시간(2초)을 기다린 후 스폰 로직을 실행하는 코루틴
    /// </summary>
    private IEnumerator SpawnEnemiesCoroutine()
    {
        // 2번 요청: 지정된 시간(기본 2초)만큼 정확히 대기
        yield return new WaitForSeconds(spawnDelay);

        // 스폰 데이터가 존재하는지 확인
        if (spawnDataList != null && spawnDataList.Count > 0)
        {
            foreach (var data in spawnDataList)
            {
                if (data.spawnPoint == null) continue;
                if (data.monsterPrefab == null || !data.monsterPrefab.RuntimeKeyIsValid()) continue;

                // Addressable 비동기 인스턴스화
                data.monsterPrefab.InstantiateAsync(data.spawnPoint.position, data.spawnPoint.rotation).Completed += (handle) =>
                {
                    if (handle.Status == AsyncOperationStatus.Succeeded)
                    {
                        GameObject spawnedEnemy = handle.Result;
                        // (선택) 스폰 성공 시 파티클 터뜨리기 등
                    }
                };
            }
        }

        // 스폰 지시가 끝났으므로, 이제는 문 오브젝트를 완전히 비활성화(메모리 해제)해도 됩니다.
        gameObject.SetActive(false);
    }
}
