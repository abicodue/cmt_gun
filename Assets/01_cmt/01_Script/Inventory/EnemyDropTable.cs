using UnityEngine;

public class EnemyDropTable : MonoBehaviour
{
    [System.Serializable]
    public struct DropEntry
    {
        public SO_ItemData itemData;
        public int amount;

        [Range(0f, 100f)]
        public float dropChance;
    }

    [SerializeField]
    private PlayerStatus playerStatus;

    [SerializeField]
    private WorldItem worldItemPrefab;

    [SerializeField]
    private DropEntry[] dropEntries;

    private bool hasDropped = false;

    private void OnEnable()
    {
        if (playerStatus == null)
        {
            playerStatus = GetComponent<PlayerStatus>();
        }

        if (playerStatus != null)
        {
            playerStatus.OnDied += DropItems;
        }
    }

    private void OnDisable()
    {
        if (playerStatus != null)
        {
            playerStatus.OnDied -= DropItems;
        }
    }

    private void DropItems()
    {
        if (hasDropped)
        {
            return;
        }

        hasDropped = true;

        if (dropEntries == null || dropEntries.Length == 0)
        {
            return;
        }

        if (worldItemPrefab == null)
        {
            Debug.LogWarning("[EnemyDropTable] worldItemPrefab이 없습니다.");
            return;
        }

        for (int i = 0; i < dropEntries.Length; i++)
        {
            DropEntry dropEntry = dropEntries[i];

            if (dropEntry.itemData == null)
            {
                continue;
            }

            float roll = Random.Range(0f, 100f);

            if (roll > dropEntry.dropChance)
            {
                continue;
            }

            int count = dropEntries.Length;
            float angle = 360f / count * i;
            float rad = angle * Mathf.Deg2Rad;
            float radius = 1f;

            Vector3 offset = new Vector3(
                Mathf.Cos(rad),
                0f,
                Mathf.Sin(rad)) * radius;

            Vector3 spawnPosition = transform.position + offset;

            WorldItem worldItem = Instantiate(
                worldItemPrefab,
                spawnPosition,
                Quaternion.identity);

            worldItem.SetItemData(
                dropEntry.itemData,
                Mathf.Max(1, dropEntry.amount));
        }
    }
}
