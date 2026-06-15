using UnityEngine;

[CreateAssetMenu(
    fileName = "Weapon_New",
    menuName = "RPG Data/Weapon")]
    public class WeaponData : ScriptableObject
    {
        [Header("�⺻ ����")]
        public string weaponId;
        public string weaponName;
        public WeaponType weaponType;
        public ClassType classType;
        public bool canStack;
        public Sprite icon;

        [Header("���� ��ġ")]
        public int damage;
        public float attackRange;
        public float attackRate;
        public float criticalChance;
        public float criticalMultiplier = 1.5f;

        [Header("���Ÿ� ����")]
        public int magazineSize;
        public float reloadTime;
        public bool isRange;
        public bool useAmmo;

        [Header("������ �� ����Ʈ")]
        public GameObject weaponPrefab;
        public GameObject projectilePrefab;
        public ParticleSystem fireEffect;
        public AudioClip attackSound;
    }

