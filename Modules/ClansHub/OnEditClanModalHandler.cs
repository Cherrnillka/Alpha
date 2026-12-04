using System.Text.RegularExpressions;
using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.ClansHub;

public sealed partial class ClansHubModule
{
    [ModalInteraction("modal_clan:edit")]
    public async Task OnEditClanModalAsync(CreateOrUpdateClanModal modal)
    {
        await DeferMenuUpdateAsync();
        ulong guildId = Context.Guild.Id;
        var clan = await clanRepo.GetByOwnerAsync(guildId, Context.User.Id);
        if (clan is null)
        {
            await RenderClanDashboardAsync(null, isUpdate: true, forceSystemOverview: true, notice: "❌ У вас нет собственного клана.");
            return;
        }

        string name = Regex.Replace(modal.ClanName.Trim(), @"['""]", "");
        uint rawColor = ParseColor(modal.ClanColor);
        var role = Context.Guild.GetRole(clan.Role);
        if (role is not null)
        {
            await role.ModifyAsync(props =>
            {
                props.Name = name;
                props.Color = new Color(rawColor);
            });
        }

        await clanRepo.UpdateDetailsAsync(guildId, Context.User.Id, name, modal.ClanDescription.Trim(), rawColor);
        await RenderClanDashboardAsync(clan.Role, isUpdate: true, notice: $"✅ Настройки клана <@&{clan.Role}> успешно обновлены!");
    }
}
