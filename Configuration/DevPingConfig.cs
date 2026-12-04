using System.Text.Json.Serialization;

namespace AlphaBot.Configuration;

public sealed class DevPingConfig
{
    [JsonPropertyName("ModeratorPing")]
    public ulong ModeratorPing { get; set; }

    [JsonPropertyName("HelperPing")]
    public ulong HelperPing { get; set; }

    [JsonPropertyName("AnketologPing")]
    public ulong AnketologPing { get; set; }

    [JsonPropertyName("MasterPing")]
    public ulong MasterPing { get; set; }
}
