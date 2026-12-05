using Discord.Interactions;

namespace AlphaBot.Modules.Development;

public sealed partial class DevPanelModule
{
    [ModalInteraction("modal_dev:set_balance")]
    public async Task OnSafeBalanceModalAsync(DevSafeBalanceModal modal)
    {
        if (!IsAuthorizedDeveloper()) return;
        ulong guildId = ParseDiscordId(modal.GuildId);
        if (guildId == 0 || !double.TryParse(modal.Balance.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double balance))
        {
            await RenderDevDashboardAsync("users", isUpdate: true, notice: "❌ Проверьте корректность ID сервера и суммы баланса.");
            return;
        }

        if (modal.UserId.Trim().Equals("все", StringComparison.OrdinalIgnoreCase))
        {
            await nrpRepo.SetEveryoneBalanceAsync(guildId, balance);
            await RenderDevDashboardAsync("users", isUpdate: true, notice: $"✅ На сервере `{guildId}` всем игрокам установлен баланс **{balance}**!");
            return;
        }

        ulong userId = ParseDiscordId(modal.UserId);
        if (userId == 0)
        {
            await RenderDevDashboardAsync("users", isUpdate: true, notice: "❌ Некорректный ID игрока.");
            return;
        }

        await nrpRepo.SetBalanceAsync(guildId, userId, balance);
        await RenderDevDashboardAsync("users", isUpdate: true, notice: $"✅ Баланс игрока <@{userId}> на сервере `{guildId}` установлен на **{balance}**!");
    }
}
