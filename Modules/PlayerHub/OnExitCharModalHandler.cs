using Discord.Interactions;
using Discord.WebSocket;

namespace AlphaBot.Modules.PlayerHub;

public sealed partial class PlayerHubModule
{
    [ModalInteraction("modal_hub:exit_char")]
    public async Task OnExitCharModalAsync(MainOrExitCharModal modal)
    {
        await DeferMenuUpdateAsync();
        ulong guildId = Context.Guild.Id;
        var target = (SocketGuildUser)Context.User;
        var guildCfg = settings.GetGuildConfig(guildId);
        string name = modal.CharName.Trim();

        var allProfiles = await characterRepo.GetUserCharactersAsync(guildId, target.Id);
        var removed = await characterRepo.RemoveAsync(guildId, target.Id, name);
        if (removed is null)
        {
            await RenderHubTabAsync("rp", Context.User.Id, isUpdate: true, notice: $"❌ У вас нет персонажа с именем **{name}**.");
            return;
        }

        if (allProfiles.Count == 1)
        {
            var rpRole = Context.Guild.GetRole(guildCfg.Roles.Roleplayer);
            if (rpRole is not null && target.Roles.Contains(rpRole))
                await target.RemoveRoleAsync(rpRole);

            int day = DateTime.Now.Day;
            bool hasImmunity = target.Roles.Any(r =>
                r.Id == guildCfg.Roles.Staff ||
                r.Id == guildCfg.Roles.AntiRpBlock ||
                r.Id == guildCfg.Roles.SponsorAssistant ||
                r.Id == guildCfg.Roles.SponsorRightHand);

            var blockRole = Context.Guild.GetRole(guildCfg.Roles.RpBlock);
            if (blockRole is not null && !target.Roles.Contains(blockRole) && day != 1 && day != 16 && !hasImmunity)
            {
                await target.AddRoleAsync(blockRole);
                await modRepo.AddBlockedUserAsync(guildId, target.Id, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            }
        }

        await logs.LogExitRpAsync(guildId, name, target, target);
        await RenderHubTabAsync("rp", Context.User.Id, isUpdate: true, notice: $"🚪 Персонаж **{removed.Name}** из **{removed.Au}** выведен из РП.");
    }
}
