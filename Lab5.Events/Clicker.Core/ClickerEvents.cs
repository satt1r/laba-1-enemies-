using TimedClicker.Core;

namespace Clicker.Core;

public delegate void EnemyEventHandler(object? sender, EnemyEventArgs e);
public delegate void EnemyDamagedEventHandler(object? sender, EnemyDamagedEventArgs e);
public delegate void BonusSphereEventHandler(object? sender, BonusSphereEventArgs e);

public sealed class EnemyEventArgs(IEnemy enemy, BigNumber stage, bool isReplacement = false) : EventArgs
{
    public IEnemy Enemy { get; } = enemy;
    public BigNumber Stage { get; } = stage;
    public bool IsReplacement { get; } = isReplacement;
}

public sealed class EnemyDamagedEventArgs(IEnemy enemy, BigNumber damage, BigNumber remainingHealth,
    bool isDefeated, BigNumber reward) : EventArgs
{
    public IEnemy Enemy { get; } = enemy;
    public BigNumber Damage { get; } = damage;
    public BigNumber RemainingHealth { get; } = remainingHealth;
    public bool IsDefeated { get; } = isDefeated;
    public BigNumber Reward { get; } = reward;
}

public sealed class BonusSphereEventArgs(Collectable sphere) : EventArgs
{
    public Collectable Sphere { get; } = sphere;
}
