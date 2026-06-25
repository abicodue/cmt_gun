using DamageNumbersPro;
using UnityEngine;

public class DamageNumberSpawner : MonoBehaviour
{
    public static DamageNumberSpawner Instance { get; private set; }

    [Header("Damage Number Prefabs")]
    [SerializeField] private DamageNumber playerDamageNumberPrefab;
    [SerializeField] private DamageNumber enemyDamageNumberPrefab;

    [Header("World Position")]
    [SerializeField] private Vector3 playerDamageNumberOffset =
        new Vector3(0f, 0.8f, 0f);
    [SerializeField] private Vector3 enemyDamageNumberOffset =
        new Vector3(0f, 1.8f, 0f);

    [Header("Color")]
    [SerializeField] private Color playerDamageColor = Color.red;
    [SerializeField] private Color enemyDamageColor = Color.white;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void ShowPlayerDamage(Transform target, float damageAmount)
    {
        SpawnDamageNumber(
            playerDamageNumberPrefab,
            target,
            damageAmount,
            playerDamageNumberOffset,
            playerDamageColor);
    }

    public void ShowEnemyDamage(
        IDamageable damageable,
        Collider hitCollider,
        float damageAmount)
    {
        Transform target = GetTargetTransform(damageable, hitCollider);

        SpawnDamageNumber(
            enemyDamageNumberPrefab,
            target,
            damageAmount,
            enemyDamageNumberOffset,
            enemyDamageColor);
    }

    private void SpawnDamageNumber(
        DamageNumber prefab,
        Transform target,
        float damageAmount,
        Vector3 offset,
        Color color)
    {
        if (prefab == null)
        {
            return;
        }

        if (target == null)
        {
            return;
        }

        if (damageAmount <= 0f)
        {
            return;
        }

        Vector3 spawnPosition = target.position + offset;
        float displayedDamage = Mathf.Round(damageAmount);

        DamageNumber damageNumber =
            prefab.Spawn(spawnPosition, displayedDamage, target);

        damageNumber.SetColor(color);
    }

    private Transform GetTargetTransform(
        IDamageable damageable,
        Collider hitCollider)
    {
        if (damageable is Component component)
        {
            return component.transform;
        }

        if (hitCollider != null)
        {
            return hitCollider.transform;
        }

        return null;
    }
}
