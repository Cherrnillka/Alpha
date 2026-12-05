using Discord.Interactions;

namespace AlphaBot.Modules.StaffHub;

public sealed partial class StaffHubModule
{
    [ModalInteraction("modal_staff:gm_curr")]
    public async Task OnGmAddCurrencyModalAsync(GmAddCurrencyModal modal)
    {
        ulong guildId = Context.Guild.Id;
        ulong targetId = ParseDiscordId(modal.UserId);
        if (targetId == 0 || !int.TryParse(modal.Amount, out int amount))
        {
            await RenderStaffTabAsync("gm", isUpdate: true, notice: "❌ Проверьте ID игрока и количество валюты.");
            return;
        }

        await economyRepo.ModifyCurrencyAsync(guildId, targetId, amount, modal.Currency.Trim());
        var target = Context.Guild.GetUser(targetId);
        if (target is not null)
            await logs.LogAddCurrencyAsync(guildId, Context.User, target, amount, modal.Currency.Trim());

        await RenderStaffTabAsync("gm", isUpdate: true, notice: $"🪙 РП-кошелёк <@{targetId}> изменён на **{amount} {modal.Currency.Trim()}**.");
    }
}
