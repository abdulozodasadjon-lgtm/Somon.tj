using Domain.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Quartz;
using WebApi.Jobs;

namespace WebApi.Tests;

public class ListingExpirationJobTests
{
    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Fact]
    public async Task Execute_DeactivatesListingsOlderThanLifetime()
    {
        var products = new Mock<IProductRepo>();
        var job = new ListingExpirationJob(
            products.Object,
            Options.Create(new ListingExpirationOptions { LifetimeDays = 30 }),
            new FixedTime(new DateTimeOffset(2026, 1, 31, 0, 0, 0, TimeSpan.Zero)),
            NullLogger<ListingExpirationJob>.Instance);

        await job.Execute(Mock.Of<IJobExecutionContext>(), CancellationToken.None);

        products.Verify(
            p => p.DeactivateCreatedBefore(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), CancellationToken.None),
            Times.Once);
    }
}
