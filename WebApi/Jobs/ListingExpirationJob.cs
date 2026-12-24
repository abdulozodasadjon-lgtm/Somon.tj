using Domain.Interfaces;
using Microsoft.Extensions.Options;
using Quartz;

namespace WebApi.Jobs;

/// <summary>Hides listings that are older than the configured lifetime.</summary>
[DisallowConcurrentExecution]
public class ListingExpirationJob(
    IProductRepo products,
    IOptions<ListingExpirationOptions> options,
    TimeProvider timeProvider,
    ILogger<ListingExpirationJob> logger) : IJob
{
    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        var cutoff = timeProvider.GetUtcNow().UtcDateTime.AddDays(-options.Value.LifetimeDays);
        var count = await products.DeactivateCreatedBefore(cutoff, cancellationToken);
        logger.LogInformation("Deactivated {Count} listings created before {Cutoff}", count, cutoff);
    }
}
