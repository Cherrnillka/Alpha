namespace AlphaBot.Data.Models;

public sealed record UserCrossGuildDossier(
    ulong UserId,
    List<NrpAccount> NrpAccounts,
    List<CharacterRecord> Characters,
    List<ClanRecord> OwnedClans,
    List<WarnRecord> Warns);
