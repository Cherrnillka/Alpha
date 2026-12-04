using System.Text.Json.Serialization;

namespace AlphaBot.Configuration;

public sealed class DevGuildConfig
{
    [JsonPropertyName("guild_id")]
    public ulong GuildId { get; set; }

    [JsonPropertyName("Channels")]
    public DevPingConfig Channels { get; set; } = new();

    [JsonPropertyName("Roles")]
    public DevPingConfig Roles { get; set; } = new();
}
