namespace BikeMaintenance.Services;

/// <summary>
/// Hosted background service that periodically runs the Reminder Engine.
/// </summary>
public class ReminderBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ReminderBackgroundService> _logger;
    private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(6);

    public ReminderBackgroundService(IServiceScopeFactory scopeFactory, ILogger<ReminderBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Initial short delay so startup migrations/seeding complete first.
        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var evaluator = scope.ServiceProvider.GetRequiredService<IReminderEvaluator>();
                var count = await evaluator.EvaluateAndNotifyAsync(stoppingToken);
                if (count > 0)
                {
                    _logger.LogInformation("ReminderEngine generated {Count} new notification(s).", count);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while running ReminderBackgroundService.");
            }

            await Task.Delay(CheckInterval, stoppingToken);
        }
    }
}
