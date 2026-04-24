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

        /// <summary>Check-in hàng loạt theo AttendanceId. ImgUrl dùng chung cho tất cả (null = không có ảnh).</summary>
        Task<(IReadOnlyList<AttendanceBM> CheckedIn, IReadOnlyList<long> SkippedAttendanceIds)> CheckInBatchAsync(
            long sessionId,
            IReadOnlyList<(long AttendanceId, string? Note)> items,
            string? imgUrl,
            long actingMemberId);

        /// <summary>Check-out hàng loạt theo AttendanceId. ImgUrl dùng chung cho tất cả (null = không có ảnh).
        /// Attendance chưa check-in sẽ không check-out được, trả về trong NotCheckedInAttendanceIds.</summary>
        Task<(IReadOnlyList<AttendanceBM> CheckedOut, IReadOnlyList<long> NotCheckedInAttendanceIds)> CheckOutBatchAsync(
            long sessionId,
            IReadOnlyList<(long AttendanceId, string? Note)> items,
            string? imgUrl,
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
