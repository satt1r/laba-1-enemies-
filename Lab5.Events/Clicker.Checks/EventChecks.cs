using Clicker.Core;
using TimedClicker.Core;

namespace Clicker.Checks;

internal static class EventChecks
{
    public static int Run()
    {
        int passed = 0;
        var session = new GameSession();
        var spawned = new List<EnemyEventArgs>();
        var damaged = new List<EnemyDamagedEventArgs>();
        var fightEvents = new List<string>();
        int extraDamageCalls = 0;
        EnemyDamagedEventHandler extra = (_, _) => extraDamageCalls++;

        session.EnemySpawned += (sender, e) =>
        {
            Check(ReferenceEquals(sender, session) && ReferenceEquals(e.Enemy, session.CurrentEnemy) &&
                e.Stage == session.Stage, "Spawn carries the session, current enemy and stage.");
            spawned.Add(e);
            fightEvents.Add("spawn");
        };
        session.EnemyDamaged += (sender, e) =>
        {
            Check(ReferenceEquals(sender, session) && ReferenceEquals(e.Enemy, session.CurrentEnemy) &&
                e.RemainingHealth == e.Enemy.Health, "Damage carries the struck enemy and its updated health.");
            damaged.Add(e);
            fightEvents.Add("damage");
        };
        session.EnemyDamaged += extra;

        session.Update(10);
        Check(!session.HasCatalog && !session.CanAttack && !session.Attack(out var reward) && reward.ToString() == "0" &&
            !session.TryUpgrade() && session.BonusController.Objects.Count == 0 && fightEvents.Count == 0,
            "An unloaded session does not fight or spawn.");

        var player = new Player();
        session.LoadCatalog(CreateCatalog(15), player);
        EnemyEventArgs first = spawned.Single();
        Check(!first.IsReplacement && first.Stage.ToString() == "1" && session.HasCatalog &&
            ReferenceEquals(session.Player, player), "Catalog load spawns the first enemy with the supplied player.");

        Check(!session.Attack(out _) && !session.Attack(out _) && damaged.Count == 1,
            "One regular hit fires one event while cooldown blocks subsequent hits.");
        CheckDamage(damaged[0], "10", "5", false, "0");
        session.EnemyDamaged -= extra;

        session.Update(0.5);
        Check(session.Attack(out reward) && reward.ToString() == "7" && session.Player.Gold == reward &&
            session.DefeatedEnemies.ToString() == "1", "A lethal hit pays the reward.");
        CheckDamage(damaged[1], "5", "0", true, "7");
        Check(ReferenceEquals(damaged[1].Enemy, first.Enemy) && spawned[1].IsReplacement &&
            spawned[1].Stage.ToString() == "2" && !ReferenceEquals(spawned[1].Enemy, first.Enemy) &&
            fightEvents.SequenceEqual(new[] { "spawn", "damage", "damage", "spawn" }),
            "The lethal hit is published before the replacement enemy.");
        Check(extraDamageCalls == 1, "The removed damage handler receives no further events.");

        session.LoadCatalog(CreateCatalog(40, "CArmoredEnemyTemplate", ", \"Armor\": 30"));
        Check(!spawned[^1].IsReplacement && session.DefeatedEnemies.ToString() == "0" &&
            session.Player.Gold.ToString() == "0", "Loading a new catalog starts a fresh game on the same session.");
        Check(!session.Attack(out _) && damaged[^1].Enemy is ArmoredEnemy, "The armored foe survives its first hit.");
        CheckDamage(damaged[^1], "7", "33", false, "0");

        session.LoadCatalog(CreateCatalog(40, "CHealingEnemyTemplate", ", \"HealingPercent\": 25"));
        Check(!session.Attack(out _) && damaged[^1].Enemy is HealingEnemy &&
            damaged[^1].Enemy.TypeDescription.Contains("использовано"), "The first survived hit consumes healing.");
        CheckDamage(damaged[^1], "0", "40", false, "0");
        session.Update(0.5);
        Check(!session.Attack(out _), "The healing foe survives its second hit.");
        CheckDamage(damaged[^1], "10", "30", false, "0");

        var controller = session.BonusController;
        var added = new List<Collectable>();
        var removed = new List<Collectable>();
        var controllerAdded = new List<Collectable>();
        var controllerRemoved = new List<Collectable>();
        controller.SphereAdded += (sender, e) =>
        {
            Check(ReferenceEquals(sender, controller) && controller.Objects.Contains(e.Sphere),
                "The controller publishes an active sphere.");
            controllerAdded.Add(e.Sphere);
        };
        controller.SphereRemoved += (sender, e) =>
        {
            Check(ReferenceEquals(sender, controller) && !controller.Objects.Contains(e.Sphere),
                "The controller publishes the sphere after removing it.");
            controllerRemoved.Add(e.Sphere);
        };
        session.BonusSphereAdded += (sender, e) =>
        {
            Check(ReferenceEquals(sender, session), "The session is the sender of the forwarded spawn event.");
            added.Add(e.Sphere);
        };
        session.BonusSphereRemoved += (sender, e) =>
        {
            Check(ReferenceEquals(sender, session), "The session is the sender of the forwarded removal event.");
            removed.Add(e.Sphere);
        };

        controller.Update(3);
        Collectable collected = added.Single();
        Check(controller.Collect(collected) && !controller.Collect(collected) && removed.Single() == collected,
            "Collecting a sphere raises exactly one removal event.");
        controller.Update(3);
        Collectable expired = added[^1];
        controller.Update(6);
        Check(expired.Remaining == 0 && removed.Count(sphere => sphere == expired) == 1,
            "Expiration raises a removal event.");
        Collectable[] active = controller.Objects.ToArray();
        int removedBeforeClear = removed.Count;
        controller.Clear();
        Check(active.Length == 2 && controller.Objects.Count == 0 && removed.Count == removedBeforeClear + 2 &&
            active.All(sphere => removed.Count(item => item == sphere) == 1), "Clear publishes one removal per active sphere.");
        Check(added.SequenceEqual(controllerAdded) && removed.SequenceEqual(controllerRemoved),
            "Forwarded events carry the same spheres as the original events.");

        controller.Update(2.5);
        Check(controller.Objects.Count == 0, "Clear resets the spawn timer.");
        controller.Update(0.5);
        Collectable beforeLoad = added[^1];
        session.AddBonus(new DamageBonus());
        session.LoadCatalog(CreateCatalog(15));
        Check(ReferenceEquals(session.BonusController, controller) && controller.Objects.Count == 0 &&
            session.Bonuses.Count == 0 && removed[^1] == beforeLoad, "Catalog reload clears bonuses and publishes sphere removal.");

        string fixture = Path.Combine(AppContext.BaseDirectory, "Fixtures", "enemies.lab4.json");
        Check(EnemyCatalog.LoadFromJson(fixture).Count == 3, "The Lab 4 JSON fixture is available in the output directory.");
        return passed;

        void CheckDamage(EnemyDamagedEventArgs e, string damage, string health, bool defeated, string reward) =>
            Check(e.Damage.ToString() == damage && e.RemainingHealth.ToString() == health &&
                e.IsDefeated == defeated && e.Reward.ToString() == reward, "Incorrect event damage, health, defeat or reward.");

        void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            passed++;
        }
    }

    private static EnemyCatalog CreateCatalog(int health, string type = "CNormalEnemyTemplate", string extra = "") =>
        EnemyCatalog.FromJson($$"""
            [{ "$type": "{{type}}", "Name": "Target", "IconName": "car.png", "BaseLife": {{health}},
               "LifeModifier": 2, "BaseGold": 7, "GoldModifier": 1, "SpawnChance": 1{{extra}} }]
            """);
}
