using System.Collections.Concurrent;
using AlphaBot.Configuration;
using AlphaBot.Data.Models;
using AlphaBot.Data.Repositories;
using AlphaBot.Modules.Tickets;
using AlphaBot.Services;
using Discord;
using Discord.Interactions;
using Discord.WebSocket;

namespace AlphaBot.Modules.StaffHub;

[RequireContext(ContextType.Guild)]
public sealed partial class StaffHubModule(
    ModerationRepository modRepo,
    InventoryRepository inventoryRepo,
    RpEconomyRepository economyRepo,
    StaffRepository staffRepo,
    NrpRepository nrpRepo,
    AchievementRepository achivRepo,
    TicketRepository ticketRepo,
    TicketService ticketService,
    ForumApplicationService forumAppService,
    SettingsManager settings,
    LoggingService logs,
    RpRatingService rpRating) : InteractionModuleBase<SocketInteractionContext>
{
    private static readonly ConcurrentDictionary<(ulong GuildId, ulong UserId), ulong> SelectedAnketaThreadId = new();
    private static readonly ConcurrentDictionary<(ulong GuildId, ulong UserId), ulong> SelectedTicketChannelId = new();

    private static ulong ParseDiscordId(string raw)
    {
        string digits = new(raw.Where(char.IsDigit).ToArray());
        return ulong.TryParse(digits, out ulong id) ? id : 0;
    }

    private async Task ApplyMenuResponseAsync(MessageComponent components, bool isUpdate)
    {
        if (Context.Interaction.HasResponded)
        {
            await ModifyOriginalResponseAsync(msg =>
            {
                msg.Components = components;
                msg.Embed = null;
            });
        }
        else if (isUpdate && Context.Interaction is SocketMessageComponent comp)
        {
            await comp.UpdateAsync(msg =>
            {
                msg.Components = components;
                msg.Embed = null;
            });
        }
        else if (isUpdate && Context.Interaction is SocketModal modal && modal.Message is not null)
        {
            await modal.UpdateAsync(msg =>
            {
                msg.Components = components;
                msg.Embed = null;
            });
        }
        else
        {
            await RespondAsync(components: components, ephemeral: true);
        }
    }

    private Task DeferMenuUpdateAsync() => DeferAsync(ephemeral: true);

    private static ulong GetThreadOwnerId(SocketThreadChannel t) =>
        t.Owner?.Id ?? ((IThreadChannel)t).OwnerId;

    private SocketThreadChannel? ResolveTargetAnketaThread(SocketForumChannel forum, ulong pendingTagId, bool isAnketolog)
    {
        var key = (Context.Guild.Id, Context.User.Id);
        ulong callerId = Context.User.Id;

        bool CanAccessThread(SocketThreadChannel t) =>
            t.ParentChannel?.Id == forum.Id && !t.IsArchived && (isAnketolog || GetThreadOwnerId(t) == callerId);

        if (SelectedAnketaThreadId.TryGetValue(key, out ulong savedThreadId))
        {
            var savedThread = Context.Guild.GetThreadChannel(savedThreadId);
            if (savedThread is not null && CanAccessThread(savedThread))
                return savedThread;
        }

        if (forumAppService.IsApplicationThread((SocketChannel)Context.Channel, out SocketThreadChannel? currThread, out _) &&
            currThread is not null && CanAccessThread(currThread))
        {
            SelectedAnketaThreadId[key] = currThread.Id;
            return currThread;
        }

        var firstPending = Context.Guild.ThreadChannels
            .Where(CanAccessThread)
            .OrderByDescending(t => t.AppliedTags.Contains(pendingTagId))
            .ThenByDescending(t => t.CreatedAt)
            .FirstOrDefault();

        if (firstPending is not null)
        {
            SelectedAnketaThreadId[key] = firstPending.Id;
        }
        return firstPending;
    }

    private async Task<(TicketRecord? Ticket, SocketTextChannel? Channel)> ResolveTargetTicketAsync()
    {
        var key = (Context.Guild.Id, Context.User.Id);
        if (SelectedTicketChannelId.TryGetValue(key, out ulong savedChanId))
        {
            var t = await ticketRepo.GetByChannelAsync(Context.Guild.Id, savedChanId);
            var ch = Context.Guild.GetTextChannel(savedChanId);
            if (t is not null && !t.ClosedAt.HasValue && ch is not null)
                return (t, ch);
        }

        var currentChanTicket = await ticketRepo.GetByChannelAsync(Context.Guild.Id, Context.Channel.Id);
        if (currentChanTicket is not null && !currentChanTicket.ClosedAt.HasValue && Context.Channel is SocketTextChannel currTextChan)
        {
            SelectedTicketChannelId[key] = currTextChan.Id;
            return (currentChanTicket, currTextChan);
        }

        var activeTickets = await ticketService.GetValidActiveGuildTicketsAsync(Context.Guild);
        var first = activeTickets.FirstOrDefault();
        if (first is not null && Context.Guild.GetTextChannel(first.ChannelId) is SocketTextChannel firstChan)
        {
            SelectedTicketChannelId[key] = firstChan.Id;
            return (first, firstChan);
        }

        return (null, null);
    }

    [SlashCommand("стафф", "Единый пульт Персонала, Модерации, Анкетологов и Гейм-Мастеров на Components V2.")]
    public async Task OpenStaffHubAsync()
    {
        var cfg = settings.GetGuildConfig(Context.Guild.Id);
        var caller = (SocketGuildUser)Context.User;
        bool isAnketolog = ForumApplicationService.IsAnketologOrAdmin(caller, cfg);
        var acc = await nrpRepo.GetAccountAsync(Context.Guild.Id, caller.Id);
        bool isTrusted = acc.Dover == 1 || (cfg.Roles.RpTrusted != 0 && caller.Roles.Any(r => r.Id == cfg.Roles.RpTrusted));

        string initialTab = (!isAnketolog && isTrusted) ? "ankets" : "moderation";

        if (forumAppService.IsApplicationThread((SocketChannel)Context.Channel, out SocketThreadChannel? currThread, out _) && currThread is not null)
        {
            SelectedAnketaThreadId[(Context.Guild.Id, Context.User.Id)] = currThread.Id;
            initialTab = "ankets";
        }
        else if (await ticketRepo.GetByChannelAsync(Context.Guild.Id, Context.Channel.Id) is { ClosedAt: null } currTicket)
        {
            SelectedTicketChannelId[(Context.Guild.Id, Context.User.Id)] = currTicket.ChannelId;
            initialTab = "tickets";
        }

        await RenderStaffTabAsync(initialTab, isUpdate: false);
    }

    [ComponentInteraction("staff_select")]
    public async Task OnStaffTabSelectedAsync(string[] selected)
    {
        string tab = selected.FirstOrDefault() ?? "moderation";
        await RenderStaffTabAsync(tab, isUpdate: true);
    }

    [ComponentInteraction("staff_anketa_pick")]
    public async Task OnAnketaThreadPickedAsync(string[] selected)
    {
        if (ulong.TryParse(selected.FirstOrDefault(), out ulong threadId))
        {
            SelectedAnketaThreadId[(Context.Guild.Id, Context.User.Id)] = threadId;
        }
        await RenderStaffTabAsync("ankets", isUpdate: true, notice: $"Выбрана ветка анкеты <#{threadId}>.");
    }

    [ComponentInteraction("staff_ticket_pick")]
    public async Task OnTicketPickedAsync(string[] selected)
    {
        if (ulong.TryParse(selected.FirstOrDefault(), out ulong chanId))
        {
            SelectedTicketChannelId[(Context.Guild.Id, Context.User.Id)] = chanId;
        }
        await RenderStaffTabAsync("tickets", isUpdate: true, notice: $"Выбран тикет в канале <#{chanId}>.");
    }

    private async Task RenderStaffTabAsync(string tab, bool isUpdate, string? notice = null)
    {
        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);
        var caller = (SocketGuildUser)Context.User;
        var color = cfg.GetColorForUser(Context.User.Id);
        var container = new ContainerBuilder().WithAccentColor(color);

        if (!string.IsNullOrWhiteSpace(notice))
        {
            container.WithTextDisplay($"> 🔔 **{notice}**")
                     .WithSeparator(SeparatorSpacingSize.Small, isDivider: true);
        }

        if (tab == "moderation")
        {
            var blocked = await modRepo.GetAllBlockedUsersAsync(guildId);
            container.WithTextDisplay(
                "## 🛡️ Панель Модерации и Дисциплины\n" +
                "• **Система предупреждений (Варнов):** каждый варн имеет вес в баллах. При достижении `3 баллов` нарушитель автоматически получает перманентный бан.\n" +
                $"• **Пользователей с активным РП-блоком в БД:** `{blocked.Count}` чел.\n" +
                "• Все результаты просмотра, выдачи и снятия варнов отображаются прямо в этом окне.")
                .WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
                .WithActionRow([
                    new ButtonBuilder("Выдать Варн", "staff_act:warn_add", ButtonStyle.Danger, emote: new Emoji("⚠️")),
                    new ButtonBuilder("Просмотр / Снятие Варна", "staff_act:warn_view_del", ButtonStyle.Primary, emote: new Emoji("📋")),
                    new ButtonBuilder("Очистить все РП-блоки", "staff_act:clear_blocked", ButtonStyle.Secondary, emote: new Emoji("🧹"))
                ]);
        }
        else if (tab == "ankets")
        {
            var forum = forumAppService.GetConfiguredForum(Context.Guild);
            if (forum is null)
            {
                container.WithTextDisplay(
                    "## 📝 Проверка Анкет (Форум)\n" +
                    "⚠️ Форум анкет (`RpProfile`) ещё не привязан или не является форумом.\n" +
                    "Откройте **`/настройки`** → вкладка **«1. Каналы»**, выберите слот **«Форум анкет (RpProfile)»** и укажите ваш форумный канал.");
            }
            else
            {
                bool isAnketolog = ForumApplicationService.IsAnketologOrAdmin(caller, cfg);
                var callerAcc = await nrpRepo.GetAccountAsync(guildId, caller.Id);
                bool isTrusted = callerAcc.Dover == 1 || (cfg.Roles.RpTrusted != 0 && caller.Roles.Any(r => r.Id == cfg.Roles.RpTrusted));

                var (pendingId, approvedId, rejectedId) = await forumAppService.EnsureForumStatusTagsAsync(forum);
                var accessibleThreads = Context.Guild.ThreadChannels
                    .Where(t => t.ParentChannel?.Id == forum.Id && !t.IsArchived && (isAnketolog || GetThreadOwnerId(t) == caller.Id))
                    .OrderByDescending(t => t.AppliedTags.Contains(pendingId))
                    .ThenByDescending(t => t.CreatedAt)
                    .Take(25)
                    .ToList();

                var pendingThreads = accessibleThreads
                    .Where(t => t.AppliedTags.Contains(pendingId))
                    .Take(10)
                    .ToList();

                var targetThread = ResolveTargetAnketaThread(forum, pendingId, isAnketolog);

                string pendingList = pendingThreads.Count > 0
                    ? string.Join("\n", pendingThreads.Select(t =>
                        $"• <#{t.Id}> (**{t.Name}**) — Автор: <@{GetThreadOwnerId(t)}>"))
                    : "• Сейчас нет доступных анкет с тегом **«На проверке»**.";

                string modeLine = isAnketolog
                    ? "🛡️ **Режим Анкетолога:** доступны все ветки форума и все статусы (`Принято`, `Отклонено`, `На проверке`)."
                    : isTrusted
                        ? "✅ **Режим Доверенного игрока:** вы можете зарегистрировать только свою собственную анкету, опубликованную в форуме со статусом `На проверке`."
                        : "🔒 **Только просмотр:** у вас нет прав Анкетолога или статуса Доверенного игрока.";

                string selectedInfo;
                if (targetThread is not null)
                {
                    ulong applicantId = GetThreadOwnerId(targetThread);
                    var (usedSlots, maxSlots, applicantTrusted) = await forumAppService.GetApplicantSlotMetricsAsync(guildId, applicantId);
                    string currTag = targetThread.AppliedTags.Contains(approvedId)
                        ? "✅ Принято"
                        : targetThread.AppliedTags.Contains(rejectedId)
                            ? "❌ Отклонено"
                            : targetThread.AppliedTags.Contains(pendingId)
                                ? "⏳ На проверке"
                                : "Без статусного тега";

                    selectedInfo =
                        $"📍 **Выбранная анкета:** <#{targetThread.Id}> (**{targetThread.Name}**)\n" +
                        $"• **Автор:** <@{applicantId}> (`{applicantId}`) | **Текущий тег:** `{currTag}`\n" +
                        $"• **Слоты персонажей автора:** `{usedSlots} / {maxSlots}` | **Доверие:** `{(applicantTrusted ? "Да" : "Нет")}`";
                }
                else
                {
                    selectedInfo = "ℹ️ Нет доступных активных веток анкет в форуме.";
                }

                container.WithTextDisplay(
                    $"## 📝 Проверка Анкет в Форуме <#{forum.Id}>\n" +
                    $"{modeLine}\n\n" +
                    $"{selectedInfo}\n\n" +
                    $"### ⏳ Очередь на проверке ({pendingThreads.Count}):\n{pendingList}");

                if (accessibleThreads.Count > 0)
                {
                    var threadPicker = new SelectMenuBuilder()
                        .WithCustomId("staff_anketa_pick")
                        .WithPlaceholder("📂 Выберите ветку анкеты из форума...");

                    foreach (var t in accessibleThreads)
                    {
                        string statusPrefix = t.AppliedTags.Contains(approvedId)
                            ? "✅ "
                            : t.AppliedTags.Contains(rejectedId)
                                ? "❌ "
                                : "⏳ ";
                        string label = $"{statusPrefix}{t.Name}";
                        if (label.Length > 95) label = label[..95];

                        threadPicker.AddOption(
                            label,
                            t.Id.ToString(),
                            $"ID ветки: {t.Id}",
                            isDefault: targetThread?.Id == t.Id);
                    }

                    container.WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
                             .WithActionRow([threadPicker]);
                }

                bool canApproveTarget = targetThread is not null &&
                    (isAnketolog || (isTrusted && GetThreadOwnerId(targetThread) == caller.Id && targetThread.AppliedTags.Contains(pendingId)));
                bool canStaffManageTarget = targetThread is not null && isAnketolog;

                container.WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
                    .WithActionRow([
                        new ButtonBuilder("Принять анкету", "staff_act:anketa_approve", ButtonStyle.Success, emote: new Emoji("✅"), isDisabled: !canApproveTarget),
                        new ButtonBuilder("Отклонить", "staff_act:anketa_reject", ButtonStyle.Danger, emote: new Emoji("❌"), isDisabled: !canStaffManageTarget),
                        new ButtonBuilder("На проверку", "staff_act:anketa_pending", ButtonStyle.Secondary, emote: new Emoji("⏳"), isDisabled: !canStaffManageTarget),
                        new ButtonBuilder("Синхронизировать теги", "staff_act:anketa_sync", ButtonStyle.Primary, emote: new Emoji("🔄"), isDisabled: !isAnketolog)
                    ]);
            }
        }
        else if (tab == "tickets")
        {
            var activeTickets = await ticketService.GetValidActiveGuildTicketsAsync(Context.Guild);
            var (selectedTicket, _) = await ResolveTargetTicketAsync();

            string activeList = activeTickets.Count > 0
                ? string.Join("\n", activeTickets.Take(10).Select(t =>
                    $"• **#{t.Id}** <#{t.ChannelId}> — <@{t.CreatorId}> | **{t.Topic}** | `{t.Status}` | Мастер: {(t.ClaimedBy.HasValue ? $"<@{t.ClaimedBy.Value}>" : "`нет`")}"))
                : "• На сервере сейчас нет открытых тикетов.";

            string selectedTicketInfo = selectedTicket is not null
                ? $"📍 **Выбранный тикет:** **#{selectedTicket.Id}** (<#{selectedTicket.ChannelId}>) — «{selectedTicket.Topic}»\n" +
                  $"• **Автор:** <@{selectedTicket.CreatorId}> | **Статус:** `{selectedTicket.Status}` | **Мастер:** {(selectedTicket.ClaimedBy.HasValue ? $"<@{selectedTicket.ClaimedBy.Value}>" : "`не назначен`")}"
                : "ℹ️ Нет выбранного активного тикета.";

            container.WithTextDisplay(
                $"## 📩 Управление Тикетами Мастеров (Активных: {activeTickets.Count})\n" +
                $"{selectedTicketInfo}\n\n" +
                $"### 📋 Список открытых обращений:\n{activeList}");

            if (activeTickets.Count > 0)
            {
                var ticketPicker = new SelectMenuBuilder()
                    .WithCustomId("staff_ticket_pick")
                    .WithPlaceholder("📩 Выберите активный тикет для управления...");

                foreach (var t in activeTickets.Take(25))
                {
                    string label = $"Тикет #{t.Id} — {t.Topic}";
                    if (label.Length > 95) label = label[..95];
                    ticketPicker.AddOption(
                        label,
                        t.ChannelId.ToString(),
                        $"Статус: {t.Status}",
                        new Emoji("📩"),
                        isDefault: selectedTicket?.ChannelId == t.ChannelId);
                }

                container.WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
                         .WithActionRow([ticketPicker]);
            }

            bool hasTicket = selectedTicket is not null;
            container.WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
                .WithActionRow([
                    new ButtonBuilder("Взять / Освободить", "staff_act:ticket_claim", ButtonStyle.Success, emote: new Emoji("🛡️"), isDisabled: !hasTicket),
                    new ButtonBuilder("Добавить участника", "staff_act:ticket_add_user", ButtonStyle.Primary, emote: new Emoji("➕"), isDisabled: !hasTicket),
                    new ButtonBuilder("Убрать участника", "staff_act:ticket_remove_user", ButtonStyle.Secondary, emote: new Emoji("➖"), isDisabled: !hasTicket),
                    new ButtonBuilder("Статус / Название", "staff_act:ticket_status_rename", ButtonStyle.Secondary, emote: new Emoji("🏷️"), isDisabled: !hasTicket),
                    new ButtonBuilder("Закрыть тикет", "staff_act:close_ticket", ButtonStyle.Danger, emote: new Emoji("🔒"), isDisabled: !hasTicket)
                ]);
        }
        else if (tab == "gm")
        {
            container.WithTextDisplay(
                "## 🎲 Инструменты Гейм-Мастера и Достижений\n" +
                "• **РП-Экономика и Инвентарь:** выдавайте награды за квесты, начисляйте валюту и предметы игрокам.\n" +
                "• **РП-Локации:** добавляйте ID категорий, в которых бот будет начислять РП-символы и учитывать лайки.\n" +
                "• **Достижения:** создавайте новые достижения сервера, выдавайте или изымайте их у игроков.")
                .WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
                .WithActionRow([
                    new ButtonBuilder("Начислить РП-валюту", "staff_act:gm_curr", ButtonStyle.Success, emote: new Emoji("🪙")),
                    new ButtonBuilder("Выдать РП-предмет", "staff_act:gm_item", ButtonStyle.Primary, emote: new Emoji("🎁")),
                    new ButtonBuilder("Добавить РП-категорию", "staff_act:gm_cat", ButtonStyle.Secondary, emote: new Emoji("📂")),
                    new ButtonBuilder("Достижения (Создать/Выдать)", "staff_act:achiv", ButtonStyle.Secondary, emote: new Emoji("🏆"))
                ]);
        }
        else if (tab == "cards")
        {
            var allStaff = await staffRepo.GetAllAsync(guildId);
            var trustedIds = await nrpRepo.GetTrustedUsersAsync(guildId);

            string staffLines = allStaff.Count > 0
                ? string.Join("\n", allStaff.Select(s =>
                    $"• <@{s.UserId}> — **{s.Name}** ({s.Competence}, <@&{s.Vocation}>) • Статус: `{s.Status}`"))
                : "• Список карточек персонала пока пуст.";

            string trustedLines = trustedIds.Count > 0
                ? string.Join(", ", trustedIds.Take(25).Select(id => $"<@{id}>"))
                : "• Доверенных игроков пока нет (по умолчанию доверие отключено для всех).";

            container.WithTextDisplay(
                $"## 👥 Карточки Персонала ({allStaff.Count})\n" +
                $"{staffLines}\n\n" +
                $"### ✅ Доверенные игроки ({trustedIds.Count}):\n" +
                $"{trustedLines}")
                .WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
                .WithActionRow([
                    new ButtonBuilder("Статус / Доверие", "staff_act:status_trust", ButtonStyle.Primary, emote: new Emoji("🔄")),
                    new ButtonBuilder("Моя карточка стаффа", "staff_act:my_card", ButtonStyle.Secondary, emote: new Emoji("🪪")),
                    new ButtonBuilder("Регистрация / Удаление (Админ)", "staff_act:reg_staff", ButtonStyle.Success, emote: new Emoji("➕"))
                ]);
        }

        var tabSelect = new SelectMenuBuilder()
            .WithCustomId("staff_select")
            .WithPlaceholder("🛡️ Выберите рабочий раздел персонала...")
            .AddOption("Модерация и Предупреждения", "moderation", "Выдача, просмотр и снятие варнов, очистка РП-блоков", new Emoji("🛡️"), isDefault: tab == "moderation")
            .AddOption("Проверка Анкет (Форум)", "ankets", "Выбор анкеты из форума и установка тегов Принято/Отклонено", new Emoji("📝"), isDefault: tab == "ankets")
            .AddOption("Управление Тикетами Мастеров", "tickets", "Список активных тикетов, участники, статусы и закрытие", new Emoji("📩"), isDefault: tab == "tickets")
            .AddOption("Инструменты Гейм-Мастера", "gm", "Выдача РП-валюты, предметов, категорий и достижений", new Emoji("🎲"), isDefault: tab == "gm")
            .AddOption("Карточки Персонала и Доверие", "cards", "Список стаффа, статусы и реестр доверенных игроков", new Emoji("👥"), isDefault: tab == "cards");

        container.WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
            .WithActionRow([tabSelect]);

        var components = new ComponentBuilderV2().WithContainer(container).Build();
        await ApplyMenuResponseAsync(components, isUpdate);
    }

    [ComponentInteraction("staff_act:*")]
    public async Task OnStaffActionAsync(string action)
    {
        var caller = (SocketGuildUser)Context.User;
        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);

        switch (action)
        {
            case "warn_add":
                if (!caller.GuildPermissions.BanMembers)
                {
                    await RenderStaffTabAsync("moderation", isUpdate: true, notice: "Требуется право блокировки участников (BanMembers).");
                    return;
                }
                await RespondWithModalAsync<IssueWarnModal>("modal_staff:warn_add");
                break;

            case "warn_view_del":
                await RespondWithModalAsync<RemoveOrViewWarnModal>("modal_staff:warn_view_del");
                break;

            case "clear_blocked":
            {
                if (!caller.GuildPermissions.ManageRoles)
                {
                    await RenderStaffTabAsync("moderation", isUpdate: true, notice: "Требуется право управления ролями.");
                    return;
                }
                var blockedIds = await modRepo.GetAllBlockedUsersAsync(guildId);
                var blockRole = Context.Guild.GetRole(cfg.Roles.RpBlock);
                int count = 0;
                foreach (ulong uid in blockedIds)
                {
                    var member = Context.Guild.GetUser(uid);
                    if (member is not null && blockRole is not null)
                    {
                        await member.RemoveRoleAsync(blockRole);
                        await modRepo.RemoveBlockedUserAsync(guildId, uid);
                        count++;
                    }
                }
                await RenderStaffTabAsync("moderation", isUpdate: true, notice: $"Очистка завершена! Снята роль «Заблокирован» у {count} участников.");
                break;
            }

            case "anketa_approve":
            {
                bool isAnketolog = ForumApplicationService.IsAnketologOrAdmin(caller, cfg);
                var callerAcc = await nrpRepo.GetAccountAsync(guildId, caller.Id);
                bool isTrusted = callerAcc.Dover == 1 || (cfg.Roles.RpTrusted != 0 && caller.Roles.Any(r => r.Id == cfg.Roles.RpTrusted));

                if (!isAnketolog && !isTrusted)
                {
                    await RenderStaffTabAsync("ankets", isUpdate: true, notice: "❌ Принимать анкеты могут только Анкетологи (или Доверенные игроки для своей собственной анкеты в форуме).");
                    return;
                }
                await RespondWithModalAsync<ApproveForumCharacterModal>("modal_staff:anketa_approve");
                break;
            }

            case "anketa_reject":
                if (!ForumApplicationService.IsAnketologOrAdmin(caller, cfg))
                {
                    await RenderStaffTabAsync("ankets", isUpdate: true, notice: "❌ Отклонять анкеты могут только Анкетологи и Администраторы.");
                    return;
                }
                await RespondWithModalAsync<RejectForumCharacterModal>("modal_staff:anketa_reject");
                break;

            case "anketa_pending":
            {
                if (!ForumApplicationService.IsAnketologOrAdmin(caller, cfg))
                {
                    await RenderStaffTabAsync("ankets", isUpdate: true, notice: "❌ Возвращать анкеты на проверку могут только Анкетологи и Администраторы.");
                    return;
                }
                var forum = forumAppService.GetConfiguredForum(Context.Guild);
                if (forum is null)
                {
                    await RenderStaffTabAsync("ankets", isUpdate: true, notice: "❌ Форум анкет не настроен.");
                    return;
                }
                await DeferMenuUpdateAsync();
                var (pId, _, _) = await forumAppService.EnsureForumStatusTagsAsync(forum);
                var targetThread = ResolveTargetAnketaThread(forum, pId, isAnketolog: true);
                if (targetThread is null)
                {
                    await RenderStaffTabAsync("ankets", isUpdate: true, notice: "❌ Не выбрана ветка анкеты.");
                    return;
                }
                ulong applicantId = GetThreadOwnerId(targetThread);
                string msg = await forumAppService.SetPendingForumApplicationAsync(targetThread, forum, caller, applicantId);
                await RenderStaffTabAsync("ankets", isUpdate: true, notice: msg);
                break;
            }

            case "anketa_sync":
            {
                if (!ForumApplicationService.IsAnketologOrAdmin(caller, cfg))
                {
                    await RenderStaffTabAsync("ankets", isUpdate: true, notice: "❌ Синхронизировать теги могут только Анкетологи и Администраторы.");
                    return;
                }
                var forum = forumAppService.GetConfiguredForum(Context.Guild);
                if (forum is null)
                {
                    await RenderStaffTabAsync("ankets", isUpdate: true, notice: "❌ Форум анкет не настроен в /настройки.");
                    return;
                }
                await DeferMenuUpdateAsync();
                var (pId, aId, rId) = await forumAppService.EnsureForumStatusTagsAsync(forum);
                await RenderStaffTabAsync("ankets", isUpdate: true, notice: $"✅ Теги форума синхронизированы: ⏳ На проверке ({pId}), ✅ Принято ({aId}), ❌ Отклонено ({rId}).");
                break;
            }

            case "ticket_claim":
            {
                if (!TicketService.IsStaffForTickets(caller, cfg))
                {
                    await RenderStaffTabAsync("tickets", isUpdate: true, notice: "❌ У вас нет прав Мастера для управления тикетами.");
                    return;
                }
                var (ticket, chan) = await ResolveTargetTicketAsync();
                if (ticket is null || chan is null)
                {
                    await RenderStaffTabAsync("tickets", isUpdate: true, notice: "❌ Активный тикет не найден.");
                    return;
                }

                string notice;
                if (ticket.ClaimedBy == caller.Id)
                {
                    ticket.ClaimedBy = null;
                    ticket.Status = "Открыт";
                    await ticketRepo.SetClaimedByAsync(guildId, ticket.Id, null, "Открыт");
                    notice = $"Вы освободили Тикет #{ticket.Id}.";
                }
                else
                {
                    ticket.ClaimedBy = caller.Id;
                    ticket.Status = "В работе";
                    await ticketRepo.SetClaimedByAsync(guildId, ticket.Id, caller.Id, "В работе");
                    notice = $"Вы взяли Тикет #{ticket.Id} в работу!";
                }

                await ticketService.RefreshTicketCardInChannelAsync(chan, ticket, $"Статус обновлён Мастером {caller.Mention}.");
                await RenderStaffTabAsync("tickets", isUpdate: true, notice: $"✅ {notice}");
                break;
            }

            case "ticket_add_user":
                if (!TicketService.IsStaffForTickets(caller, cfg))
                {
                    await RenderStaffTabAsync("tickets", isUpdate: true, notice: "❌ У вас нет прав для управления тикетами.");
                    return;
                }
                await RespondWithModalAsync<TicketMemberTargetModal>("modal_staff:ticket_add_user");
                break;

            case "ticket_remove_user":
                if (!TicketService.IsStaffForTickets(caller, cfg))
                {
                    await RenderStaffTabAsync("tickets", isUpdate: true, notice: "❌ У вас нет прав для управления тикетами.");
                    return;
                }
                await RespondWithModalAsync<TicketMemberTargetModal>("modal_staff:ticket_remove_user");
                break;

            case "ticket_status_rename":
                if (!TicketService.IsStaffForTickets(caller, cfg))
                {
                    await RenderStaffTabAsync("tickets", isUpdate: true, notice: "❌ У вас нет прав для управления тикетами.");
                    return;
                }
                await RespondWithModalAsync<TicketStatusRenameModal>("modal_staff:ticket_status_rename");
                break;

            case "close_ticket":
            {
                if (!TicketService.IsStaffForTickets(caller, cfg))
                {
                    await RenderStaffTabAsync("tickets", isUpdate: true, notice: "❌ У вас нет прав для закрытия тикетов.");
                    return;
                }
                var (ticket, chan) = await ResolveTargetTicketAsync();
                if (ticket is null && (Context.Channel is not SocketTextChannel textChannel || textChannel.CategoryId != cfg.Categories.MasterTickets))
                {
                    await RenderStaffTabAsync("tickets", isUpdate: true, notice: "❌ Нет выбранного активного тикета для закрытия!");
                    return;
                }
                await RespondWithModalAsync<CloseTicketModal>("modal_staff:ticket_close");
                break;
            }

            case "gm_curr":
                if (!caller.GuildPermissions.ManageRoles)
                {
                    await RenderStaffTabAsync("gm", isUpdate: true, notice: "Требуется право управления ролями.");
                    return;
                }
                await RespondWithModalAsync<GmAddCurrencyModal>("modal_staff:gm_curr");
                break;

            case "gm_item":
                if (!caller.GuildPermissions.ManageRoles)
                {
                    await RenderStaffTabAsync("gm", isUpdate: true, notice: "Требуется право управления ролями.");
                    return;
                }
                await RespondWithModalAsync<GmAddItemModal>("modal_staff:gm_item");
                break;

            case "gm_cat":
                if (!caller.GuildPermissions.ManageRoles)
                {
                    await RenderStaffTabAsync("gm", isUpdate: true, notice: "Требуется право управления ролями.");
                    return;
                }
                await RespondWithModalAsync<GmAddRpCategoryModal>("modal_staff:gm_cat");
                break;

            case "achiv":
                if (!caller.GuildPermissions.Administrator)
                {
                    await RenderStaffTabAsync("gm", isUpdate: true, notice: "Управление достижениями доступно Администраторам.");
                    return;
                }
                await RespondWithModalAsync<CreateOrGrantAchivModal>("modal_staff:achiv");
                break;

            case "status_trust":
            {
                bool isStaffMember = await staffRepo.GetAsync(guildId, caller.Id) is not null;
                if (!ForumApplicationService.IsAnketologOrAdmin(caller, cfg) && !isStaffMember)
                {
                    await RenderStaffTabAsync("cards", isUpdate: true, notice: "❌ Управление статусом стаффа и доверием доступно только Персоналу и Администраторам.");
                    return;
                }
                await RespondWithModalAsync<StaffStatusOrTrustModal>("modal_staff:status_trust");
                break;
            }

            case "my_card":
            {
                var card = await staffRepo.GetAsync(guildId, Context.User.Id);
                if (card is null)
                {
                    await RenderStaffTabAsync("cards", isUpdate: true, notice: "У вас пока нет зарегистрированной карточки персонала.");
                    return;
                }
                string info = $"Карточка {Context.User.Mention}: **{card.Name}** ({card.Age} лет) • Должность: **{card.Competence}** (<@&{card.Vocation}>) • Статус: `{card.Status}` • Расписание: `{card.Schedule}` • Описание: *{card.Description}*";
                await RenderStaffTabAsync("cards", isUpdate: true, notice: info);
                break;
            }

            case "reg_staff":
                if (!caller.GuildPermissions.Administrator)
                {
                    await RenderStaffTabAsync("cards", isUpdate: true, notice: "Регистрация персонала доступна только Администраторам.");
                    return;
                }
                await RespondWithModalAsync<RegisterStaffModal>("modal_staff:reg_staff");
                break;
        }
    }
}
