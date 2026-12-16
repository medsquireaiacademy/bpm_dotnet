using beeproperties.admin.webapi.repository.Portal;

namespace beeproperties.admin.webapi.Services;

/// <summary>
/// Periodically promotes due Scheduled announcements to Published and emits Resident notifications.
/// </summary>
public sealed class AnnouncementSchedulerService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AnnouncementSchedulerService> _logger;

    public AnnouncementSchedulerService(
        IServiceScopeFactory scopeFactory,
        ILogger<AnnouncementSchedulerService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));

        // Run an initial sweep right after startup, then every 30 seconds.
        do
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var portalRepo = scope.ServiceProvider.GetRequiredService<IPortalRepository>();
                var published = await portalRepo.PublishDueAnnouncementsAsync(stoppingToken);
                if (published > 0)
                {
                    _logger.LogInformation("AnnouncementSchedulerService auto-published {Count} due announcement(s).", published);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AnnouncementSchedulerService sweep failed.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
