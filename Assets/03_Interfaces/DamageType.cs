/// <summary>
/// [최종본] 무기 스위칭 및 보스 기믹을 고려한 데미지 속성 구분 열거형입니다.[cite: 1, 2]
/// </summary>

public enum DamageType
{
    Melee,          // 근접 (단검, 한손검)
    Ranged,         // 원거리 (활, 화살)
    Magic,          // 마법 기믹 (보스의 낙뢰 패턴)[cite: 2]
    TrueDamage      // 고정 데미지 (낙하산, 환경 요소)
}

