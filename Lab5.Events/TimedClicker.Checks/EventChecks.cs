using TimedClicker.Core;

namespace TimedClicker.Checks;

internal static class EventChecks
{
    public static int Run()
    {
        int passed = 0;
        var game = new TimedGame(4.5, new SphereRandom(4));
        var added = new List<Collectable>();
        var removed = new List<Collectable>();
        var scores = new List<CControllerEventArgs>();
        var subscribers = new List<int>();
        ControllerEventHandler first = (_, _) => subscribers.Add(1);
        ControllerEventHandler second = (_, _) => subscribers.Add(2);
        game.addObject += (sender, e) =>
        {
            Check(ReferenceEquals(sender, game) && e.Object is not null && game.Objects.Contains(e.Object),
                "Spawn event carries the active sphere and its controller.");
            added.Add(e.Object!);
        };
        game.addObject += first;
        game.addObject += second;
        game.removeObject += (sender, e) =>
        {
            Check(ReferenceEquals(sender, game) && e.Object is not null && !game.Objects.Contains(e.Object),
                "Removal event carries a sphere already removed from the controller.");
            removed.Add(e.Object!);
        };
        game.scoreGained += (sender, e) =>
        {
            Check(ReferenceEquals(sender, game) && e.Object is null && e.Message.Length > 0,
                "Score event carries a message and no sphere.");
            scores.Add(e);
        };

        game.Update(1);
        Collectable points = game.Objects.Single();
        Check(added.SequenceEqual(new[] { points }) && subscribers.SequenceEqual(new[] { 1, 2 }),
            "Spawn notifies both subscribers in subscription order.");
        Check(!game.Click(-1, -1) && scores.Count == 0, "Spawn and missed click do not award points.");
        Check(game.Click(points.X, points.Y) && removed.SequenceEqual(new[] { points }),
            "Collecting the sphere fires one removal event.");
        Check(scores.Single().Points == 50 && game.Score == 50, "The score event reports the amount awarded.");
        game.addObject -= first;

        game.Update(2);
        Collectable expired = added[1];
        Collectable atRoundEnd = added[2];
        Check(subscribers.SequenceEqual(new[] { 1, 2, 2, 2 }),
            "Removing one subscriber leaves the other subscribed.");
        game.Update(1);
        Check(game.IsRunning && expired.Remaining == 0 && removed.Count(sphere => sphere == expired) == 1,
            "Expiration fires one removal event.");
        Collectable lastSpawn = added[^1];
        game.Update(0.5);
        Check(atRoundEnd.Remaining > 0 && removed.Count(sphere => sphere == atRoundEnd) == 1 &&
            lastSpawn.Remaining > 0 && removed.Count(sphere => sphere == lastSpawn) == 1 &&
            game.Objects.Count == 0 && !game.IsRunning && added.Count == 4,
            "The round removes live spheres and stops spawning at the deadline.");
        Check(scores.Count == 1, "Expiration and round end never award points.");

        game.Reset();
        game.Update(2.5);
        Collectable[] beforeReset = game.Objects.ToArray();
        int removedBeforeReset = removed.Count;
        game.Player.ReduceCooldown();
        game.Player.Cooldown.Start(0.25);
        game.AccelerateSpawning();
        game.ExtendLifetime();
        game.AddPoints(10);
        game.Reset(12);
        Check(beforeReset.Length == 2 && removed.Count == removedBeforeReset + beforeReset.Length &&
            beforeReset.All(sphere => removed.Count(item => item == sphere) == 1) && game.Objects.Count == 0,
            "Reset publishes one removal for every active sphere.");
        Check(game.IsRunning && game.Remaining == 12 && game.Score == 0 && game.Player.Cooldown.IsReady &&
            game.Player.ClickInterval == 0.5 && game.SpawnInterval == 1 && game.LifetimeMultiplier == 1,
            "Reset restores round time, score, cooldown and sphere settings.");
        Check(scores.Count == 2 && scores[^1].Points == 10, "Reset does not publish a score event.");
        game.Update(0.5);
        Check(game.Objects.Count == 0, "Reset restarts the spawn timer.");
        game.Update(0.5);
        Check(game.Objects.Count == 1 && ReferenceEquals(game.Objects[0], added[^1]),
            "The same subscribers receive spawns in the new round.");

        var bonusGame = new TimedGame(10, new SphereRandom(1));
        int bonusRemovals = 0;
        int bonusScores = 0;
        bonusGame.removeObject += (_, _) => bonusRemovals++;
        bonusGame.scoreGained += (_, _) => bonusScores++;
        bonusGame.Update(1);
        Collectable bonus = bonusGame.Objects.Single();
        Check(bonusGame.Click(bonus.X, bonus.Y) && bonusRemovals == 1 && bonusScores == 0,
            "A cooldown sphere is removed without firing a score event.");
        return passed;

        void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            passed++;
        }
    }

    private sealed class SphereRandom(int kind) : Random(0)
    {
        public override int Next(int maxValue) => kind;
        public override int Next(int minValue, int maxValue) => minValue;
    }
}
