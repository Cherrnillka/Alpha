namespace AlphaBot.Data.Models;

public sealed class StaffRecord
{
    public ulong GuildId { get; set; }
    public ulong UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Competence { get; set; } = string.Empty;
    public int Age { get; set; }
    public long Exp { get; set; }
    public ulong Vocation { get; set; }
    public string Status { get; set; } = "Оффлайн";
    public string Schedule { get; set; } = string.Empty;
    public ulong Admin { get; set; }
}
