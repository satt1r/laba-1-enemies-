namespace Lab4.Core;

public sealed class CEnemyTemplateList
{
    private readonly ISaveList<List<CEnemyTemplate>> serializer = new JsonEnemySaver();
    private List<CEnemyTemplate> enemies = [];

    public void AddEnemy(CEnemyTemplate enemy) => enemies.Add(enemy);
    public CEnemyTemplate? GetEnemyByName(string name) => enemies.FirstOrDefault(e => e.Name == name);
    public CEnemyTemplate GetEnemyByIndex(int id) => enemies[id];
    public void DeleteEnemyByIndex(int id) => enemies.RemoveAt(id);
    public List<string> GetListOfEnemyNames() => enemies.Select(e => e.Name).ToList();

    public void SaveToJson(string path) => serializer.Save(enemies, path);
    public void LoadFromJson(string path) => enemies = serializer.Load(path);
}
