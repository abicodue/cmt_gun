using System;
using UnityEngine;

/// <summary>
/// [최종본] 상점 이용 가부 검증 조건을 포함한 고도화된 상호작용 계약입니다.[cite: 1]
/// </summary>
public interface IInteractable
{
    /// <summary>
    /// 플레이어의 현재 골드 소지 상태나 가방 상태에 따라 상호작용이 가능한지 사전 체크합니다.[cite: 1]
    /// </summary>
    bool CanInteract(GameObject actor);

    /// <summary>
    /// 상호작용을 실행합니다.
    /// </summary>
    void Interact(GameObject actor);

    /// <summary>
    /// UI 조준점에 실시간 대응될 문자열 가이드를 반환합니다.
    /// </summary>
    string GetInteractPrompt();
}

