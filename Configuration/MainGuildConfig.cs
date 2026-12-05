using System.Text.Json.Serialization;

namespace AlphaBot.Configuration;

public sealed class MainGuildConfig
{
    [JsonPropertyName("guild_id")]
    public ulong GuildId { get; set; }

    [JsonPropertyName("Categories")]
    public MainCategoriesConfig Categories { get; set; } = new();

    [JsonPropertyName("Channels")]
    public MainChannelsConfig Channels { get; set; } = new();

    [JsonPropertyName("Roles")]
    public MainRolesConfig Roles { get; set; } = new();
}
