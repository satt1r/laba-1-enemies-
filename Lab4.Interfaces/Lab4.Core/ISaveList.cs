using System.Text.Json;

namespace Lab4.Core;

public interface ISaveList<T>
{
    T Load(string path);
    void Save(T data, string path);
}

public class JsonSaveList<T>(JsonSerializerOptions options) : ISaveList<T>
{
    public T Load(string path) => Parse(File.ReadAllText(path));

    public void Save(T data, string path) => File.WriteAllText(path, Format(data));

    public T Parse(string json) =>
        JsonSerializer.Deserialize<T>(json, options) ?? throw new JsonException("В файле нет данных.");

    public string Format(T data) => JsonSerializer.Serialize(data, options);
}
