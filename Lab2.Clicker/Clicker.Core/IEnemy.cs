namespace Clicker.Core;

public interface IEnemy
{
    string Name { get; }
    string IconName { get; }
    string TypeDescription { get; }
    BigNumber MaxHealth { get; }
    BigNumber Health { get; }
    BigNumber GoldReward { get; }
    bool IsDefeated { get; }
    bool TakeDamage(BigNumber damage, out BigNumber reward);
}
