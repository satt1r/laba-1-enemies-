using System.Text.Json.Serialization;

namespace Lab4.Core;

public abstract class CEnemyTemplate
{
    [JsonRequired] public string Name { get; set; } = "";
    [JsonRequired] public string IconName { get; set; } = "";

    // Храним все цифры из JSON, включая значения за пределами Int64.
    [JsonRequired, JsonConverter(typeof(UnsignedIntegerConverter))]
    public string BaseLife { get; set; } = "100";

    [JsonRequired, JsonConverter(typeof(UnsignedIntegerConverter))]
    public string BaseGold { get; set; } = "10";

    [JsonRequired] public decimal LifeModifier { get; set; } = 1;
    [JsonRequired] public decimal GoldModifier { get; set; } = 1;
    [JsonRequired] public double SpawnChance { get; set; } = 50;
}

public sealed class CNormalEnemyTemplate : CEnemyTemplate { }

public sealed class CArmoredEnemyTemplate : CEnemyTemplate
{
    [JsonRequired] public int Armor { get; set; }
}

public sealed class CHealingEnemyTemplate : CEnemyTemplate
{
    [JsonRequired] public int HealingPercent { get; set; }
}
