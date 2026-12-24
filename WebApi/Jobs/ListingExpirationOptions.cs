namespace WebApi.Jobs;

public class ListingExpirationOptions
{
    public const string SectionName = "ListingExpiration";

    public bool Enabled { get; set; }
    public int LifetimeDays { get; set; } = 90;

    /// <summary>Quartz cron expression; every day at 03:00 by default.</summary>
    public string Cron { get; set; } = "0 0 3 * * ?";
}
