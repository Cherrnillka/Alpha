using System.Text.Json.Serialization;

namespace AlphaBot.Configuration;

public sealed class MainChannelsConfig
{
    [JsonPropertyName("General")]
    public ulong General { get; set; }

    [JsonPropertyName("Offtop")]
    public ulong Offtop { get; set; }

    [JsonPropertyName("RpProfile")]
    public ulong RpProfile { get; set; }

    [JsonPropertyName("RpProfileCringe")]
    public ulong RpProfileCringe { get; set; }

    [JsonPropertyName("RpGeneral")]
    public ulong RpGeneral { get; set; }

    [JsonPropertyName("RegisteredCharacter")]
    public ulong RegisteredCharacter { get; set; }

    [JsonPropertyName("Commands")]
    public ulong Commands { get; set; }

    [JsonPropertyName("Changelog")]
    public ulong Changelog { get; set; }

    [JsonPropertyName("ModerationLogs")]
    public ulong ModerationLogs { get; set; }

    [JsonPropertyName("RpLogs")]
    public ulong RpLogs { get; set; }

    [JsonPropertyName("CharacterLogs")]
    public ulong CharacterLogs { get; set; }

    [JsonPropertyName("StaffMembers")]
    public ulong StaffMembers { get; set; }

    [JsonPropertyName("MasterTickets")]
    public ulong MasterTickets { get; set; }
}
