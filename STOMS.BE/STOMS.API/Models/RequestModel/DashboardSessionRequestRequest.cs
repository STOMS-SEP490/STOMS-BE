namespace STOMS.API.Models.RequestModel
{
    public class DashboardSessionRequestRequest
    {
        
            public string? Range { get; set; }

            public DateTime? From { get; set; }

            public DateTime? To { get; set; }
    }
}
