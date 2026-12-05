using System.Collections.Concurrent;
using AlphaBot.Configuration;
using AlphaBot.Data.Models;
using AlphaBot.Data.Repositories;
using AlphaBot.Services;
using Discord;
using Discord.Interactions;
using Discord.WebSocket;

namespace AlphaBot.Modules.Tickets;

[RequireContext(ContextType.Guild)]
public sealed class TicketHubModule(
    TicketService ticketService,
    TicketRepository ticketRepo,
    SettingsManager settings) : InteractionModuleBase<SocketInteractionContext>
{
    private static readonly ConcurrentDictionary<(ulong GuildId, int TicketId), DateTimeOffset> PingCooldowns = new();

    private static ulong ParseDiscordId(string raw)
    {
        string digits = new(raw.Where(char.IsDigit).ToArray());
        return ulong.TryParse(digits, out ulong id) ? id : 0;
    }

    private async Task UpdateTicketCardInPlaceAsync(SocketTextChannel channel, TicketRecord ticket, string notice)
    {
        var cfg = settings.GetGuildConfig(channel.Guild.Id);
        var components = TicketService.BuildTicketCardComponents(ticket, cfg, notice);

        if (Context.Interaction.HasResponded)
        {
            await ModifyOriginalResponseAsync(m =>
            {
                m.Components = components;
                m.Embed = null;
            });
            return;
        }

        if (Context.Interaction is SocketMessageComponent comp && comp.Message.Id == ticket.PanelMessageId)
        {
            await comp.UpdateAsync(m =>
            {
                m.Components = components;
                m.Embed = null;
            });
            return;
        }

        if (Context.Interaction is SocketModal modal && modal.Message is not null && modal.Message.Id == ticket.PanelMessageId)
        {
            await modal.UpdateAsync(m =>
            {
                m.Components = components;
                m.Embed = null;
            });
            return;
        }

        await DeferAsync(ephemeral: true);

        await ticketService.RefreshTicketCardInChannelAsync(channel, ticket, notice);
    }

    [ComponentInteraction(TicketService.MasterTicketButtonId)]
    public async Task OnCreateTicketButtonClickedAsync()
    {
        await RespondWithModalAsync<CreateTicketRequestModal>("modal_ticket:create");
    }

    [ModalInteraction("modal_ticket:create")]
    public async Task OnCreateTicketModalSubmittedAsync(CreateTicketRequestModal modal)
    {
        // Если у игрока уже есть открытый тикет — обновляем его карточку в существующем канале тикета без создания лишних сообщений
        var existing = await ticketService.GetValidActiveUserTicketAsync(Context.Guild, Context.User.Id);
        if (existing is not null)
        {
            await DeferAsync(ephemeral: true);
            if (Context.Guild.GetTextChannel(existing.ChannelId) is SocketTextChannel existingChan)
            {
                await ticketService.RefreshTicketCardInChannelAsync(existingChan, existing, $"⚠️ Вы попытались создать новый тикет, но у вас уже открыт Тикет #{existing.Id}.");
            }
            return;
        }

        await DeferAsync(ephemeral: true);

        await ticketService.CreateTicketFromRequestAsync(
            Context.Guild,
            Context.User,
            modal.Topic,
            modal.Links,
            modal.Details);
    }

    [ComponentInteraction("ticket_act:*")]
    public async Task OnTicketActionButtonAsync(string action)
    {
        if (Context.Channel is not SocketTextChannel textChannel)
            return;

        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);
        var caller = (SocketGuildUser)Context.User;
        bool isStaff = TicketService.IsStaffForTickets(caller, cfg);

        var ticket = await ticketRepo.GetByChannelAsync(guildId, textChannel.Id);
        if (ticket is null)
            return;

        switch (action)
        {
            case "edit":
            {
                if (caller.Id != ticket.CreatorId && !isStaff)
                {
                    await UpdateTicketCardInPlaceAsync(textChannel, ticket, "❌ Изменить текст заявки может только её автор или сотрудник Персонала.");
                    return;
                }
                await RespondWithModalAsync<CreateTicketRequestModal>("modal_ticket:edit");
                break;
            }

            case "claim":
            {
                if (!isStaff)
                {
                    await UpdateTicketCardInPlaceAsync(textChannel, ticket, "❌ Взять тикет в работу может только Мастер или сотрудник Персонала.");
                    return;
                }

                string notice;
                if (ticket.ClaimedBy == caller.Id)
                {
                    ticket.ClaimedBy = null;
                    ticket.Status = "Открыт";
                    await ticketRepo.SetClaimedByAsync(guildId, ticket.Id, null, "Открыт");
                    notice = $"Мастер {caller.Mention} освободил тикет. Обращение снова ожидает назначения.";
                }
                else
                {
                    ticket.ClaimedBy = caller.Id;
                    ticket.Status = "В работе";
                    await ticketRepo.SetClaimedByAsync(guildId, ticket.Id, caller.Id, "В работе");
                    notice = $"За тикет взялся Мастер {caller.Mention}!";
                }

                await UpdateTicketCardInPlaceAsync(textChannel, ticket, notice);
                break;
            }

            case "ping":
            {
                var cdKey = (guildId, ticket.Id);
                var now = DateTimeOffset.UtcNow;
                if (!isStaff && PingCooldowns.TryGetValue(cdKey, out var nextAllowed) && nextAllowed > now)
                {
                    int remMin = (int)Math.Ceiling((nextAllowed - now).TotalMinutes);
                    await UpdateTicketCardInPlaceAsync(textChannel, ticket, $"⏳ Позвать Мастера повторно можно будет через `{remMin}` мин.");
                    return;
                }

                PingCooldowns[cdKey] = now.AddMinutes(15);

                if (isStaff && caller.Id != ticket.CreatorId)
                {
                    var pingContainer = new ContainerBuilder().WithAccentColor(cfg.MainColor).WithTextDisplay($"🔔 <@{ticket.CreatorId}>, Мастер {caller.Mention} ожидает вашего ответа в **Тикете #{ticket.Id}**!");
                    await textChannel.SendMessageAsync(components: new ComponentBuilderV2().WithContainer(pingContainer).Build());
                    await UpdateTicketCardInPlaceAsync(textChannel, ticket, $"Автор тикета <@{ticket.CreatorId}> упомянут в канале.");
                }
                else
                {
                    string targetMention = ticket.ClaimedBy.HasValue && ticket.ClaimedBy.Value != 0
                        ? $"<@{ticket.ClaimedBy.Value}>"
                        : cfg.Roles.Master != 0
                            ? $"<@&{cfg.Roles.Master}>"
                            : cfg.Roles.Staff != 0
                                ? $"<@&{cfg.Roles.Staff}>"
                                : "Мастера";

                    var pingContainer = new ContainerBuilder().WithAccentColor(cfg.MainColor).WithTextDisplay($"🔔 {targetMention}, автор обращения {caller.Mention} ожидает ответа в **Тикете #{ticket.Id}**!");
                    await textChannel.SendMessageAsync(components: new ComponentBuilderV2().WithContainer(pingContainer).Build());
                    await UpdateTicketCardInPlaceAsync(textChannel, ticket, "Уведомление для Мастера отправлено в канал.");
                }
                break;
            }

            case "add_user":
            {
                if (!isStaff)
                {
                    await UpdateTicketCardInPlaceAsync(textChannel, ticket, "❌ Добавлять участников в тикет может только Персонал.");
                    return;
                }
                await RespondWithModalAsync<TicketMemberTargetModal>("modal_ticket:add_user");
                break;
            }

            case "remove_user":
            {
                if (!isStaff)
                {
                    await UpdateTicketCardInPlaceAsync(textChannel, ticket, "❌ Удалять участников из тикета может только Персонал.");
                    return;
                }
                await RespondWithModalAsync<TicketMemberTargetModal>("modal_ticket:remove_user");
                break;
            }

            case "status_rename":
            {
                if (!isStaff)
                {
                    await UpdateTicketCardInPlaceAsync(textChannel, ticket, "❌ Менять статус и название тикета может только Персонал.");
                    return;
                }
                await RespondWithModalAsync<TicketStatusRenameModal>("modal_ticket:status_rename");
                break;
            }

            case "close":
            {
                if (!isStaff && caller.Id != ticket.CreatorId)
                {
                    await UpdateTicketCardInPlaceAsync(textChannel, ticket, "❌ Закрыть тикет может только сотрудник Персонала или автор обращения.");
                    return;
                }
                await RespondWithModalAsync<CloseTicketModal>("modal_ticket:close");
                break;
            }
        }
    }

    [ModalInteraction("modal_ticket:edit")]
    public async Task OnEditTicketModalAsync(CreateTicketRequestModal modal)
    {
        if (Context.Channel is not SocketTextChannel textChannel)
            return;

        ulong guildId = Context.Guild.Id;
        var ticket = await ticketRepo.GetByChannelAsync(guildId, textChannel.Id);
        if (ticket is null)
            return;

        ticket.Topic = modal.Topic.Trim();
        ticket.Links = modal.Links.Trim();
        ticket.Details = modal.Details.Trim();

        await ticketRepo.UpdateRequestContentAsync(guildId, ticket.Id, ticket.Topic, ticket.Links, ticket.Details);
        await UpdateTicketCardInPlaceAsync(textChannel, ticket, $"✅ Заявка обновлена пользователем {Context.User.Mention}.");
    }

    [ModalInteraction("modal_ticket:add_user")]
    public async Task OnAddUserToTicketModalAsync(TicketMemberTargetModal modal)
    {
        if (Context.Channel is not SocketTextChannel textChannel)
            return;

        var ticket = await ticketRepo.GetByChannelAsync(Context.Guild.Id, textChannel.Id);
        if (ticket is null)
            return;

        ulong targetId = ParseDiscordId(modal.UserId);
        var targetMember = Context.Guild.GetUser(targetId);
        if (targetId == 0 || targetMember is null)
        {
            await UpdateTicketCardInPlaceAsync(textChannel, ticket, "❌ Пользователь с таким ID не найден на сервере.");
            return;
        }

        var perms = new OverwritePermissions(
            viewChannel: PermValue.Allow,
            sendMessages: PermValue.Allow,
            readMessageHistory: PermValue.Allow,
            attachFiles: PermValue.Allow,
            embedLinks: PermValue.Allow);

        await textChannel.AddPermissionOverwriteAsync(targetMember, perms);
        await UpdateTicketCardInPlaceAsync(textChannel, ticket, $"✅ В тикет добавлен участник {targetMember.Mention}.");
    }

    [ModalInteraction("modal_ticket:remove_user")]
    public async Task OnRemoveUserFromTicketModalAsync(TicketMemberTargetModal modal)
    {
        if (Context.Channel is not SocketTextChannel textChannel)
            return;

        var ticket = await ticketRepo.GetByChannelAsync(Context.Guild.Id, textChannel.Id);
        if (ticket is null)
            return;

        ulong targetId = ParseDiscordId(modal.UserId);
        var targetMember = Context.Guild.GetUser(targetId);
        if (targetId == 0 || targetMember is null)
        {
            await UpdateTicketCardInPlaceAsync(textChannel, ticket, "❌ Пользователь с таким ID не найден на сервере.");
            return;
        }

        if (targetId == ticket.CreatorId)
        {
            await UpdateTicketCardInPlaceAsync(textChannel, ticket, "❌ Нельзя удалить автора тикета из его собственного обращения.");
            return;
        }

        await textChannel.RemovePermissionOverwriteAsync(targetMember);
        await UpdateTicketCardInPlaceAsync(textChannel, ticket, $"👢 Участник {targetMember.Mention} убран из канала тикета.");
    }

    [ModalInteraction("modal_ticket:status_rename")]
    public async Task OnStatusRenameTicketModalAsync(TicketStatusRenameModal modal)
    {
        if (Context.Channel is not SocketTextChannel textChannel)
            return;

        ulong guildId = Context.Guild.Id;
        var ticket = await ticketRepo.GetByChannelAsync(guildId, textChannel.Id);
        if (ticket is null)
            return;

        var changes = new List<string>();

        if (!string.IsNullOrWhiteSpace(modal.Status))
        {
            ticket.Status = modal.Status.Trim();
            await ticketRepo.UpdateStatusAsync(guildId, ticket.Id, ticket.Status);
            changes.Add($"Статус: `{ticket.Status}`");
        }

        if (!string.IsNullOrWhiteSpace(modal.ChannelName))
        {
            string newName = modal.ChannelName.Trim();
            await textChannel.ModifyAsync(p => p.Name = newName);
            changes.Add($"Канал: `{newName}`");
        }

        if (changes.Count == 0)
        {
            await UpdateTicketCardInPlaceAsync(textChannel, ticket, "ℹ️ Вы не указали ни нового статуса, ни нового названия канала.");
            return;
        }

        string summary = string.Join(" • ", changes);
        await UpdateTicketCardInPlaceAsync(textChannel, ticket, $"✅ Обновлено Мастером {Context.User.Mention}: {summary}");
    }

    [ModalInteraction("modal_ticket:close")]
    public async Task OnCloseTicketModalAsync(CloseTicketModal modal)
    {
        if (Context.Channel is not SocketTextChannel textChannel)
            return;

        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);
        var caller = (SocketGuildUser)Context.User;
        bool isStaff = TicketService.IsStaffForTickets(caller, cfg);

        var ticket = await ticketRepo.GetByChannelAsync(guildId, textChannel.Id);
        if (ticket is not null && !isStaff && caller.Id != ticket.CreatorId)
        {
            await UpdateTicketCardInPlaceAsync(textChannel, ticket, "❌ У вас нет прав для закрытия этого тикета.");
            return;
        }

        await DeferAsync(ephemeral: true);

        await ticketService.CloseTicketChannelAsync(textChannel, ticket, Context.User, modal.Resolution);
    }
}
