using System.Text.Json.Serialization;

namespace AlphaBot.Configuration;

public sealed class LinksConfig
{
    [JsonPropertyName("CrossoverRules")]
    public string CrossoverRules { get; set; } = string.Empty;

    [JsonPropertyName("ProfileForm")]
    public string ProfileForm { get; set; } = string.Empty;

    [JsonPropertyName("CrossoverDetails")]
    public string CrossoverDetails { get; set; } = string.Empty;

    [JsonPropertyName("TicketGuidelines")]
    public string TicketGuidelines { get; set; } = string.Empty;

    [JsonPropertyName("Arrival")]
    public string Arrival { get; set; } = string.Empty;

    [JsonPropertyName("WelcomeGuide1")]
    public string WelcomeGuide1 { get; set; } = string.Empty;

    [JsonPropertyName("WelcomeGuide2")]
    public string WelcomeGuide2 { get; set; } = string.Empty;

    [JsonPropertyName("Door")]
    public string Door { get; set; } = string.Empty;
}
