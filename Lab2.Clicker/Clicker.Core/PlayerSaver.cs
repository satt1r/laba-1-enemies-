using System.Text.Json;
using System.Text.Json.Serialization;
using Lab4.Core;

namespace Clicker.Core;

public sealed class PlayerSaver : ISaveList<Player>
{
    private readonly ISaveList<PlayerProgress> serializer =
        new JsonSaveList<PlayerProgress>(new JsonSerializerOptions { WriteIndented = true });

    public void Save(Player player, string path)
    {
        ArgumentNullException.ThrowIfNull(player);
        serializer.Save(new PlayerProgress(player.Gold.ToString(), player.Damage.ToString(),
            player.UpgradeCost.ToString(), player.Level.ToString(), player.AttackInterval,
            player.CooldownUpgradeCost.ToString()), path);
    }

    public Player Load(string path)
    {
        try
        {
            PlayerProgress data = serializer.Load(path);
            return new Player(new BigNumber(data.Gold), new BigNumber(data.Damage),
                new BigNumber(data.UpgradeCost), new BigNumber(data.Level), data.AttackInterval,
                new BigNumber(data.CooldownUpgradeCost));
        }
        catch (Exception exception) when (exception is JsonException or FormatException or ArgumentException)
        {
            throw new InvalidDataException("Некорректный файл прогресса: " + exception.Message, exception);
        }
    }

    private sealed record PlayerProgress(
        [property: JsonRequired] string Gold,
        [property: JsonRequired] string Damage,
        [property: JsonRequired] string UpgradeCost,
        [property: JsonRequired] string Level,
        [property: JsonRequired] double AttackInterval,
        [property: JsonRequired] string CooldownUpgradeCost);
}
