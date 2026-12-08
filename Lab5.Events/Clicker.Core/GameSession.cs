namespace Clicker.Core;

public sealed class GameSession
{
    private static readonly BigNumber One = new("1");
    private static readonly BigNumber Zero = new("0");
    private EnemyCatalog? catalog;
    private readonly List<ActiveBonus> bonuses = new();
    public IReadOnlyList<ActiveBonus> Bonuses { get; }
    public BonusController BonusController { get; }
    public bool HasCatalog => catalog is not null;
    public bool CanAttack => HasCatalog && Player.AttackCooldown.IsReady;
    public BigNumber EffectiveDamage => bonuses.Aggregate(Player.Damage, (damage, bonus) => damage * bonus.DamageFactor);
    public double EffectiveAttackInterval => Math.Max(0.05,
        bonuses.Aggregate(Player.AttackInterval, (interval, bonus) => interval * bonus.CooldownFactor));

    public event EnemyEventHandler? EnemySpawned;
    public event EnemyDamagedEventHandler? EnemyDamaged;
    public event BonusSphereEventHandler? BonusSphereAdded;
    public event BonusSphereEventHandler? BonusSphereRemoved;

    public void AddBonus(ActiveBonus bonus)
    {
        ArgumentNullException.ThrowIfNull(bonus);
        if (bonus.Remaining > 0 && !bonuses.Contains(bonus)) bonuses.Add(bonus);
    }

    public void Update(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        if (!HasCatalog) return;
        Player.AttackCooldown.Update(seconds);
        foreach (var bonus in bonuses) bonus.Update(seconds);
        bonuses.RemoveAll(bonus => bonus.Remaining <= 0);
        BonusController.Update(seconds);
    }

    public Player Player { get; private set; } = new();
    public IEnemy CurrentEnemy { get; private set; } = new MissingEnemy();
    public BigNumber Stage => catalog?.Stage ?? Zero;
    public BigNumber DefeatedEnemies { get; private set; } = Zero;
    public bool CanUpgrade => HasCatalog && Player.Gold >= Player.UpgradeCost;

    public GameSession()
    {
        Bonuses = bonuses.AsReadOnly();
        BonusController = new BonusController(this);
        BonusController.SphereAdded += (_, e) => BonusSphereAdded?.Invoke(this, e);
        BonusController.SphereRemoved += (_, e) => BonusSphereRemoved?.Invoke(this, e);
    }

    public GameSession(EnemyCatalog catalog, Player? player = null) : this() => LoadCatalog(catalog, player);

    public void LoadCatalog(EnemyCatalog catalog, Player? player = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        IEnemy firstEnemy = catalog.CreateEnemy();
        bonuses.Clear();
        BonusController.Clear();
        DefeatedEnemies = Zero;
        this.catalog = catalog;
        Player = player ?? new Player();
        CurrentEnemy = firstEnemy;
        EnemySpawned?.Invoke(this, new EnemyEventArgs(firstEnemy, Stage));
    }

    public bool Attack(out BigNumber reward)
    {
        reward = Zero;
        if (catalog is not { } currentCatalog || !CanAttack) return false;
        IEnemy enemy = CurrentEnemy;
        BigNumber healthBefore = enemy.Health;
        Player.AttackCooldown.Start(EffectiveAttackInterval);
        bool defeated = enemy.TakeDamage(EffectiveDamage, out reward);
        BigNumber remainingHealth = enemy.Health;
        // Учитываем броню и лечение, чтобы сообщить фактическую потерю здоровья.
        BigNumber damage = healthBefore > remainingHealth ? healthBefore - remainingHealth : Zero;
        EnemyDamaged?.Invoke(this, new EnemyDamagedEventArgs(enemy, damage, remainingHealth, defeated, reward));
        if (!defeated) return false;

        Player.AddGold(reward);
        DefeatedEnemies = DefeatedEnemies + One;
        currentCatalog.Advance();
        CurrentEnemy = currentCatalog.CreateEnemy();
        EnemySpawned?.Invoke(this, new EnemyEventArgs(CurrentEnemy, Stage, isReplacement: true));
        return true;
    }

    public void RestorePlayer(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        Player = player;
    }

    public bool TryUpgrade() => CanUpgrade && Player.TryUpgrade();

    private sealed class MissingEnemy : IEnemy
    {
        public string Name => "";
        public string IconName => "";
        public string TypeDescription => "";
        public BigNumber MaxHealth => Zero;
        public BigNumber Health => Zero;
        public BigNumber GoldReward => Zero;
        public bool IsDefeated => false;

        public bool TakeDamage(BigNumber damage, out BigNumber reward)
        {
            reward = Zero;
            return false;
        }
    }
}
