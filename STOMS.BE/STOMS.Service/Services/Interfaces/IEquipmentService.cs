using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System.IO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface IEquipmentService : ICrudService<EquipmentBM>
    {
        Task<EquipmentBM> CreateAsync(
            EquipmentBM model,
            long userId,
            Stream? imgStream,
            string? imgFileName,
            string? imgContentType,
            long? imgContentLength,
            Stream? handoverMinuteStream,
            string? handoverMinuteFileName,
            string? handoverMinuteContentType,
            long? handoverMinuteContentLength);
        Task<EquipmentBM> UpdateStatusAsync(long id, string status, long userId);
        Task<EquipmentBM> UpdateAsync(
            long id,
            EquipmentBM model,
            long userId,
            Stream? imgStream,
            string? imgFileName,
            string? imgContentType,
            long? imgContentLength,
            Stream? handoverMinuteStream,
            string? handoverMinuteFileName,
            string? handoverMinuteContentType,
            long? handoverMinuteContentLength);
    }
}
