public interface IDamageable
{
    bool IsDead { get; }
    float TakeDamage(DamageInfo info);
}