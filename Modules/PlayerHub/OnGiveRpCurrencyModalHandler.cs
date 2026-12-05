using Discord.Interactions;

namespace AlphaBot.Modules.PlayerHub;

public sealed partial class PlayerHubModule
{
    [ModalInteraction("modal_hub:give_rp_curr")]
    public async Task OnGiveRpCurrencyModalAsync(TransferRpCurrencyModal modal)
    {
        ulong guildId = Context.Guild.Id;
        ulong targetId = ParseDiscordId(modal.TargetId);
        if (targetId == 0 || targetId == Context.User.Id || !int.TryParse(modal.Amount, out int amount) || amount <= 0)
        {
            await RenderHubTabAsync("inventory", Context.User.Id, isUpdate: true, notice: "❌ Проверьте ID получателя и количество валюты.");
            return;
        }

        var target = Context.Guild.GetUser(targetId);
        if (target is null)
        {
            await RenderHubTabAsync("inventory", Context.User.Id, isUpdate: true, notice: "❌ Получатель не найден на сервере.");
            return;
        }

        var (ok, err) = await economyRepo.TransferCurrencyAsync(guildId, Context.User.Id, targetId, amount, modal.Currency.Trim());
        if (!ok)
        {
            await RenderHubTabAsync("inventory", Context.User.Id, isUpdate: true, notice: $"❌ {err}");
            return;
        }

        await logs.LogGiveCurrencyAsync(guildId, Context.User, target, amount, modal.Currency.Trim());
        await RenderHubTabAsync("inventory", Context.User.Id, isUpdate: true, notice: $"✅ Вы передали **{amount} {modal.Currency.Trim()}** игроку {target.Mention}!");
    }
}
