namespace STOMS.API.Models.RequestModel;

public class DashboardUserWorkloadRequest
{
    /// <summary>
    /// Preset range: Today, This Week, This Month, Last 3 Months.
    /// If provided, it takes precedence over From/To.
    /// </summary>
    public string? Range { get; set; }

    /// <summary>Custom range start (inclusive) when Range is not provided.</summary>
    public DateTime? From { get; set; }

    /// <summary>Custom range end (inclusive) when Range is not provided.</summary>
    public DateTime? To { get; set; }
}

