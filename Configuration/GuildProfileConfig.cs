using System.Text.Json.Serialization;
using Discord;

namespace AlphaBot.Configuration;

/// <summary>
/// Индивидуальный профиль настроек конкретного Discord-сервера (Multi-Guild, C# 14).
/// </summary>
public sealed class GuildProfileConfig
{
    [JsonPropertyName("guild_id")]
    public ulong GuildId { get; set; }

    [JsonPropertyName("MAIN_COLOR")]
    public uint MainColorRaw
    {
        get => field;
        set => field = value > 0xFFFFFF ? 0xFFFFFF : value;
    } = 11495919;

    [JsonPropertyName("PREMIUM_COLOR")]
    public uint PremiumColorRaw
    {
        get => field;
        set => field = value > 0xFFFFFF ? 0xFFFFFF : value;
    } = 16767759;

    [JsonPropertyName("Premium")]
    public List<ulong> PremiumUsers { get; set; } = [];

    [JsonPropertyName("Categories")]
    public MainCategoriesConfig Categories { get; set; } = new();

    [JsonPropertyName("Channels")]
    public MainChannelsConfig Channels { get; set; } = new();

    [JsonPropertyName("Roles")]
    public MainRolesConfig Roles { get; set; } = new();

    [JsonPropertyName("StaffServer")]
    public DevGuildConfig StaffServer { get; set; } = new();

    [JsonPropertyName("Ids")]
    public IdsConfig Ids { get; set; } = new();

    [JsonPropertyName("Links")]
    public LinksConfig Links { get; set; } = new();

    [JsonPropertyName("Emoji")]
    public EmojiConfig Emoji { get; set; } = new();

    [JsonPropertyName("TicketPanel")]
    public TicketPanelConfig TicketPanel { get; set; } = new();

    [JsonIgnore]
    public Color MainColor => new(MainColorRaw);

    [JsonIgnore]
    public Color PremiumColor => new(PremiumColorRaw);

    public Color GetColorForUser(ulong userId) =>
        PremiumUsers.Contains(userId) ? PremiumColor : MainColor;

    public bool IsPremium(ulong userId) => PremiumUsers.Contains(userId);
}
