using UnityEngine;

public interface IEnemyHpUI
{
    /// <summary>
    /// 체력바를 몬스터와 연동하고 초기화합니다.
    /// </summary>
    /// <param name="target">추적할 대상 (몬스터)</param>
    /// <param name="maxHp">몬스터의 최대 체력</param>
    void Initialize(Transform target, float maxHp);

    /// <summary>
    /// 체력바 게이지를 업데이트합니다.
    /// </summary>
    /// <param name="currentHp">현재 체력</param>
    void UpdateHp(float currentHp);

    /// <summary>
    /// 체력바를 비활성화하고 풀(Pool)로 반납합니다.
    /// </summary>
    void RemoveBar();

    /// <summary>
    /// 전투 중일 때 체력바가 사라지지 않고 계속 보이도록 타이머를 갱신합니다.
    /// </summary>
    void KeepVisible();
}
