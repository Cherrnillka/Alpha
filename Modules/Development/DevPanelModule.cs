using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using AlphaBot.Configuration;
using AlphaBot.Data.Repositories;
using AlphaBot.EventHandlers;
using Discord;
using Discord.Interactions;
using Discord.WebSocket;

namespace AlphaBot.Modules.Development;

/// <summary>
/// Закрытый Центр Управления Разработчика (доступен по команде /дев ТОЛЬКО для ID 1028041181478780948).
/// Все ответы и результаты модальных окон отображаются непосредственно внутри самой панели.
/// </summary>
[CommandContextType(InteractionContextType.BotDm, InteractionContextType.PrivateChannel, InteractionContextType.Guild)]
public sealed partial class DevPanelModule(
    DiscordSocketClient client,
    InteractionService interactions,
    DeveloperQueryRepository devRepo,
    NrpRepository nrpRepo,
    ModerationRepository modRepo,
    SettingsManager settings) : InteractionModuleBase<SocketInteractionContext>
{
    private bool IsAuthorizedDeveloper() => Context.User.Id == OnReadyHandler.RootDeveloperId;

    private static ulong ParseDiscordId(string raw)
    {
        string digits = new(raw.Where(char.IsDigit).ToArray());
        return ulong.TryParse(digits, out ulong id) ? id : 0;
    }

    private async Task RenderDevDashboardAsync(string tab, bool isUpdate, string? notice = null)
    {
        var components = await BuildDevDashboardComponentsAsync(client, devRepo, settings, tab, notice);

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

    [SlashCommand("дев", "Эксклюзивная панель управления ботом (Только для разработчика).")]
    public async Task OpenDevPanelAsync()
    {
        if (!IsAuthorizedDeveloper())
        {
            var deniedContainer = new ContainerBuilder().WithAccentColor(Color.Red).WithTextDisplay("## ⛔ Доступ запрещён\nЭта панель доступна только разработчику бота.");
            await RespondAsync(components: new ComponentBuilderV2().WithContainer(deniedContainer).Build(), ephemeral: true);
            return;
        }

        await RenderDevDashboardAsync("telemetry", isUpdate: false);
    }

    [ComponentInteraction("dev_tab:*")]
    public async Task SwitchDevTabAsync(string tab)
    {
        if (!IsAuthorizedDeveloper()) return;
        await RenderDevDashboardAsync(tab, isUpdate: true);
    }

    public static async Task<MessageComponent> BuildDevDashboardComponentsAsync(
        DiscordSocketClient client,
        DeveloperQueryRepository devRepo,
        SettingsManager settings,
        string tab = "telemetry",
        string? notice = null)
    {
        var container = new ContainerBuilder().WithAccentColor(new Color(0x5865F2));

        if (!string.IsNullOrWhiteSpace(notice))
        {
            container.WithTextDisplay($"> 🔔 **{notice}**")
                     .WithSeparator(SeparatorSpacingSize.Small, isDivider: true);
        }

        if (tab == "telemetry")
        {
            using var proc = Process.GetCurrentProcess();
            double ramMb = Math.Round(proc.WorkingSet64 / (1024.0 * 1024.0), 2);
            double gcMb = Math.Round(GC.GetTotalMemory(false) / (1024.0 * 1024.0), 2);
            TimeSpan uptime = DateTime.Now - proc.StartTime;
            double cpuSec = Math.Round(proc.TotalProcessorTime.TotalSeconds, 1);
            int threads = proc.Threads.Count;

            int guildCount = client.Guilds.Count;
            int totalMembers = client.Guilds.Sum(g => g.MemberCount);
            int voiceOnline = client.Guilds.Sum(g => g.VoiceChannels.Sum(v => v.ConnectedUsers.Count));

            var dbStats = await devRepo.GetDatabaseMetricsAsync();
            double dbSizeKb = Math.Round(dbStats.FileSizeBytes / 1024.0, 1);

            container.WithTextDisplay(
                "## 🖥️ Центр Управления и Телеметрии AlphaBot (/дев)\n" +
                $"• **Разработчик:** <@{OnReadyHandler.RootDeveloperId}> (`{OnReadyHandler.RootDeveloperId}`)\n" +
                $"• **Аптайм:** `{uptime.Days}д {uptime.Hours}ч {uptime.Minutes}м {uptime.Seconds}с` | **Пинг шлюза:** `{client.Latency} мс`\n" +
                $"• **Память (Working Set / GC Heap):** `{ramMb} МБ` / `{gcMb} МБ`\n" +
                $"• **Процессорное время (CPU) / Потоки:** `{cpuSec} с` / `{threads}` потоков\n" +
                $"• **Платформа:** `{RuntimeInformation.FrameworkDescription}` ({RuntimeInformation.OSArchitecture})\n\n" +
                "### 🌐 Сеть Серверов (Multi-Guild):\n" +
                $"• **Подключено серверов:** `{guildCount}` | **Суммарно участников:** `{totalMembers}` | **В голосовых каналах:** `{voiceOnline}`\n\n" +
                $"### 🗄️ Состояние базы данных (`xcore.db` — `{dbSizeKb} КБ`):\n" +
                $"• Профилей серверов: `{dbStats.GuildProfilesCount}` | Аккаунтов НРП: `{dbStats.NrpAccountsCount}`\n" +
                $"• Персонажей РП: `{dbStats.CharactersCount}` | Кланов: `{dbStats.ClansCount}` | Предметов: `{dbStats.InventoryItemsCount}`\n" +
                $"• Активных варнов: `{dbStats.WarnsCount}` | Тегов: `{dbStats.TagsCount}` | Карточек стаффа: `{dbStats.StaffCount}`");
        }
        else if (tab == "guilds")
        {
            var sb = new StringBuilder();
            sb.AppendLine($"## 🌐 Подключённые Серверы ({client.Guilds.Count})");

            foreach (var g in client.Guilds.OrderByDescending(x => x.MemberCount).Take(15))
            {
                var cfg = settings.GetGuildConfig(g.Id);
                sb.AppendLine($"• **{g.Name}** (`{g.Id}`) — 👤 `{g.MemberCount}` участн. | Овнер: `{g.OwnerId}` | Премиум: `{cfg.PremiumUsers.Count}`");
            }

            container.WithTextDisplay(sb.ToString())
                .WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
                .WithActionRow([
                    new ButtonBuilder("Инспекция / Выход с сервера", "dev_act:guild_inspect", ButtonStyle.Primary, emote: new Emoji("🔍"))
                ]);
        }
        else if (tab == "users")
        {
            container.WithTextDisplay(
                "## 👤 Безопасное Управление Игроками (Без ручного SQL)\n" +
                "Все операции выполняются через параметризованные транзакции без риска повредить базу данных:\n\n" +
                "• **🔍 Глобальное Досье Игрока:** просмотр балансов, персонажей, кланов и варнов пользователя сразу по всем серверам.\n" +
                "• **💰 Управление Балансом:** точная установка баланса одному игроку или всему серверу по ID.\n" +
                "• **🔓 Управление Привилегиями:** выдача/снятие статуса Premium, изменение лимита слотов персонажей и полная амнистия (снятие всех варнов и РП-блока).")
                .WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
                .WithActionRow([
                    new ButtonBuilder("Глобальное Досье по ID", "dev_act:user_dossier", ButtonStyle.Primary, emote: new Emoji("🔍")),
                    new ButtonBuilder("Установить Баланс НРП", "dev_act:set_balance", ButtonStyle.Success, emote: new Emoji("💰")),
                    new ButtonBuilder("Premium / Слоты / Амнистия", "dev_act:privileges", ButtonStyle.Secondary, emote: new Emoji("🔓"))
                ]);
        }
        else if (tab == "database")
        {
            var dbStats = await devRepo.GetDatabaseMetricsAsync();
            double dbSizeKb = Math.Round(dbStats.FileSizeBytes / 1024.0, 1);

            container.WithTextDisplay(
                "## 🗄️ Обслуживание Базы Данных и Системы\n" +
                $"• **Размер файла `xcore.db`:** `{dbSizeKb} КБ` (режим `WAL`)\n" +
                "• **📦 Выгрузка Бэкапа:** создаёт консистентный снимок базы данных и отправляет файл `.db` разработчику в ЛС.\n" +
                "• **🧹 Оптимизация (`VACUUM`):** сбрасывает WAL-журнал и сжимает пустое пространство в SQLite.\n" +
                "• **🔄 Синхронизация:** перезагружает настройки и перерегистрирует команды на всех серверах.")
                .WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
                .WithActionRow([
                    new ButtonBuilder("Скачать бэкап xcore.db", "dev_act:backup_db", ButtonStyle.Success, emote: new Emoji("📦")),
                    new ButtonBuilder("Оптимизировать БД (VACUUM)", "dev_act:vacuum_db", ButtonStyle.Primary, emote: new Emoji("🧹")),
                    new ButtonBuilder("Пересинхронизировать команды", "dev_act:resync", ButtonStyle.Secondary, emote: new Emoji("🔄"))
                ]);
        }

        container.WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
            .WithActionRow([
                new ButtonBuilder("Телеметрия", "dev_tab:telemetry", tab == "telemetry" ? ButtonStyle.Primary : ButtonStyle.Secondary, emote: new Emoji("📊")),
                new ButtonBuilder("Серверы", "dev_tab:guilds", tab == "guilds" ? ButtonStyle.Primary : ButtonStyle.Secondary, emote: new Emoji("🌐")),
                new ButtonBuilder("Игроки", "dev_tab:users", tab == "users" ? ButtonStyle.Primary : ButtonStyle.Secondary, emote: new Emoji("👤")),
                new ButtonBuilder("База данных", "dev_tab:database", tab == "database" ? ButtonStyle.Primary : ButtonStyle.Secondary, emote: new Emoji("🗄️"))
            ]);

        return new ComponentBuilderV2().WithContainer(container).Build();
    }

    [ComponentInteraction("dev_act:*")]
    public async Task OnDevActionAsync(string action)
    {
        if (!IsAuthorizedDeveloper()) return;

        switch (action)
        {
            case "guild_inspect":
                await RespondWithModalAsync<DevGuildInspectModal>("modal_dev:guild_inspect");
                break;
            case "user_dossier":
                await RespondWithModalAsync<DevUserDossierModal>("modal_dev:user_dossier");
                break;
            case "set_balance":
                await RespondWithModalAsync<DevSafeBalanceModal>("modal_dev:set_balance");
                break;
            case "privileges":
                await RespondWithModalAsync<DevSafePrivilegesModal>("modal_dev:privileges");
                break;
            case "backup_db":
            {
                await DeferAsync(ephemeral: true);

                string backupPath = await devRepo.CreateSafeBackupCopyAsync();
                try
                {
                    var devUser = await client.Rest.GetUserAsync(OnReadyHandler.RootDeveloperId);
                    if (devUser is not null)
                    {
                        var dm = await devUser.CreateDMChannelAsync();
                        string fileName = Path.GetFileName(backupPath);
                        var backupContainer = new ContainerBuilder()
                            .WithAccentColor(new Color(0x57F287))
                            .WithTextDisplay($"## 📦 Горячий бэкап базы данных `xcore.db`\n• **Создан:** `{DateTime.Now:yyyy-MM-dd HH:mm:ss}`")
                            .WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
                            .WithFile(new UnfurledMediaItemProperties($"attachment://{fileName}"));
                        await dm.SendFileAsync(backupPath, text: null, components: new ComponentBuilderV2().WithContainer(backupContainer).Build());
                    }
                    await RenderDevDashboardAsync("database", isUpdate: true, notice: "📦 Горячий бэкап базы данных xcore.db успешно выгружен вам в ЛС!");
                }
                finally
                {
                    if (File.Exists(backupPath)) File.Delete(backupPath);
                }
                break;
            }
            case "vacuum_db":
            {
                await devRepo.OptimizeDatabaseAsync();
                GC.Collect();
                await RenderDevDashboardAsync("database", isUpdate: true, notice: "База данных успешно сжата (VACUUM + WAL Checkpoint) и память очищена!");
                break;
            }
            case "resync":
            {
                await DeferAsync(ephemeral: true);

                settings.LoadGlobalSettings();
                await settings.InitializeGuildConfigsFromDbAsync();

                var guildModules = interactions.Modules
                    .Where(m => m.Name != nameof(DevPanelModule))
                    .ToArray();

                foreach (var g in client.Guilds)
                {
                    await interactions.AddModulesToGuildAsync(g.Id, deleteMissing: true, guildModules);
                }

                var devModules = interactions.Modules
                    .Where(m => m.Name == nameof(DevPanelModule))
                    .ToArray();

                await interactions.AddModulesGloballyAsync(deleteMissing: true, devModules);

                await RenderDevDashboardAsync("database", isUpdate: true, notice: $"Конфигурации и команды успешно пересинхронизированы для {client.Guilds.Count} серверов!");
                break;
            }
        }
    }
}
