using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface IMemberService : ICrudService<MemberBM>
    {
        /// <summary>Upload ảnh avatar lên Cloudinary và cập nhật AvatarUrl. Ném <see cref="ArgumentException"/> khi validate hoặc upload lỗi.</summary>
        Task<MemberBM?> UploadAvatarAsync(long memberId, Stream fileStream, string fileName, string contentType, long contentLength);

        Task<PagedResult<MemberTeachingScheduleBMResponse>>GetMemberTeachingScheduleAsync(long memberId,MemberTeachingScheduleBM request);

        Task<bool> IsPhoneDuplicateAsync(long memberId, string phone);

        Task<bool> IsCinDuplicateAsync(long memberId, string cin);

        Task<MemberBM?> UpdateAsync(long memberId, MemberBM model, bool hasAvatarChanges = false);
    }
}
