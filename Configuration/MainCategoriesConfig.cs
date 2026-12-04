using System.Text.Json.Serialization;

namespace AlphaBot.Configuration;

public sealed class MainCategoriesConfig
{
    [JsonPropertyName("MasterTickets")]
    public ulong MasterTickets { get; set; }

    [JsonPropertyName("Audit")]
    public ulong Audit { get; set; }
}
