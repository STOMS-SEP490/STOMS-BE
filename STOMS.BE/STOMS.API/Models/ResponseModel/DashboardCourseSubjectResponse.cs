namespace STOMS.API.Models.ResponseModel
{
    public class DashboardCourseSummaryResponse
    {
        public int TotalCourses { get; set; }

        public int ActiveCourses { get; set; }

        public int TotalSubjects { get; set; }

        public int TotalSubjectSessions { get; set; }
    }
    public class DashboardSubjectTopicDistributionResponse
    {
        public long TopicId { get; set; }

        public string TopicName { get; set; } = null!;

        public int TotalSubjects { get; set; }

        public double Percent { get; set; }
    }

    public class DashboardSubjectSessionStatisticsResponse
    {
        public int TotalSubjects { get; set; }

        public int TotalSubjectSessions { get; set; }

        public double AverageSessionsPerSubject { get; set; }

        public int MaxSessionsPerSubject { get; set; }

        public List<DashboardSessionDistributionResponse> SessionDistribution { get; set; } = new();
    }

    public class DashboardSessionDistributionResponse
    {
        public string Range { get; set; } = null!;

        public int TotalSubjects { get; set; }

        public double Percent { get; set; }
    }
    public class DashboardPopularCourseResponse
    {
        public long CourseId { get; set; }

        public string CourseName { get; set; } = null!;

        public string CourseCode { get; set; } = null!;

        public int TotalEnrollments { get; set; }
    }
}
