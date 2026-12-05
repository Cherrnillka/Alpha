using Discord.Interactions;

namespace AlphaBot.Modules.ClansHub;

public sealed partial class ClansHubModule
{
    [ModalInteraction("modal_clan:kick")]
    public async Task OnKickClanModalAsync(ClanMemberTargetModal modal)
    {
        ulong guildId = Context.Guild.Id;
        ulong targetId = ParseDiscordId(modal.UserId);
        var clan = await clanRepo.GetByOwnerAsync(guildId, Context.User.Id);
        if (clan is null || targetId == 0 || targetId == Context.User.Id || !clan.Party.Contains($"{targetId},"))
        {
            await RenderClanDashboardAsync(null, isUpdate: true, notice: "❌ Этот пользователь не найден в составе вашего клана.");
            return;
        }

        string newParty = clan.Party.Replace($"{targetId},", "");
        await clanRepo.RemoveMemberAsync(guildId, clan.Role, targetId, newParty);
        var role = Context.Guild.GetRole(clan.Role);
        var member = Context.Guild.GetUser(targetId);
        if (role is not null && member is not null)
            await member.RemoveRoleAsync(role);

        await RenderClanDashboardAsync(clan.Role, isUpdate: true, notice: $"👢 Пользователь <@{targetId}> исключён из клана <@&{clan.Role}>.");
    }
}
