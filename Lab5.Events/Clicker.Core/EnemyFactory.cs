namespace Clicker.Core;

public static class EnemyFactory
{
    private static readonly IReadOnlyDictionary<string, Type> EnemyTypes = typeof(EnemyBase).Assembly
        .GetTypes()
        .Where(type => type.IsPublic && !type.IsAbstract && type.IsSubclassOf(typeof(EnemyBase)))
        .ToDictionary(type => type.Name, StringComparer.Ordinal);

    public static IEnemy CreateEnemy(string typeName, params object[] arguments)
    {
        if (!EnemyTypes.TryGetValue(typeName, out Type? type))
            throw new ArgumentException($"Неизвестный тип противника: {typeName}", nameof(typeName));

        return (IEnemy)Activator.CreateInstance(type, arguments)!;
    }
}
