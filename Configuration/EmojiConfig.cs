using System.Text.Json.Serialization;

namespace AlphaBot.Configuration;

public sealed class EmojiConfig
{
    [JsonPropertyName("Coin")]
    public string Coin
    {
        get => field;
        set => field = string.IsNullOrWhiteSpace(value) ? "🪙" : value.Trim();
    } = "🪙";

    [JsonPropertyName("Denied")]
    public string Denied
    {
        get => field;
        set => field = string.IsNullOrWhiteSpace(value) ? "😆" : value.Trim();
    } = "😆";
}
