using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Common;
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface IMemberService : ICrudService<MemberBM>
    {
        /// <summary>Upload ảnh avatar lên Cloudinary và cập nhật AvatarUrl. Ném <see cref="NotFoundException"/> nếu không có member; <see cref="ArgumentException"/> khi validate hoặc upload lỗi.</summary>
        Task<MemberBM> UploadAvatarAsync(long memberId, Stream fileStream, string fileName, string contentType, long contentLength);

        Task<PagedResult<MemberTeachingScheduleBMResponse>>GetMemberTeachingScheduleAsync(long memberId,MemberTeachingScheduleBM request);

        Task<bool> IsPhoneDuplicateAsync(long memberId, string phone);

        Task<bool> IsCinDuplicateAsync(long memberId, string cin);

        /// <summary>Manager cập nhật hồ sơ member theo id.</summary>
        Task<MemberBM> UpdateByManagerAsync(long memberId, MemberBM model, long currentUserId);

        /// <summary>
        /// Manager gán vai trò (Teacher/TA) cho member.
        /// </summary>
        Task<MemberBM> AssignMemberRoleAsync(long memberId, long roleId, long currentUserId);
    }
}
