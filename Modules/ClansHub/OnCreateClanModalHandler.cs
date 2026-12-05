using System.Text.RegularExpressions;
using Discord;
using Discord.Interactions;
using Discord.WebSocket;

namespace AlphaBot.Modules.ClansHub;

public sealed partial class ClansHubModule
{
    [ModalInteraction("modal_clan:create")]
    public async Task OnCreateClanModalAsync(CreateOrUpdateClanModal modal)
    {
        await DeferMenuUpdateAsync();
        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);
        var acc = await nrpRepo.GetAccountAsync(guildId, Context.User.Id);

        if (acc.Money < 2500)
        {
            await RenderClanDashboardAsync(null, isUpdate: true, forceSystemOverview: true, notice: $"❌ Для создания клана требуется 2 500 {cfg.Emoji.Coin}.");
            return;
        }
        if (acc.ClanRole.HasValue || await clanRepo.GetByOwnerAsync(guildId, Context.User.Id) is not null)
        {
            await RenderClanDashboardAsync(null, isUpdate: true, notice: "❌ Вы уже состоите в клане!");
            return;
        }

        string name = Regex.Replace(modal.ClanName.Trim(), @"['""]", "");
        uint rawColor = ParseColor(modal.ClanColor);
        var restRole = await Context.Guild.CreateRoleAsync(name, color: new Color(rawColor), isHoisted: false, isMentionable: true);
        var member = (SocketGuildUser)Context.User;
        await member.AddRoleAsync(restRole);

        await clanRepo.CreateAsync(guildId, name, Context.User.Id, modal.ClanDescription.Trim(), restRole.Id, rawColor);
        await RenderClanDashboardAsync(restRole.Id, isUpdate: true, notice: $"🏰 Клан <@&{restRole.Id}> успешно создан!");
    }
}
