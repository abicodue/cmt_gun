using UnityEngine;

[CreateAssetMenu(fileName = "PlayerStat_Default", menuName = "RpgData/PlayerStatData")]
    public class SO_PlayerStatData : ScriptableObject
    {
        [Header("=== 태초의 기본 능력치 (불변) ===")]
        public float baseMaxHp = 25f;          
        public float baseMaxStamina = 50f;     
        public float baseStaminaRegenRate = 15f;
        public float baseDefense = 0f;
        public float baseBlockDefense = 10f;
        public int unarmedDamage = 5;
        public float unarmedStaminaCost = 5f;
        public float unarmedAttackRadius = 0.2f;
    }
