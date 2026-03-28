using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface IAttachmentService : ICrudService<AttachmentBM>
    {
        Task<IReadOnlyList<AttachmentBM>> UploadForRequestAsync(
            long requestId,
            long uploadedByMemberId,
            IReadOnlyList<(Stream Stream, string FileName, string ContentType, long Length)> files);

        /// <summary>
        /// Đồng bộ attachment của request: giữ các bản ghi có Id trong <paramref name="keepAttachmentIds"/>,
        /// xóa các bản ghi còn lại của request, rồi upload thêm các file mới.
        /// Cả hai phần đều optional theo nghiệp vụ (có thể chỉ xóa, chỉ thêm, hoặc kết hợp).
        /// </summary>
        Task<IReadOnlyList<AttachmentBM>> SyncAttachmentsForRequestAsync(
            long requestId,
            long uploadedByMemberId,
            IReadOnlyList<long>? keepAttachmentIds,
            IReadOnlyList<(Stream Stream, string FileName, string ContentType, long Length)>? files);
    }
}
