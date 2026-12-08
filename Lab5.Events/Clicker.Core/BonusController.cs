using TimedClicker.Core;

namespace Clicker.Core;

public sealed class BonusController
{
    public const double Width = 400;
    public const double Height = 300;
    private const double SpawnInterval = 3;
    private readonly GameSession game;
    private readonly Random random;
    private readonly List<Collectable> objects = new();
    private double untilSpawn = SpawnInterval;
    public IReadOnlyList<Collectable> Objects { get; }
    public event BonusSphereEventHandler? SphereAdded;
    public event BonusSphereEventHandler? SphereRemoved;

    public BonusController(GameSession game, Random? random = null)
    {
        this.game = game;
        this.random = random ?? new Random();
        Objects = objects.AsReadOnly();
    }

    public void Update(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        while (seconds > 0)
        {
            double step = Math.Min(seconds, untilSpawn);
            seconds -= step;
            untilSpawn -= step;
            foreach (var item in objects) item.Update(step);
            for (int i = objects.Count - 1; i >= 0; i--)
            {
                if (objects[i].Remaining > 0) continue;
                Collectable expired = objects[i];
                objects.RemoveAt(i);
                SphereRemoved?.Invoke(this, new BonusSphereEventArgs(expired));
            }
            if (untilSpawn <= 0)
            {
                double x = 24 + random.NextDouble() * (Width - 48);
                double y = 24 + random.NextDouble() * (Height - 48);
                // Выбор типа нужен только при создании; обработка списка полиморфна.
                Collectable sphere = random.Next(3) switch
                {
                    0 => new DamageSphere(game, x, y),
                    1 => new HasteSphere(game, x, y),
                    _ => new GoldSphere(game, x, y)
                };
                objects.Add(sphere);
                untilSpawn = SpawnInterval;
                SphereAdded?.Invoke(this, new BonusSphereEventArgs(sphere));
            }
        }
    }

    public bool Collect(Collectable sphere)
    {
        if (!objects.Remove(sphere)) return false;
        bool collected = sphere.TryCollect();
        SphereRemoved?.Invoke(this, new BonusSphereEventArgs(sphere));
        return collected;
    }

    public void Clear()
    {
        untilSpawn = SpawnInterval;
        while (objects.Count > 0)
        {
            int index = objects.Count - 1;
            Collectable sphere = objects[index];
            objects.RemoveAt(index);
            SphereRemoved?.Invoke(this, new BonusSphereEventArgs(sphere));
        }
    }
}
