using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;

namespace Lab4.Core;

public sealed class EnemyTemplateConverter : JsonConverter<CEnemyTemplate>
{
    public override bool HandleNull => true;

    public override CEnemyTemplate Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var item = document.RootElement;
        if (item.ValueKind != JsonValueKind.Object)
            throw new JsonException("Шаблон противника должен быть объектом.");

        string? kind = nameof(CNormalEnemyTemplate);
        if (item.TryGetProperty("$type", out var tag))
            kind = tag.ValueKind == JsonValueKind.String ? tag.GetString() : null;

        CEnemyTemplate? template = kind switch
        {
            nameof(CNormalEnemyTemplate) => item.Deserialize<CNormalEnemyTemplate>(options),
            nameof(CArmoredEnemyTemplate) => item.Deserialize<CArmoredEnemyTemplate>(options),
            nameof(CHealingEnemyTemplate) => item.Deserialize<CHealingEnemyTemplate>(options),
            _ => throw new JsonException("Неизвестный тип шаблона: " + kind)
        };
        Validate(template);
        return template!;
    }

    public override void Write(Utf8JsonWriter writer, CEnemyTemplate value, JsonSerializerOptions options)
    {
        Validate(value);
        var item = JsonSerializer.SerializeToElement(value, value.GetType(), options);
        writer.WriteStartObject();
        writer.WriteString("$type", value.GetType().Name);
        foreach (var property in item.EnumerateObject())
            property.WriteTo(writer);
        writer.WriteEndObject();
    }

    private static void Validate(CEnemyTemplate? template)
    {
        if (template is null || string.IsNullOrWhiteSpace(template.Name) || string.IsNullOrWhiteSpace(template.IconName))
            throw new JsonException("Укажи имя противника и имя иконки.");
        if (template.LifeModifier < 0 || template.GoldModifier < 0 ||
            !double.IsFinite(template.SpawnChance) || template.SpawnChance < 0)
            throw new JsonException("Модификаторы и вес появления должны быть неотрицательными.");
        if (template is CArmoredEnemyTemplate { Armor: < 0 or > 99 })
            throw new JsonException("Броня должна быть целым числом от 0 до 99.");
        if (template is CHealingEnemyTemplate { HealingPercent: < 1 or > 100 })
            throw new JsonException("Лечение должно быть целым числом от 1 до 100.");
    }
}

public sealed class JsonEnemySaver() : JsonSaveList<List<CEnemyTemplate>>(new JsonSerializerOptions
{
    WriteIndented = true,
    Encoder = JavaScriptEncoder.Create(UnicodeRanges.BasicLatin, UnicodeRanges.Cyrillic),
    Converters = { new EnemyTemplateConverter() }
});

internal sealed class UnsignedIntegerConverter : JsonConverter<string>
{
    public override bool HandleNull => true;

    public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        if (document.RootElement.ValueKind != JsonValueKind.Number)
            throw new JsonException("Здоровье и золото должны быть целыми неотрицательными числами.");
        string value = document.RootElement.GetRawText();
        Validate(value);
        return value;
    }

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
    {
        Validate(value);
        // Лидирующие нули допустимы при вводе, но недопустимы в JSON-числе.
        value = value.TrimStart('0');
        writer.WriteRawValue(value.Length == 0 ? "0" : value);
    }

    private static void Validate(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Any(c => c is < '0' or > '9'))
            throw new JsonException("Здоровье и золото должны быть целыми неотрицательными числами.");
    }
}
