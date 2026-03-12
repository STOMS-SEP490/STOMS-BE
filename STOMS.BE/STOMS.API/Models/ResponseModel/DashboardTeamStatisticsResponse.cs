namespace STOMS.API.Models.ResponseModel
{
    public class DashboardTeamStatisticsResponse
    {
        public long TeamId { get; set; }

        public string TeamName { get; set; } = null!;

        public int TotalMembers { get; set; }

        public int ActiveMembers { get; set; }

        public int TotalSessions { get; set; }

        public int CompletedSessions { get; set; }

        public int CanceledSessions { get; set; }

        public int UpcomingSessions { get; set; }

        public double TotalTeachingHours { get; set; }

        public double AverageTeachingHoursPerMember { get; set; }

        public double AverageSessionsPerMember { get; set; }
    }
}
