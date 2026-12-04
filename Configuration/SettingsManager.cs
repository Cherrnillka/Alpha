using System.Collections.Concurrent;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AlphaBot.Data.Repositories;

namespace AlphaBot.Configuration;

/// <summary>
/// Мультисерверный менеджер конфигураций.
/// Хранит и кэширует настройки каждого Discord-сервера изолированно в таблице guild_settings (SQLite),
/// а также поддерживает импорт базового шаблона из Resources/CONFIG.json.
/// </summary>
public sealed class SettingsManager
{
    private readonly string _resourcesDir;
    private readonly string _configPath;
    private readonly ConcurrentDictionary<ulong, GuildProfileConfig> _guildConfigs = new();
    private GuildSettingsRepository? _repo;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public BotSettings Global { get; private set; } = new();

    public SettingsManager(string? baseDirectory = null)
    {
        string root = baseDirectory ?? AppContext.BaseDirectory;
        if (!Directory.Exists(Path.Combine(root, "Resources")) &&
            Directory.Exists(Path.Combine(Directory.GetCurrentDirectory(), "Resources")))
        {
            root = Directory.GetCurrentDirectory();
        }

        _resourcesDir = Path.Combine(root, "Resources");
        _configPath = Path.Combine(_resourcesDir, "CONFIG.json");
    }

    public void AttachRepository(GuildSettingsRepository repo)
    {
        _repo = repo;
    }

    public BotSettings LoadGlobalSettings()
    {
        if (!File.Exists(_configPath))
        {
            Global = new BotSettings();
            return Global;
        }

        string json = File.ReadAllText(_configPath, Encoding.UTF8);
        var loaded = JsonSerializer.Deserialize<BotSettings>(json, JsonOptions) ?? new BotSettings();

        // Если загружен старый односерверный CONFIG.json, автоматически переносим его в DefaultGuildTemplate
        if (loaded.LegacyGuilds is not null && loaded.LegacyGuilds.MainGuild.GuildId != 0)
        {
            var main = loaded.LegacyGuilds.MainGuild;
            loaded.DefaultGuildTemplate = new GuildProfileConfig
            {
                GuildId = main.GuildId,
                MainColorRaw = loaded.LegacyMainColor ?? 11495919,
                PremiumColorRaw = loaded.LegacyPremiumColor ?? 16767759,
                PremiumUsers = loaded.LegacyPremium ?? new List<ulong>(),
                Categories = main.Categories,
                Channels = main.Channels,
                Roles = main.Roles,
                StaffServer = loaded.LegacyGuilds.DevGuild,
                Ids = loaded.LegacyIds ?? new IdsConfig(),
                Links = loaded.LegacyLinks ?? new LinksConfig(),
                Emoji = loaded.LegacyEmoji ?? new EmojiConfig()
            };

            if (loaded.DefaultGuildTemplate.Ids.DeveloperUser != 0 &&
                !loaded.GlobalDevelopers.Contains(loaded.DefaultGuildTemplate.Ids.DeveloperUser))
            {
                loaded.GlobalDevelopers.Add(loaded.DefaultGuildTemplate.Ids.DeveloperUser);
            }
        }

        Global = loaded;
        return Global;
    }

    public async Task InitializeGuildConfigsFromDbAsync()
    {
        if (_repo is null) return;

        var allStored = await _repo.GetAllGuildSettingsAsync();
        foreach (var (guildId, json) in allStored)
        {
            var parsed = JsonSerializer.Deserialize<GuildProfileConfig>(json, JsonOptions);
            if (parsed is not null)
            {
                parsed.GuildId = guildId;
                _guildConfigs[guildId] = parsed;
            }
        }

        // Если в CONFIG.json задан стартовый сервер, которого еще нет в БД, регистрируем его
        ulong seedGuildId = Global.DefaultGuildTemplate.GuildId;
        if (seedGuildId != 0 && !_guildConfigs.ContainsKey(seedGuildId))
        {
            _guildConfigs[seedGuildId] = CloneProfile(Global.DefaultGuildTemplate, seedGuildId);
            await SaveGuildConfigAsync(seedGuildId);
        }
    }

    public GuildProfileConfig GetGuildConfig(ulong guildId)
    {
        return _guildConfigs.GetOrAdd(guildId, id => CloneProfile(Global.DefaultGuildTemplate, id));
    }

    public IReadOnlyCollection<GuildProfileConfig> GetAllLoadedGuildConfigs() =>
        _guildConfigs.Values.ToList();

    public async Task SaveGuildConfigAsync(ulong guildId, GuildProfileConfig? updated = null)
    {
        if (updated is not null)
        {
            updated.GuildId = guildId;
            _guildConfigs[guildId] = updated;
        }

        var profile = GetGuildConfig(guildId);
        if (_repo is not null)
        {
            string json = JsonSerializer.Serialize(profile, JsonOptions);
            await _repo.UpsertGuildSettingsAsync(guildId, json);
        }
    }

    public async Task SaveGlobalSettingsFileAsync(BotSettings? settings = null)
    {
        if (settings is not null)
            Global = settings;

        Directory.CreateDirectory(_resourcesDir);
        string json = JsonSerializer.Serialize(Global, JsonOptions) + Environment.NewLine;
        await File.WriteAllTextAsync(_configPath, json, new UTF8Encoding(false));
    }

    public bool IsDeveloper(ulong userId, ulong guildId)
    {
        if (Global.GlobalDevelopers.Contains(userId))
            return true;

        var guildCfg = GetGuildConfig(guildId);
        return guildCfg.Ids.DeveloperUser == userId;
    }

    private static GuildProfileConfig CloneProfile(GuildProfileConfig template, ulong newGuildId)
    {
        string json = JsonSerializer.Serialize(template, JsonOptions);
        var copy = JsonSerializer.Deserialize<GuildProfileConfig>(json, JsonOptions) ?? new GuildProfileConfig();
        copy.GuildId = newGuildId;
        return copy;
    }
}
