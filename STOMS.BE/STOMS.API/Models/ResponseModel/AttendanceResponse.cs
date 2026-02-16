

using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class AttendanceResponse
{
    public long AttendanceId { get; set; }

    public long MemberId { get; set; }

    public long SessionId { get; set; }

    public DateTime? CheckinAt { get; set; }

    public DateTime? CheckoutAt { get; set; }

    public long? AttendanceByMemberId { get; set; }

    public string Note { get; set; }


    public  SessionResponse Session { get; set; }
}