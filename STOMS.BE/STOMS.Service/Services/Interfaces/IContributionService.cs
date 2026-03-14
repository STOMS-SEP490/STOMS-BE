using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System.IO;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces;

public interface IContributionService : ICrudService<ContributionBM>
{
    Task<ContributionBM> SubmitContributionAsync(
        long walletId,
        long memberId,
        decimal amount,
        string? description,
        Stream paymentImgStream,
        string fileName,
        string contentType,
        long contentLength);
}

