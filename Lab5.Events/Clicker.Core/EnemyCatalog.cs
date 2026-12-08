using System.Text.Json;
using Lab4.Core;

namespace Clicker.Core;

public sealed class EnemyCatalog
{
    private static readonly BigNumber One = new("1");
    private static readonly BigNumber Zero = new("0");
    private readonly Entry[] entries;
    private readonly double[] chances;

    public int Count => entries.Length;
    public BigNumber Stage { get; private set; } = One;
    public IReadOnlyList<double> NormalizedChances { get; }

    public EnemyCatalog(IEnumerable<EnemyTemplate> templates)
    {
        ArgumentNullException.ThrowIfNull(templates);
        EnemyTemplate[] items = templates.ToArray();
        if (items.Length == 0)
            throw new ArgumentException("Список шаблонов пуст.", nameof(templates));
        if (items.Any(item => item is null))
            throw new ArgumentException("Список содержит пустой шаблон.", nameof(templates));

        entries = items.Select(item => new Entry(item)).ToArray();
        double largestChance = items.Max(item => item.SpawnChance);
        if (largestChance == 0)
            throw new ArgumentException("Хотя бы один шанс появления должен быть больше нуля.", nameof(templates));

        // Масштабирование на максимум защищает сумму больших весов от переполнения.
        double sum = items.Sum(item => item.SpawnChance / largestChance);
        chances = items.Select(item => item.SpawnChance / largestChance / sum).ToArray();
        NormalizedChances = Array.AsReadOnly(chances);
    }

    public static EnemyCatalog LoadFromJson(string path) => FromJson(File.ReadAllText(path));

    public static EnemyCatalog FromJson(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        try
        {
            var templates = new JsonEnemySaver().Parse(json);
            return new EnemyCatalog(templates.Select(item =>
            {
                var (typeName, parameter) = item switch
                {
                    CArmoredEnemyTemplate armored => (nameof(ArmoredEnemy), (int?)armored.Armor),
                    CHealingEnemyTemplate healing => (nameof(HealingEnemy), healing.HealingPercent),
                    _ => (nameof(Enemy), (int?)null)
                };
                return new EnemyTemplate(item.Name, item.IconName,
                    new BigNumber(item.BaseLife), item.LifeModifier,
                    new BigNumber(item.BaseGold), item.GoldModifier, item.SpawnChance)
                {
                    EnemyTypeName = typeName,
                    TypeParameter = parameter
                };
            }));
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException or FormatException)
        {
            throw new InvalidDataException("Некорректный JSON шаблонов: " + exception.Message, exception);
        }
    }

    public IEnemy CreateEnemy() => CreateEnemy(Random.Shared.NextDouble());

    public IEnemy CreateEnemy(double chance)
    {
        if (!double.IsFinite(chance) || chance < 0 || chance >= 1)
            throw new ArgumentOutOfRangeException(nameof(chance), "Нужно число от 0 включительно до 1 не включительно.");

        double sum = 0;
        int lastPositive = 0;
        for (int i = 0; i < entries.Length; i++)
        {
            if (chances[i] == 0)
                continue;

            lastPositive = i;
            sum += chances[i];
            if (chance < sum)
                return entries[i].CreateEnemy();
        }

        // Округление double может оставить небольшой зазор перед единицей.
        return entries[lastPositive].CreateEnemy();
    }

    // Вызывается после победы, до создания следующего противника.
    public void Advance()
    {
        foreach (Entry entry in entries)
            entry.Advance();
        Stage = Stage + One;
    }

    private sealed class Entry
    {
        private readonly EnemyTemplate template;
        private BigNumber health;
        private BigNumber gold;

        public Entry(EnemyTemplate template)
        {
            this.template = template;
            health = template.BaseLife == Zero ? One : template.BaseLife;
            gold = template.BaseGold;
        }

        public IEnemy CreateEnemy() => template.TypeParameter is int parameter
            ? EnemyFactory.CreateEnemy(template.EnemyTypeName, template.Name, template.IconName, health, gold, parameter)
            : EnemyFactory.CreateEnemy(template.EnemyTypeName, template.Name, template.IconName, health, gold);

        public void Advance()
        {
            health = template.ScaleLife(health);
            gold = template.ScaleGold(gold);
        }
    }
}
