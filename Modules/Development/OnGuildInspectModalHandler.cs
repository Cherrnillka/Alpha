using Discord.Interactions;

namespace AlphaBot.Modules.Development;

public sealed partial class DevPanelModule
{
    [ModalInteraction("modal_dev:guild_inspect")]
    public async Task OnGuildInspectModalAsync(DevGuildInspectModal modal)
    {
        if (!IsAuthorizedDeveloper()) return;
        ulong guildId = ParseDiscordId(modal.GuildId);
        var guild = client.GetGuild(guildId);
        if (guild is null)
        {
            await RenderDevDashboardAsync("guilds", isUpdate: true, notice: $"❌ Бот не состоит на сервере с ID `{guildId}`.");
            return;
        }

        if (modal.Action.Trim().Equals("покинуть", StringComparison.OrdinalIgnoreCase))
        {
            string gName = guild.Name;
            await guild.LeaveAsync();
            await RenderDevDashboardAsync("guilds", isUpdate: true, notice: $"🚪 Бот покинул сервер **{gName}** (`{guildId}`).");
            return;
        }

        var (nrpUsers, chars, clans, warns, tags) = await devRepo.GetGuildSummaryAsync(guildId);
        var cfg = settings.GetGuildConfig(guildId);

        string summary =
            $"🔍 **Сводка сервера {guild.Name} (`{guild.Id}`):**\n" +
            $"• **Участников:** `{guild.MemberCount}` | **Владелец:** <@{guild.OwnerId}> (`{guild.OwnerId}`)\n" +
            $"• **Уровень буста:** `{guild.PremiumTier}` (`{guild.PremiumSubscriptionCount}` бустов)\n" +
            $"• **Записей в БД:** Игроков НРП: `{nrpUsers}` | Персонажей: `{chars}` | Кланов: `{clans}` | Варнов: `{warns}` | Тегов: `{tags}`\n" +
            $"• **Премиум-пользователей:** `{cfg.PremiumUsers.Count}` | Валюта: {cfg.Emoji.Coin}";

        await RenderDevDashboardAsync("guilds", isUpdate: true, notice: summary);
    }
}
