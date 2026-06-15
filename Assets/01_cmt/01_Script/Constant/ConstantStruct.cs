using UnityEngine;

/*
public struct DamagePayload
{
    /// <summary>
    /// 최종 적용할 피해량입니다.
    /// </summary>
    public float Amount;

    /// <summary>
    /// 공격 주체의 Transform(선택). 피격 방향 계산 등에 사용할 수 있습니다.
    /// </summary>
    public Transform Attacker;
}
*/

public struct AimResult
{
    public Ray ray;
    public bool didHit;
    public Vector3 point;
    public RaycastHit hit;
}

public struct ShotResult
{
    public Vector3 origin;
    public Vector3 direction;
    public float distance;
    public bool didHit;
    public RaycastHit hit;
}