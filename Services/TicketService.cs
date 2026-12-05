using System.Text;
using System.Text.RegularExpressions;
using AlphaBot.Configuration;
using AlphaBot.Data.Models;
using AlphaBot.Data.Repositories;
using Discord;
using Discord.WebSocket;

namespace AlphaBot.Services;

public sealed class TicketService(
    DiscordSocketClient client,
    SettingsManager settings,
    TicketRepository ticketRepo,
    LoggingService logs)
{
    public const string MasterTicketButtonId = "master_ticket_create_btn";

    private static IEmote ParseEmoteOrDefault(string raw)
    {
        string clean = string.IsNullOrWhiteSpace(raw) ? "📩" : raw.Trim();
        if (Emote.TryParse(clean, out var customEmote))
            return customEmote;
        return new Emoji(clean);
    }

    public static bool IsStaffForTickets(SocketGuildUser user, GuildProfileConfig cfg)
    {
        if (user.GuildPermissions.Administrator || user.GuildPermissions.ManageChannels || user.GuildPermissions.ManageRoles)
            return true;

        ulong[] staffRoles = [cfg.Roles.Staff, cfg.Roles.Master, cfg.Roles.Moderator, cfg.Roles.RpTrusted];
        return user.Roles.Any(r => r.Id != 0 && staffRoles.Contains(r.Id));
    }

    public async Task LoadAllGuildTicketsAsync()
    {
        foreach (var guild in client.Guilds)
        {
            try
            {
                await LoadGuildTicketPanelAsync(guild.Id);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[TicketService] Ошибка загрузки панели тикетов на сервере {guild.Id}: {ex.Message}");
            }
        }
    }

    public async Task LoadGuildTicketPanelAsync(ulong guildId)
    {
        var guildCfg = settings.GetGuildConfig(guildId);
        ulong channelId = guildCfg.Channels.MasterTickets;
        if (channelId == 0 || client.GetChannel(channelId) is not SocketTextChannel channel)
            return;

        var oldMessages = (await channel.GetMessagesAsync(limit: 50).FlattenAsync()).ToList();
        if (oldMessages.Count > 0)
        {
            var cutoff = DateTimeOffset.UtcNow.AddDays(-14);
            var bulkDeletable = oldMessages.Where(m => m.Timestamp > cutoff).ToList();
            var olderMessages = oldMessages.Where(m => m.Timestamp <= cutoff).ToList();

            if (bulkDeletable.Count > 1)
            {
                try { await channel.DeleteMessagesAsync(bulkDeletable); } catch { /* Ignore */ }
            }
            else if (bulkDeletable.Count == 1)
            {
                try { await bulkDeletable[0].DeleteAsync(); } catch { /* Ignore */ }
            }

            foreach (var msg in olderMessages)
            {
                try { await msg.DeleteAsync(); } catch { /* Ignore */ }
            }
        }

        var panelCfg = guildCfg.TicketPanel;
        var links = guildCfg.Links;
        string boundsText = string.IsNullOrWhiteSpace(links.TicketGuidelines)
            ? "разумных границ."
            : $"[разумных границ.]({links.TicketGuidelines})";

        string formattedRules = panelCfg.RulesText
            .Replace("{bounds}", boundsText)
            .Replace("{rules_link}", boundsText);

        var container = new ContainerBuilder()
            .WithAccentColor(guildCfg.MainColor)
            .WithTextDisplay($"## {panelCfg.PanelTitle}");

        if (!string.IsNullOrWhiteSpace(formattedRules))
        {
            container.WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
                     .WithTextDisplay(formattedRules);
        }

        if (!string.IsNullOrWhiteSpace(panelCfg.PromptText))
        {
            container.WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
                     .WithTextDisplay(panelCfg.PromptText);
        }

        container.WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
            .WithActionRow([
                new ButtonBuilder(
                    panelCfg.ButtonLabel,
                    MasterTicketButtonId,
                    ButtonStyle.Primary,
                    emote: ParseEmoteOrDefault(panelCfg.ButtonEmoji))
            ]);

        var components = new ComponentBuilderV2().WithContainer(container).Build();
        await channel.SendMessageAsync(components: components);
    }

    public async Task<TicketRecord?> GetValidActiveUserTicketAsync(SocketGuild guild, ulong userId)
    {
        var active = await ticketRepo.GetUserActiveTicketAsync(guild.Id, userId);
        if (active is null) return null;

        if (guild.GetTextChannel(active.ChannelId) is not null)
            return active;

        await ticketRepo.CloseTicketAsync(guild.Id, active.Id, client.CurrentUser.Id, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), "Канал тикета был удалён вручную");
        return null;
    }

    public async Task<List<TicketRecord>> GetValidActiveGuildTicketsAsync(SocketGuild guild)
    {
        var allActive = await ticketRepo.GetActiveTicketsAsync(guild.Id);
        var valid = new List<TicketRecord>();

        foreach (var t in allActive)
        {
            if (guild.GetTextChannel(t.ChannelId) is not null)
            {
                valid.Add(t);
            }
            else
            {
                await ticketRepo.CloseTicketAsync(guild.Id, t.Id, client.CurrentUser.Id, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), "Канал тикета был удалён вручную");
            }
        }

        return valid;
    }

    public static MessageComponent BuildTicketCardComponents(
        TicketRecord ticket,
        GuildProfileConfig cfg,
        string? notice = null)
    {
        var container = new ContainerBuilder()
            .WithAccentColor(cfg.GetColorForUser(ticket.CreatorId));

        if (!string.IsNullOrWhiteSpace(notice))
        {
            container.WithTextDisplay($"> 🔔 **{notice}**")
                     .WithSeparator(SeparatorSpacingSize.Small, isDivider: true);
        }

        string statusIcon = ticket.Status switch
        {
            "Открыт" => "🟢 Открыт (ожидает Мастера)",
            "В работе" => "🟡 В работе",
            "Закрыт" => "🔴 Закрыт",
            _ => $"🔵 {ticket.Status}"
        };

        string claimedText = ticket.ClaimedBy.HasValue && ticket.ClaimedBy.Value != 0
            ? $"<@{ticket.ClaimedBy.Value}>"
            : "`не назначен`";

        string linksBlock = string.IsNullOrWhiteSpace(ticket.Links)
            ? "*Не указаны*"
            : ticket.Links;

        container.WithTextDisplay(
            $"## 📩 Тикет #{ticket.Id} — {ticket.Topic}\n" +
            $"• **Автор обращения:** <@{ticket.CreatorId}> (`{ticket.CreatorId}`)\n" +
            $"• **Статус:** {statusIcon}\n" +
            $"• **Ответственный Мастер:** {claimedText}\n" +
            $"• **Создан:** <t:{ticket.CreatedAt}:f>")
            .WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
            .WithTextDisplay(
                $"### 🔗 Ссылки и материалы:\n{linksBlock}\n\n" +
                $"### 📋 Детали ситуации:\n{ticket.Details}");

        if (!string.IsNullOrWhiteSpace(cfg.TicketPanel.WelcomeTemplate))
        {
            container.WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
                     .WithTextDisplay($"> 💬 {cfg.TicketPanel.WelcomeTemplate}");
        }

        bool isClosed = ticket.ClosedAt.HasValue;
        string claimBtnLabel = ticket.ClaimedBy.HasValue && ticket.ClaimedBy.Value != 0
            ? "Сменить / Освободить"
            : "Взять тикет";

        container.WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
            .WithActionRow([
                new ButtonBuilder("Изменить запрос", "ticket_act:edit", ButtonStyle.Secondary, emote: new Emoji("✏️"), isDisabled: isClosed),
                new ButtonBuilder(claimBtnLabel, "ticket_act:claim", ButtonStyle.Success, emote: new Emoji("🛡️"), isDisabled: isClosed),
                new ButtonBuilder("Позвать в тикет", "ticket_act:ping", ButtonStyle.Primary, emote: new Emoji("🔔"), isDisabled: isClosed),
                new ButtonBuilder("Закрыть тикет", "ticket_act:close", ButtonStyle.Danger, emote: new Emoji("🔒"), isDisabled: isClosed)
            ])
            .WithActionRow([
                new ButtonBuilder("Добавить участника", "ticket_act:add_user", ButtonStyle.Secondary, emote: new Emoji("➕"), isDisabled: isClosed),
                new ButtonBuilder("Убрать участника", "ticket_act:remove_user", ButtonStyle.Secondary, emote: new Emoji("➖"), isDisabled: isClosed),
                new ButtonBuilder("Статус / Название", "ticket_act:status_rename", ButtonStyle.Secondary, emote: new Emoji("🏷️"), isDisabled: isClosed)
            ]);

        return new ComponentBuilderV2().WithContainer(container).Build();
    }

    public async Task<TicketRecord> CreateTicketFromRequestAsync(
        SocketGuild guild,
        SocketUser creator,
        string topic,
        string links,
        string details)
    {
        var guildCfg = settings.GetGuildConfig(guild.Id);
        int ticketId = await ticketRepo.GetNextTicketIdAsync(guild.Id);

        string cleanUsername = Regex.Replace(creator.Username.ToLowerInvariant(), @"[^a-zа-я0-9_-]", "");
        if (string.IsNullOrWhiteSpace(cleanUsername)) cleanUsername = creator.Id.ToString();
        string channelName = $"тикет-{ticketId}-{cleanUsername}";

        var allowMemberPerms = new OverwritePermissions(
            viewChannel: PermValue.Allow,
            sendMessages: PermValue.Allow,
            readMessageHistory: PermValue.Allow,
            attachFiles: PermValue.Allow,
            embedLinks: PermValue.Allow);

        var allowStaffPerms = allowMemberPerms.Modify(manageMessages: PermValue.Allow, manageChannel: PermValue.Allow);

        var ticketChannel = await guild.CreateTextChannelAsync(channelName, props =>
        {
            if (guildCfg.Categories.MasterTickets != 0)
            {
                props.CategoryId = guildCfg.Categories.MasterTickets;
            }

            var overwrites = new List<Overwrite>
            {
                new(guild.EveryoneRole.Id, PermissionTarget.Role, new OverwritePermissions(viewChannel: PermValue.Deny)),
                new(creator.Id, PermissionTarget.User, allowMemberPerms)
            };

            ulong[] staffRoleIds = [guildCfg.Roles.Staff, guildCfg.Roles.Master, guildCfg.Roles.RpTrusted];
            foreach (ulong roleId in staffRoleIds.Where(id => id != 0).Distinct())
            {
                if (guild.GetRole(roleId) is not null)
                {
                    overwrites.Add(new(roleId, PermissionTarget.Role, allowStaffPerms));
                }
            }

            props.PermissionOverwrites = overwrites;
        });

        var record = new TicketRecord
        {
            GuildId = guild.Id,
            Id = ticketId,
            ChannelId = ticketChannel.Id,
            CreatorId = creator.Id,
            ClaimedBy = null,
            PanelMessageId = 0,
            Topic = topic.Trim(),
            Links = links.Trim(),
            Details = details.Trim(),
            Status = "Открыт",
            CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        };

        await ticketRepo.CreateAsync(record);

        var dashboardComponents = BuildTicketCardComponents(record, guildCfg);
        var panelMsg = await ticketChannel.SendMessageAsync(components: dashboardComponents);

        record.PanelMessageId = panelMsg.Id;
        await ticketRepo.UpdatePanelMessageIdAsync(guild.Id, record.Id, panelMsg.Id);

        await logs.LogTicketCreatedAsync(guild.Id, record);
        return record;
    }

    public async Task RefreshTicketCardInChannelAsync(SocketTextChannel channel, TicketRecord ticket, string? notice = null)
    {
        var cfg = settings.GetGuildConfig(channel.Guild.Id);
        var components = BuildTicketCardComponents(ticket, cfg, notice);

        if (ticket.PanelMessageId != 0)
        {
            try
            {
                if (await channel.GetMessageAsync(ticket.PanelMessageId) is IUserMessage userMsg)
                {
                    await userMsg.ModifyAsync(m =>
                    {
                        m.Components = components;
                        m.Embed = null;
                    });
                    return;
                }
            }
            catch
            {
                // Если исходное сообщение панели не найдено, отправим обновлённую карточку ниже
            }
        }

        var newMsg = await channel.SendMessageAsync(components: components);
        ticket.PanelMessageId = newMsg.Id;
        await ticketRepo.UpdatePanelMessageIdAsync(channel.Guild.Id, ticket.Id, newMsg.Id);
    }

    public async Task CloseTicketChannelAsync(
        SocketTextChannel channel,
        TicketRecord? ticket,
        SocketUser closedBy,
        string resolution)
    {
        ulong guildId = channel.Guild.Id;
        string cleanResolution = string.IsNullOrWhiteSpace(resolution) ? "Закрыто без дополнительного комментария" : resolution.Trim();
        long nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        var sb = new StringBuilder();
        sb.AppendLine($"=== ТРАНРИПТ ТИКЕТА #{ticket?.Id ?? 0} ({channel.Name}) ===");
        if (ticket is not null)
        {
            sb.AppendLine($"Сервер: {channel.Guild.Name} ({guildId})");
            sb.AppendLine($"Автор ID: {ticket.CreatorId}");
            sb.AppendLine($"Ответственный Мастер ID: {(ticket.ClaimedBy.HasValue ? ticket.ClaimedBy.Value.ToString() : "не назначен")}");
            sb.AppendLine($"Тема: {ticket.Topic}");
            sb.AppendLine($"Ссылки: {ticket.Links}");
            sb.AppendLine($"Детали: {ticket.Details}");
        }
        sb.AppendLine($"Закрыл: {closedBy.Username} ({closedBy.Id})");
        sb.AppendLine($"Итог / Причина закрытия: {cleanResolution}");
        sb.AppendLine(new string('-', 60));

        try
        {
            var history = (await channel.GetMessagesAsync(limit: 100).FlattenAsync())
                .OrderBy(m => m.Timestamp)
                .ToList();

            foreach (var msg in history)
            {
                if (string.IsNullOrWhiteSpace(msg.Content) && msg.Attachments.Count == 0)
                    continue;

                string attachments = msg.Attachments.Count > 0
                    ? " [Вложения: " + string.Join(", ", msg.Attachments.Select(a => a.Url)) + "]"
                    : string.Empty;

                sb.AppendLine($"[{msg.Timestamp:yyyy-MM-dd HH:mm:ss}] {msg.Author.Username} ({msg.Author.Id}): {msg.Content}{attachments}");
            }
        }
        catch
        {
            // Ignore transcript fetch errors
        }

        if (ticket is not null)
        {
            ticket.Status = "Закрыт";
            ticket.ClosedBy = closedBy.Id;
            ticket.ClosedAt = nowUnix;
            ticket.Resolution = cleanResolution;

            await ticketRepo.CloseTicketAsync(guildId, ticket.Id, closedBy.Id, nowUnix, cleanResolution);
            await RefreshTicketCardInChannelAsync(channel, ticket, $"Тикет закрыт пользователем {closedBy.Mention}. Итог: {cleanResolution}. Канал удалится через 5 секунд.");
            await logs.LogTicketClosedAsync(guildId, ticket, closedBy, cleanResolution, sb.ToString());

            if (ticket.CreatorId != closedBy.Id)
            {
                try
                {
                    var creatorUser = (IUser?)client.GetUser(ticket.CreatorId) ?? await client.Rest.GetUserAsync(ticket.CreatorId);
                    if (creatorUser is not null)
                    {
                        var dmContainer = new ContainerBuilder()
                            .WithAccentColor(new Color(0xED4245))
                            .WithTextDisplay(
                                $"## 🔒 Ваш Тикет #{ticket.Id} закрыт\n" +
                                $"• **Сервер:** **{channel.Guild.Name}**\n" +
                                $"• **Тема:** {ticket.Topic}\n" +
                                $"• **Закрыл:** {closedBy.Mention}\n" +
                                $"• **Итог / Комментарий:** {cleanResolution}");
                        await creatorUser.SendMessageAsync(text: null, components: new ComponentBuilderV2().WithContainer(dmContainer).Build());
                    }
                }
                catch
                {
                    // Ignore DM closed
                }
            }
        }

        await Task.Delay(TimeSpan.FromSeconds(5));
        try
        {
            await channel.DeleteAsync(new RequestOptions { AuditLogReason = $"Закрытие тикета ({closedBy.Username}): {cleanResolution}" });
        }
        catch
        {
            // Ignore if already deleted
        }
    }
}
