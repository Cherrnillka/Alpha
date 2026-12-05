namespace AlphaBot.Data.Models;

public sealed record DatabaseMetrics(
    int GuildProfilesCount,
    int NrpAccountsCount,
    int CharactersCount,
    int ClansCount,
    int InventoryItemsCount,
    int WarnsCount,
    int TagsCount,
    int StaffCount,
    long FileSizeBytes);
