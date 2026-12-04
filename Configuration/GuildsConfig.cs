using System.Text.Json.Serialization;

namespace AlphaBot.Configuration;

public sealed class GuildsConfig
{
    [JsonPropertyName("MAIN_GUILD")]
    public MainGuildConfig MainGuild { get; set; } = new();

    [JsonPropertyName("DEV_GUILD")]
    public DevGuildConfig DevGuild { get; set; } = new();
}
