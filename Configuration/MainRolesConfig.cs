using System.Text.Json.Serialization;

namespace AlphaBot.Configuration;

public sealed class MainRolesConfig
{
    [JsonPropertyName("Staff")]
    public ulong Staff { get; set; }

    [JsonPropertyName("Moderator")]
    public ulong Moderator { get; set; }

    [JsonPropertyName("Helper")]
    public ulong Helper { get; set; }

    [JsonPropertyName("Anketolog")]
    public ulong Anketolog { get; set; }

    [JsonPropertyName("Master")]
    public ulong Master { get; set; }

    [JsonPropertyName("OnCheking")]
    public ulong OnCheking { get; set; }

    [JsonPropertyName("Roleplayer")]
    public ulong Roleplayer { get; set; }

    [JsonPropertyName("RpBlock")]
    public ulong RpBlock { get; set; }

    [JsonPropertyName("Mute")]
    public ulong Mute { get; set; }

    [JsonPropertyName("AntiRpBlock")]
    public ulong AntiRpBlock { get; set; }

    [JsonPropertyName("RpTrusted")]
    public ulong RpTrusted { get; set; }

    [JsonPropertyName("SponsorAssistant")]
    public ulong SponsorAssistant { get; set; }

    [JsonPropertyName("SponsorRightHand")]
    public ulong SponsorRightHand { get; set; }
}
