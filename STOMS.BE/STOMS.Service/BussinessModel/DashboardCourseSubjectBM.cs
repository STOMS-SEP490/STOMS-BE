using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.BussinessModel
{
    public class DashboardCourseSummaryBM
    {
        public int TotalCourses { get; set; }

        public int ActiveCourses { get; set; }

        public int TotalSubjects { get; set; }

        public int TotalSubjectSessions { get; set; }
    }

    public class DashboardSubjectTopicDistributionBM
    {
        public long TopicId { get; set; }

        public string TopicName { get; set; } = null!;

        public int TotalSubjects { get; set; }

        public double Percent { get; set; }
    }

    public class DashboardSubjectSessionStatisticsBM
    {
        public int TotalSubjects { get; set; }
        public int TotalSubjectSessions { get; set; }

        public double AverageSessionsPerSubject { get; set; }

        public int MaxSessionsPerSubject { get; set; }

        public List<DashboardSessionDistributionBM> SessionDistribution { get; set; } = new();
    }

    public class DashboardSessionDistributionBM
    {
        public string Range { get; set; } = null!;

        public int TotalSubjects { get; set; }

        public double Percent { get; set; }
    }
    public class DashboardPopularCourseBM
    {
        public long CourseId { get; set; }

        public string CourseName { get; set; } = null!;

        public string CourseCode { get; set; } = null!;

        public int TotalEnrollments { get; set; }
    }
}
