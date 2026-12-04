using System.Text.Json.Serialization;

namespace AlphaBot.Configuration;

public sealed class IdsConfig
{
    [JsonPropertyName("BlockAlertChannel")]
    public ulong BlockAlertChannel { get; set; }

    [JsonPropertyName("BlockAlertRole1")]
    public ulong BlockAlertRole1 { get; set; }

    [JsonPropertyName("BlockAlertRole2")]
    public ulong BlockAlertRole2 { get; set; }

    [JsonPropertyName("CharacterIndexChannel")]
    public ulong CharacterIndexChannel { get; set; }

    [JsonPropertyName("DeveloperUser")]
    public ulong DeveloperUser { get; set; }

    [JsonPropertyName("KeywordGameChannel")]
    public ulong KeywordGameChannel { get; set; }

    [JsonPropertyName("KeywordSourceChannel")]
    public ulong KeywordSourceChannel { get; set; }

    [JsonPropertyName("ReactionChannel")]
    public ulong ReactionChannel { get; set; }

    [JsonPropertyName("ReactionMessage")]
    public ulong ReactionMessage { get; set; }

    [JsonPropertyName("ReactionThread")]
    public ulong ReactionThread { get; set; }

    [JsonPropertyName("SecondSlotRole")]
    public ulong SecondSlotRole { get; set; }

    [JsonPropertyName("StaffStatisticsChannel")]
    public ulong StaffStatisticsChannel { get; set; }

    [JsonPropertyName("TagModeratorUser")]
    public ulong TagModeratorUser { get; set; }

    [JsonPropertyName("ThirdSlotRole")]
    public ulong ThirdSlotRole { get; set; }

    [JsonPropertyName("ValentineChannel")]
    public ulong ValentineChannel { get; set; }
}
