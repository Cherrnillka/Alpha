namespace AlphaBot.Services;

public sealed class PeriodicCycleService(
    BannerService bannerService,
    StaffStatisticService staffStatisticService)
{
    private CancellationTokenSource? _cts;

    public void Start()
    {
        if (_cts is not null) return;
        _cts = new CancellationTokenSource();
        _ = RunLoopAsync(_cts.Token);
    }

    public void Stop()
    {
        _cts?.Cancel();
        _cts = null;
    }

    private async Task RunLoopAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await bannerService.UpdateAllGuildBannersAsync(ct);
                await staffStatisticService.UpdateAllGuildsAnketsStatisticsAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[PeriodicCycleService] Ошибка цикла: {ex.Message}");
            }

            await timer.WaitForNextTickAsync(ct);
        }
    }
}
