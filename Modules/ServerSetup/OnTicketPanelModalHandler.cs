using AlphaBot.Configuration;
using Discord.Interactions;

namespace AlphaBot.Modules.ServerSetup;

public sealed partial class ServerSetupModule
{
    [ModalInteraction("modal_setup:ticket_panel")]
    public async Task OnTicketPanelModalAsync(SetupTicketPanelModal modal)
    {
        await DeferMenuUpdateAsync();
        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);
        var panel = cfg.TicketPanel;

        static bool IsReset(string s) => s.Trim().Equals("сброс", StringComparison.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(modal.PanelTitle))
        {
            panel.PanelTitle = IsReset(modal.PanelTitle) ? TicketPanelConfig.DefaultTitle : modal.PanelTitle.Trim();
        }

        if (!string.IsNullOrWhiteSpace(modal.RulesText))
        {
            panel.RulesText = IsReset(modal.RulesText) ? TicketPanelConfig.DefaultRules : modal.RulesText.Trim();
        }

        if (!string.IsNullOrWhiteSpace(modal.PromptText))
        {
            panel.PromptText = IsReset(modal.PromptText) ? TicketPanelConfig.DefaultPrompt : modal.PromptText.Trim();
        }

        if (!string.IsNullOrWhiteSpace(modal.ButtonLabelAndEmoji))
        {
            if (IsReset(modal.ButtonLabelAndEmoji))
            {
                panel.ButtonEmoji = TicketPanelConfig.DefaultButtonEmoji;
                panel.ButtonLabel = TicketPanelConfig.DefaultButtonLabel;
            }
            else
            {
                string rawBtn = modal.ButtonLabelAndEmoji.Trim();
                var parts = rawBtn.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 2 && (parts[0].Length <= 4 || parts[0].StartsWith('<')))
                {
                    panel.ButtonEmoji = parts[0];
                    panel.ButtonLabel = parts[1];
                }
                else
                {
                    panel.ButtonLabel = rawBtn;
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(modal.WelcomeTemplate))
        {
            panel.WelcomeTemplate = IsReset(modal.WelcomeTemplate) ? TicketPanelConfig.DefaultWelcomeTemplate : modal.WelcomeTemplate.Trim();
        }

        await settings.SaveGuildConfigAsync(guildId, cfg);

        if (cfg.Channels.MasterTickets != 0)
        {
            await ticketService.LoadGuildTicketPanelAsync(guildId);
            await RenderSetupTabAsync("style", isUpdate: true, notice: $"✅ Текст панели тикетов сохранён и автоматически обновлён в канале <#{cfg.Channels.MasterTickets}>!");
        }
        else
        {
            await RenderSetupTabAsync("style", isUpdate: true, notice: "✅ Текст панели тикетов сохранён! Привяжите канал MasterTickets во вкладке «1. Каналы» для публикации.");
        }
    }
}
