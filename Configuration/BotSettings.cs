using System.Text.Json.Serialization;

namespace AlphaBot.Configuration;

/// <summary>
/// Глобальный файл настроек бота (Resources/CONFIG.json, C# 14).
/// </summary>
public sealed class BotSettings
{
    [JsonPropertyName("GlobalDevelopers")]
    public List<ulong> GlobalDevelopers { get; set; } = [];

    [JsonPropertyName("DefaultGuildTemplate")]
    public GuildProfileConfig DefaultGuildTemplate { get; set; } = new();

    [JsonPropertyName("MAIN_COLOR")]
    public uint? LegacyMainColor { get; set; }

    [JsonPropertyName("PREMIUM_COLOR")]
    public uint? LegacyPremiumColor { get; set; }

    [JsonPropertyName("Premium")]
    public List<ulong>? LegacyPremium { get; set; }

    [JsonPropertyName("Guilds")]
    public GuildsConfig? LegacyGuilds { get; set; }

    [JsonPropertyName("Ids")]
    public IdsConfig? LegacyIds { get; set; }

    [JsonPropertyName("Links")]
    public LinksConfig? LegacyLinks { get; set; }

    [JsonPropertyName("Emoji")]
    public EmojiConfig? LegacyEmoji { get; set; }
}
