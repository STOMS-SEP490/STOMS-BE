using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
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

    Task<IReadOnlyList<AttachmentBM>> ReplaceForRequestAsync(
        long requestId,
        long uploadedByMemberId,
        IReadOnlyList<(Stream Stream, string FileName, string ContentType, long Length)> files);
    }
}
