namespace STOMS.API.Models.RequestModel;

public class DashboardTeachingHistoryFilterRequest
{
    public string? Keyword { get; set; }

    /// <summary>Filter by session StartAt >= From (inclusive).</summary>
    public DateTime? From { get; set; }

    /// <summary>Filter by session StartAt < ToExclusive (exclusive).</summary>
    public DateTime? ToExclusive { get; set; }

    /// <summary>Sessions.status (SMALLINT), see SessionStatus enum.</summary>
    public string? SessionStatus { get; set; }

    /// <summary>Assignment.StaffRole string (e.g. "Teacher" or "Ta").</summary>
    public string? StaffRole { get; set; }

    /// <summary>Filter by Sessions.IsOnline (true/false).</summary>
    public bool? IsOnline { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

