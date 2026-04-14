using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface IAttendanceService : ICrudService<AttendanceBM>
    {
        Task DelegateAttendanceAsync(long sessionId, long delegateToMemberId, long actingMemberId);

        /// <summary>Check-in hàng loạt. Member đã check-in rồi thì bỏ qua.</summary>
        Task<(IReadOnlyList<AttendanceBM> CheckedIn, IReadOnlyList<long> SkippedMemberIds)> CheckInBatchAsync(
            long sessionId,
            IReadOnlyList<(long MemberId, string? Note)> items,
            long actingMemberId,
            string? imgCheckinUrl = null);

        /// <summary>Check-out hàng loạt. Member chưa check-in thì không check-out, trả về trong NotCheckedInMemberIds.</summary>
        Task<(IReadOnlyList<AttendanceBM> CheckedOut, IReadOnlyList<long> NotCheckedInMemberIds)> CheckOutBatchAsync(
            long sessionId,
            IReadOnlyList<(long MemberId, string? Note)> items,
            long actingMemberId,
            string? imgCheckoutUrl = null);
    }
}
