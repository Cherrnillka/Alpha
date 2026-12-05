using System.Text;
using Discord.Interactions;

namespace AlphaBot.Modules.Development;

public sealed partial class DevPanelModule
{
    [ModalInteraction("modal_dev:user_dossier")]
    public async Task OnUserDossierModalAsync(DevUserDossierModal modal)
    {
        if (!IsAuthorizedDeveloper()) return;
        ulong userId = ParseDiscordId(modal.UserId);
        if (userId == 0)
        {
            await RenderDevDashboardAsync("users", isUpdate: true, notice: "❌ Укажите корректный Discord ID пользователя.");
            return;
        }

        var dossier = await devRepo.GetUserDossierAsync(userId);
        var sb = new StringBuilder();
        sb.AppendLine($"📂 **Глобальное досье пользователя <@{userId}> (`{userId}`):**");

        if (dossier.NrpAccounts.Count == 0 && dossier.Characters.Count == 0)
        {
            sb.Append("• В базе данных нет записей об этом пользователе.");
        }
        else
        {
            sb.AppendLine($"• **Аккаунты по серверам ({dossier.NrpAccounts.Count}):**");
            foreach (var acc in dossier.NrpAccounts)
            {
                string gName = client.GetGuild(acc.GuildId)?.Name ?? acc.GuildId.ToString();
                sb.AppendLine($"  — **{gName}**: `{Math.Round(acc.Money, 2)}` монет | Стрик: `{acc.Series}` | Слотов: `{acc.MaxChar}` | Доверие: `{acc.Dover}`");
            }

            if (dossier.Characters.Count > 0)
            {
                sb.AppendLine($"• **Персонажи ({dossier.Characters.Count}):**");
                foreach (var c in dossier.Characters.Take(10))
                {
                    sb.AppendLine($"  — **{c.Name}** (*{c.Au}*) — Сервер `{c.GuildId}`");
                }
            }

            if (dossier.Warns.Count > 0)
            {
                sb.AppendLine($"• **Варны ({dossier.Warns.Count}):**");
                foreach (var w in dossier.Warns)
                {
                    sb.AppendLine($"  — Сервер `{w.GuildId}` — №{w.Id} (`{w.Grade}` балл.): {w.Reason}");
                }
            }
        }

        await RenderDevDashboardAsync("users", isUpdate: true, notice: sb.ToString().TrimEnd());
    }
}
