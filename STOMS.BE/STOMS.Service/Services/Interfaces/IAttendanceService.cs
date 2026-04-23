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
        Task DelegateAttendanceAsync(long sessionId, long delegateToMemberId, long previousAttendanceByMemberId, long actingMemberId);

        /// <summary>Check-in hàng loạt. Member đã check-in rồi thì bỏ qua. ImgUrl per-item (null = không có ảnh).</summary>
        Task<(IReadOnlyList<AttendanceBM> CheckedIn, IReadOnlyList<long> SkippedMemberIds)> CheckInBatchAsync(
            long sessionId,
            IReadOnlyList<(long MemberId, string? Note, string? ImgUrl)> items,
            long actingMemberId);

        /// <summary>Check-out hàng loạt. Member chưa check-in thì không check-out, trả về trong NotCheckedInMemberIds. ImgUrl per-item (null = không có ảnh).</summary>
        Task<(IReadOnlyList<AttendanceBM> CheckedOut, IReadOnlyList<long> NotCheckedInMemberIds)> CheckOutBatchAsync(
            long sessionId,
            IReadOnlyList<(long MemberId, string? Note, string? ImgUrl)> items,
            long actingMemberId);

        /// <summary>
        /// Huỷ check-in hoặc check-out của một attendance.
        /// isCheckIn = true: reset checkinAt, imgcheckin (và cả checkoutAt, imgcheckout nếu đã checkout).
        /// isCheckIn = false: reset checkoutAt, imgcheckout.
        /// Chỉ người có AttendanceByMemberId khớp với actingMemberId mới được phép.
        /// </summary>
        Task<AttendanceBM> ResetAttendanceAsync(long attendanceId, bool isCheckIn, string? note, long actingMemberId);
    }
}
