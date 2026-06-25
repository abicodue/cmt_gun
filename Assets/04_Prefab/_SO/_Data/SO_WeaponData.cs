using UnityEngine;

public enum WeaponType
    {
        OneHandSword,
        TwoHandedSword,
        Bow,
        Shield 
    }

    [CreateAssetMenu(fileName = "Weapon_New", menuName = "RpgData/WeaponData", order = 2)]
    public class SO_WeaponData : SO_ItemData
    {
        [Header("=== 무기 분류 설정 ===")]
        public WeaponType weaponType;
        public bool isMelee = true;

        [Header("=== 무기 시각/청각 에셋 ===")]
        [Tooltip("플레이어가 손에 장착했을 때 활성화될 무기 3D 프리팹")]
        /*
        public GameObject equippedPrefab;
        public GameObject projectilePrefab;
        */
        public AudioClip fireSfx;
        public ParticleSystem muzzleVfx;

        [Header("=== 기본 전투 능력치 ===")]
        public int damage;
        public float attackRange;

        [Tooltip("공격 또는 방어(방패) 시 소모되는 기본 스태미나")]
        public float staminaCost;

        [Header("=== 근접 콤보 애니메이션 설정 ===")] // [add]
        [Tooltip("근접 무기 공격 콤보 순서대로 실행할 Animator Trigger 이름")] // [add]
        public string[] meleeComboTriggerNames; // [add]

        [Header("=== 탄약/장전 시스템 (활 전용) ===")]
        public bool requiresAmmo;
        public float projectileSpeed;
        public float reloadTime;

        [Header("=== 생존 RPG 확장 속성 ===")]
        [Tooltip("무기 자체의 방어 상쇄 수치")] public float blockDefense;
        [Tooltip("최대 내구도 수치")] public int maxDurability = 100;

        [Header("=== 방패 확장 속성 ===")]
        [Tooltip("이 무기가 방패 역할을 하는지 여부")]
        public bool isShield; 

        [Header("=== 방패 및 방어 전용 속성 ===")]
        [Tooltip("패리 시점에서 허용되는 블록 타이밍 창 (초)")] public float blockTimeWindow = 0.5f;
        [Tooltip("패리 성공 시 피해 감소 비율 (예: 0.2f면 원래 데미지의 20%만 받음)")] public float parryMultiplier = 0.2f;
        [Tooltip("공격 막기 성공 시 소모되는 스태미나")] public float blockStaminaCost = 10f;

        [Header("=== 애니메이션 설정 ===")]
        [Tooltip("애니메이터 컨트롤러에서 무기별 모션을 교체하기 위한 ID 번호")]
        public int animationIndex;
        [Tooltip("애니메이터 BlockStyle 파라미터에 전달할 방어/패리 모션 ID")] // [add]
        public int blockStyle; // [add]
    }
