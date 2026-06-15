using UnityEngine;

public class HurtBox : MonoBehaviour
{
    [SerializeField]
    private MonoBehaviour damageableSource;

    private IDamageable damageable;

    public IDamageable Damageable => damageable;

    private void Awake()
    {
        if (damageableSource != null)
        {
            damageable = damageableSource as IDamageable;
        }

        if (damageable == null)
        {
            damageable = GetComponentInParent<IDamageable>();
        }
    }
}
