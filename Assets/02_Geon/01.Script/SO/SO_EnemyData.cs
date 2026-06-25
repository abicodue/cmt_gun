using System;
using System.Collections.Generic;
using UnityEngine;

    public enum Faction { Hostile, Neutral, Passive }
    public enum EnemyRank { Normal, Elite, Boss }
    public enum AttackType { Melee, Ranged, AoE }

    [Serializable]
    public class EnemyAttackPattern
    {
        public string patternName;
        public AttackType attackType;
        public float damage;
        public float attackRange;
        public float cooldown;
        public GameObject projectilePrefab;
        public float projectileSpeed = 15f;

        [Header("=== 공격 연출 (이펙트/사운드) ===")]
        [Tooltip("공격 시 재생할 효과음")]
        public AudioClip attackSound;
        
        [Tooltip("공격 시 생성할 파티클/이펙트 프리팹")]
        public GameObject attackEffectPrefab;
    }

    [Serializable]
    public struct DropReward
    {
        public SO_ItemData itemData;
        public int minAmount;
        public int maxAmount;
        [Range(0f, 100f)] public float dropChance;
    }

    [CreateAssetMenu(menuName = "SO/EnemyData", fileName = "EnemyData_New")]
    public class SO_EnemyData : ScriptableObject
    {
        [Header("=== 기본 정보 ===")]
        public string enemyId;
        public string enemyName;
        public Faction faction;
        public EnemyRank enemyRank;

        [Header("=== 스탯 (기본) ===")]
        public float maxHp = 100f;
        public float moveSpeed = 5f; // 기본 속도 보존

        [Header("=== AI 이동 속도 세팅 ===")]
        public float patrolSpeed = 1.8f;
        public float chaseSpeed = 3.8f;

        [Header("=== AI 시야 및 감지 세팅 ===")]
        public float detectRadius = 10f;
        [Range(0f, 360f)] public float viewAngle = 120f;
        public LayerMask targetLayer;   // 플레이어 레이어 감지용
        public LayerMask obstacleLayer; // 벽/장애물 가림막 레이어

        [Header("=== 기본 사운드 (Resources 경로) ===")]
        [Tooltip("몬스터 사망 사운드 (ex: SFX/SlimeDie)")]
        public string deathSoundPath;
        [Tooltip("몬스터 피격 사운드 (ex: SFX/SlimeHit)")]
        public string hitSoundPath;
        [Tooltip("몬스터 공격 사운드 (ex: SFX/SlimeAttack)")]
        public string attackSoundPath;
        [Tooltip("몬스터 이동 사운드 (ex: SFX/SlimeWalk)")]
        public string walkSoundPath;

        [Header("=== 공격 패턴 목록 ===")]
        public List<EnemyAttackPattern> attackPatterns = new List<EnemyAttackPattern>();

        [Header("Patrol Settings (지정 순찰용)")]
        [Tooltip("순찰할 목표 좌표들")]
        public Vector3[] GetPatrolPosition;

        // 💡 GetPatrolPosition 배열에 데이터가 1개라도 들어있으면 true를 반환하는 기능
        public bool HasPatrolPoints => GetPatrolPosition != null && GetPatrolPosition.Length > 0;

        [Header("=== 드롭 아이템 테이블 ===")]
        public List<DropReward> dropTable = new List<DropReward>();
    }
