using System.Collections.Concurrent;
using AlphaBot.Configuration;
using Discord;
using Discord.WebSocket;
using SixLabors.Fonts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace AlphaBot.Services;

/// <summary>
/// Мультисерверный генератор баннеров с кэшированием шрифта/шаблонов в RAM и трекингом активности чата в памяти.
/// </summary>
public sealed class BannerService
{
    private readonly DiscordSocketClient _client;
    private readonly SettingsManager _settings;
    private readonly HttpClient _httpClient = new();

    private readonly ConcurrentDictionary<ulong, ConcurrentQueue<(DateTimeOffset Timestamp, ulong AuthorId)>> _recentMessagesByGuild = new();
    private readonly Lock _assetLock = new();
    private FontFamily? _cachedFontFamily;
    private Image<Rgba32>? _cachedBannerTemplate;
    private Image<Rgba32>? _cachedMaskTemplate;
    private bool _maskUsesAlpha;

    public BannerService(DiscordSocketClient client, SettingsManager settings)
    {
        _client = client;
        _settings = settings;
    }

    private static string ResolveResourcePath(string fileName)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Resources", fileName);
        if (File.Exists(path)) return path;

        return Path.Combine(Directory.GetCurrentDirectory(), "Resources", fileName);
    }

    public void RecordMessageActivity(ulong guildId, ulong channelId, ulong authorId)
    {
        var guildCfg = _settings.GetGuildConfig(guildId);
        if (guildCfg.Channels.General == 0 || channelId != guildCfg.Channels.General)
            return;

        var queue = _recentMessagesByGuild.GetOrAdd(guildId, _ => new ConcurrentQueue<(DateTimeOffset, ulong)>());
        var now = DateTimeOffset.UtcNow;
        queue.Enqueue((now, authorId));

        var cutoff = now.AddHours(-1);
        while (queue.TryPeek(out var oldest) && oldest.Timestamp < cutoff)
        {
            queue.TryDequeue(out _);
        }
    }

    private bool EnsureAssetsLoaded()
    {
        if (_cachedFontFamily.HasValue && _cachedBannerTemplate is not null)
            return true;

        lock (_assetLock)
        {
            if (_cachedFontFamily.HasValue && _cachedBannerTemplate is not null)
                return true;

            string bannerPath = ResolveResourcePath("banner.png");
            string fontPath = ResolveResourcePath("Alphatermination.ttf");
            string maskPath = ResolveResourcePath("mask.png");

            if (!File.Exists(bannerPath) || !File.Exists(fontPath))
                return false;

            var fontCollection = new FontCollection();
            _cachedFontFamily = fontCollection.Add(fontPath);
            _cachedBannerTemplate = SixLabors.ImageSharp.Image.Load<Rgba32>(bannerPath);

            if (File.Exists(maskPath))
            {
                var maskImg = SixLabors.ImageSharp.Image.Load<Rgba32>(maskPath);
                maskImg.Mutate(ctx => ctx.Resize(250, 250));
                _maskUsesAlpha = DetectMaskAlphaChannel(maskImg);
                _cachedMaskTemplate = maskImg;
            }

            return true;
        }
    }

    public async Task UpdateAllGuildBannersAsync(CancellationToken ct = default)
    {
        foreach (var guild in _client.Guilds)
        {
            if (ct.IsCancellationRequested) break;
            try
            {
                await UpdateGuildBannerAsync(guild, ct);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[BannerService] Ошибка обновления баннера для сервера {guild.Id}: {ex.Message}");
            }
        }
    }

    public async Task UpdateGuildBannerAsync(SocketGuild guild, CancellationToken ct = default)
    {
        var guildCfg = _settings.GetGuildConfig(guild.Id);
        ulong generalChannelId = guildCfg.Channels.General;
        if (generalChannelId == 0 || guild.GetTextChannel(generalChannelId) is not SocketTextChannel generalChannel)
            return;

        if (!guild.Features.HasFeature(GuildFeature.Banner))
            return;

        if (!EnsureAssetsLoaded())
            return;

        int usersCount = guild.MemberCount;
        int voiceUsers = guild.VoiceChannels.Sum(v => v.ConnectedUsers.Count);

        var oneHourAgo = DateTimeOffset.UtcNow.AddHours(-1);
        List<ulong> recentAuthorIds;

        if (_recentMessagesByGuild.TryGetValue(guild.Id, out var queue))
        {
            while (queue.TryPeek(out var oldest) && oldest.Timestamp < oneHourAgo)
            {
                queue.TryDequeue(out _);
            }
            recentAuthorIds = queue.Where(x => x.Timestamp >= oneHourAgo).Select(x => x.AuthorId).ToList();
        }
        else
        {
            // Fallback только при холодном старте бота (до накопления кэша в памяти)
            var messages = await generalChannel.GetMessagesAsync(limit: 100).FlattenAsync();
            var initQueue = _recentMessagesByGuild.GetOrAdd(guild.Id, _ => new ConcurrentQueue<(DateTimeOffset, ulong)>());
            recentAuthorIds = [];
            foreach (var m in messages.Where(m => m.Timestamp >= oneHourAgo && !m.Author.IsBot).OrderBy(m => m.Timestamp))
            {
                initQueue.Enqueue((m.Timestamp, m.Author.Id));
                recentAuthorIds.Add(m.Author.Id);
            }
        }

        if (recentAuthorIds.Count == 0) return;

        ulong bestUserId = recentAuthorIds
            .GroupBy(id => id)
            .OrderByDescending(g => g.Count())
            .First().Key;

        var bestUser = _client.GetUser(bestUserId);
        if (bestUser is null) return;

        bool isPremium = guildCfg.IsPremium(bestUser.Id);
        string username = bestUser.Username;

        string avatarUrl = bestUser.GetDisplayAvatarUrl(ImageFormat.Png, 256);
        byte[] avatarBytes = await _httpClient.GetByteArrayAsync(avatarUrl, ct);

        byte[] outputBytes = await Task.Run(() =>
        {
            FontFamily family = _cachedFontFamily!.Value;
            Font statsFont = family.CreateFont(150f);

            float userFontSize = Math.Max(1f, MathF.Round(250f - username.Length * 7.4f));
            Font userFont = family.CreateFont(userFontSize);

            var whiteColor = SixLabors.ImageSharp.Color.FromRgb(255, 255, 255);
            var textColor = isPremium
                ? SixLabors.ImageSharp.Color.FromRgb(255, 224, 46)
                : whiteColor;

            Image<Rgba32> bannerImg;
            lock (_assetLock)
            {
                bannerImg = _cachedBannerTemplate!.Clone();
            }

            using (bannerImg)
            using (var avatarImg = SixLabors.ImageSharp.Image.Load<Rgba32>(avatarBytes))
            {
                avatarImg.Mutate(ctx => ctx.Resize(250, 250));

                if (_cachedMaskTemplate is not null)
                {
                    ApplyAlphaMask(avatarImg, _cachedMaskTemplate, _maskUsesAlpha);
                }

                bannerImg.Mutate(ctx =>
                {
                    ctx.DrawText(usersCount.ToString(), statsFont, whiteColor, new PointF(225f, 425f));

                    float voiceX = voiceUsers < 10 ? 225f : 195f;
                    ctx.DrawText(voiceUsers.ToString(), statsFont, whiteColor, new PointF(voiceX, 585f));

                    ctx.DrawText(username, userFont, textColor, new PointF(350f, 950f + username.Length * 4f));
                    ctx.DrawImage(avatarImg, new Point(60, 950), 1f);
                });

                using var ms = new MemoryStream();
                bannerImg.Save(ms, new PngEncoder());
                return ms.ToArray();
            }
        }, ct);

        using var bannerStream = new MemoryStream(outputBytes);
        await guild.ModifyAsync(props => props.Banner = new Discord.Image(bannerStream));
    }

    private static bool DetectMaskAlphaChannel(Image<Rgba32> mask)
    {
        bool useAlphaChannel = false;
        mask.ProcessPixelRows(accessor =>
        {
            for (int y = 0; y < accessor.Height; y++)
            {
                var row = accessor.GetRowSpan(y);
                for (int x = 0; x < row.Length; x++)
                {
                    if (row[x].A < 255)
                    {
                        useAlphaChannel = true;
                        return;
                    }
                }
            }
        });
        return useAlphaChannel;
    }

    private static void ApplyAlphaMask(Image<Rgba32> avatar, Image<Rgba32> mask, bool useAlphaChannel)
    {
        avatar.ProcessPixelRows(mask, (avatarAcc, maskAcc) =>
        {
            for (int y = 0; y < avatarAcc.Height; y++)
            {
                var avatarRow = avatarAcc.GetRowSpan(y);
                var maskRow = maskAcc.GetRowSpan(y);
                for (int x = 0; x < avatarRow.Length; x++)
                {
                    byte maskVal = useAlphaChannel ? maskRow[x].A : maskRow[x].R;
                    avatarRow[x].A = (byte)((avatarRow[x].A * maskVal) / 255);
                }
            }
        });
    }
}
