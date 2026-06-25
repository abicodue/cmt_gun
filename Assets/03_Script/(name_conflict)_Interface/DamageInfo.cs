using UnityEngine;

public struct DamageInfo
{
    public float RawDamage;          // 가해진 순수 데미지 수량
    public DamageType Type;          // 데미지 속성[cite: 1]
    public GameObject Attacker;      // 가해자 에이전트[cite: 1]
    public Vector3 HitPoint;         // 피격 월드 좌표[cite: 1]
    public Vector3 HitNormal;        // 피격 표면의 법선 벡터 (스파크 이펙트 정렬용)
    public float KnockbackForce;     // 넉백 벡터 계산용 힘의 크기[cite: 1]
}