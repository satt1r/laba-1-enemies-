using Clicker.Core;
using Lab4.Core;

namespace Clicker.Checks;

internal static class InterfaceChecks
{
    public static int Run()
    {
        int passed = 0;
        var folder = Directory.CreateTempSubdirectory("lab4-checks-");
        try
        {
            string templatesPath = Path.Combine(folder.FullName, "enemies.json");
            var editor = new CEnemyTemplateList();
            editor.AddEnemy(new CNormalEnemyTemplate { Name = "Обычный", IconName = "car.png" });
            editor.AddEnemy(new CArmoredEnemyTemplate { Name = "Броня", IconName = "car.png", Armor = 25 });
            editor.AddEnemy(new CHealingEnemyTemplate { Name = "Лечение", IconName = "car.png", HealingPercent = 20 });
            editor.SaveToJson(templatesPath);
            var loaded = new CEnemyTemplateList();
            loaded.LoadFromJson(templatesPath);
            Check(loaded.GetEnemyByIndex(0) is CNormalEnemyTemplate, "Normal template lost its type.");
            Check(loaded.GetEnemyByIndex(1) is CArmoredEnemyTemplate { Armor: 25 }, "Armor did not round-trip.");
            Check(loaded.GetEnemyByIndex(2) is CHealingEnemyTemplate { HealingPercent: 20 }, "Healing did not round-trip.");
            Check(loaded.GetEnemyByIndex(2).Name == "Лечение", "Name did not round-trip.");

            var catalog = EnemyCatalog.LoadFromJson(templatesPath);
            IEnemy normal = catalog.CreateEnemy(0);
            IEnemy armor = catalog.CreateEnemy(0.5);
            IEnemy healing = catalog.CreateEnemy(0.9);
            Check(normal is Enemy && armor is ArmoredEnemy && healing is HealingEnemy, "Incorrect factory dispatch.");
            var damage = new BigNumber("40");
            normal.TakeDamage(damage, out _);
            armor.TakeDamage(damage, out _);
            healing.TakeDamage(damage, out _);
            Check(normal.Health.ToString() == "60", "Normal enemy took the wrong damage.");
            Check(armor.Health.ToString() == "70", "Armor was not applied.");
            Check(healing.Health.ToString() == "80", "Healing was not applied.");
            healing.TakeDamage(damage, out _);
            Check(healing.Health.ToString() == "40", "Healing repeated.");
            Check(healing.TakeDamage(damage, out var reward) && reward.ToString() == "10", "Lethal hit gave the wrong reward.");
            Check(!healing.TakeDamage(damage, out reward) && reward.ToString() == "0", "Reward was paid twice.");
            ExpectException<ArgumentException>(() => EnemyFactory.CreateEnemy("BigNumber"));
            string badTemplates = File.ReadAllText(templatesPath).Replace("CArmoredEnemyTemplate", "UnknownType");
            File.WriteAllText(templatesPath, badTemplates);
            ExpectException<InvalidDataException>(() => EnemyCatalog.LoadFromJson(templatesPath));

            var original = new Player();
            original.AddGold(new BigNumber("123456789012345678901234567890"));
            Check(original.TryUpgrade() && original.TryUpgradeCooldown(), "Could not set up player progress.");
            string progressPath = Path.Combine(folder.FullName, "progress.json");
            ISaveList<Player> saver = new PlayerSaver();
            saver.Save(original, progressPath);
            Player restored = saver.Load(progressPath);
            Check(restored.Gold == original.Gold && restored.Damage == original.Damage
                && restored.Level == original.Level && restored.UpgradeCost == original.UpgradeCost,
                "Player progress did not round-trip.");
            Check(restored.AttackInterval == original.AttackInterval &&
                restored.CooldownUpgradeCost == original.CooldownUpgradeCost, "Cooldown upgrades did not round-trip.");
            var game = new GameSession(catalog);
            game.RestorePlayer(restored);
            Check(game.EffectiveDamage == original.Damage && game.TryUpgrade(), "Restored player cannot continue playing.");
            File.WriteAllText(progressPath, """{"Gold":"100"}""");
            ExpectException<InvalidDataException>(() => saver.Load(progressPath));
        }
        finally
        {
            folder.Delete(recursive: true);
        }

        return passed;

        void Check(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
            passed++;
        }

        void ExpectException<T>(Action action) where T : Exception
        {
            try
            {
                action();
            }
            catch (T)
            {
                passed++;
                return;
            }

            throw new InvalidOperationException($"Expected {typeof(T).Name}.");
        }
    }
}
