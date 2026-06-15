using UnityEngine;

/// <summary>
    /// 아이템 사용 시 발동되는 효과의 추상 베이스 SO.
    /// 구체 효과(HealHpEffect, RecoverStaminaEffect 등)는 이 클래스를 상속하여 Apply()를 구현한다.
    /// </summary>
    public abstract class ItemEffect : ScriptableObject
    {
        [TextArea(2, 4)]
        [SerializeField] private string effectDescription; // 효과 설명 텍스트 (인스펙터에서 편집 가능)

        /// <summary>
        /// 대상 GameObject에 효과를 적용한다.
        /// </summary>
        /// <param name="target">효과를 받을 대상 (보통 플레이어 루트 오브젝트)</param>
        /// <returns>효과 적용 성공 여부</returns>
        public abstract bool Apply(GameObject target);
    }
