namespace Clicker.Core;

public abstract class EnemyBase : IEnemy
{
    protected static readonly BigNumber Zero = new("0");

    public string Name { get; }
    public string IconName { get; }
    public BigNumber MaxHealth { get; }
    public BigNumber Health { get; private set; }
    public BigNumber GoldReward { get; }
    public abstract string TypeDescription { get; }
    public bool IsDefeated => Health == Zero;

    protected EnemyBase(string name, string iconName, BigNumber health, BigNumber goldReward)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Нужно указать имя противника.", nameof(name));
        if (string.IsNullOrWhiteSpace(iconName))
            throw new ArgumentException("Нужно указать имя иконки.", nameof(iconName));
        ArgumentNullException.ThrowIfNull(health);
        ArgumentNullException.ThrowIfNull(goldReward);
        if (health == Zero)
            throw new ArgumentOutOfRangeException(nameof(health), "Здоровье должно быть больше нуля.");

        Name = name;
        IconName = iconName;
        MaxHealth = health;
        Health = health;
        GoldReward = goldReward;
    }

    // true означает, что именно эта атака победила противника.
    public virtual bool TakeDamage(BigNumber damage, out BigNumber reward)
    {
        ArgumentNullException.ThrowIfNull(damage);
        reward = Zero;

        if (IsDefeated)
            return false;

        if (damage >= Health)
        {
            Health = Zero;
            reward = GoldReward;
            return true;
        }

        Health = Health - damage;
        return false;
    }

    protected void Heal(BigNumber amount)
    {
        BigNumber healed = Health + amount;
        Health = healed > MaxHealth ? MaxHealth : healed;
    }
}

public sealed class Enemy(string name, string iconName, BigNumber health, BigNumber goldReward)
    : EnemyBase(name, iconName, health, goldReward)
{
    public override string TypeDescription => "Обычный";
}

public sealed class ArmoredEnemy : EnemyBase
{
    private static readonly BigNumber One = new("1");
    public int Armor { get; }
    public override string TypeDescription => $"Бронированный · броня {Armor}%";

    public ArmoredEnemy(string name, string iconName, BigNumber health, BigNumber goldReward, int armor)
        : base(name, iconName, health, goldReward)
    {
        if (armor is < 0 or > 99)
            throw new ArgumentOutOfRangeException(nameof(armor));
        Armor = armor;
    }

    public override bool TakeDamage(BigNumber damage, out BigNumber reward)
    {
        ArgumentNullException.ThrowIfNull(damage);
        BigNumber reduced = damage * (100 - Armor) / 100;
        return base.TakeDamage(damage > Zero && reduced == Zero ? One : reduced, out reward);
    }
}

public sealed class HealingEnemy : EnemyBase
{
    private bool healed;
    public int HealingPercent { get; }
    public override string TypeDescription => healed
        ? "Лечащийся · лечение использовано"
        : $"Лечащийся · лечение {HealingPercent}%";

    public HealingEnemy(string name, string iconName, BigNumber health, BigNumber goldReward, int healingPercent)
        : base(name, iconName, health, goldReward)
    {
        if (healingPercent is < 1 or > 100)
            throw new ArgumentOutOfRangeException(nameof(healingPercent));
        HealingPercent = healingPercent;
    }

    public override bool TakeDamage(BigNumber damage, out BigNumber reward)
    {
        bool defeated = base.TakeDamage(damage, out reward);
        if (!IsDefeated && !healed && damage > Zero)
        {
            Heal(MaxHealth * HealingPercent / 100);
            healed = true;
        }

        return defeated;
    }
}
