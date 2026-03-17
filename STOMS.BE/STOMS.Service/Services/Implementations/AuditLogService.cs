using AutoMapper;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Implementations;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class AuditLogService : CrudService<AuditLog, AuditLogBM>, IAuditLogService
    {
        private readonly IMapper _mapper;

        public AuditLogService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<AuditLog> GetRepository()
            => UnitOfWork.AuditLogRepository;

        public async Task<PagedResult<AuditLogBM>> GetAuditLogsAsync(AuditLogFilterBM request)
        {
            var filter = new AuditLog
            {
                LogId = request.LogId ?? 0,
                UserId = request.UserId ?? 0,
                EntityType = (short)(request.EntityType ?? 0),
                EntityId = request.EntityId,
                Action = request.Action,
                Description = request.Description
            };

            var (items, total) = await UnitOfWork.AuditLogRepository.GetPagedAsync(
                filter,
                request.FromDate,
                request.ToDate,
                request.PageNumber,
                request.PageSize);

            var result = _mapper.Map<List<AuditLogBM>>(items);
            return new PagedResult<AuditLogBM>
            {
                PageNumber = request.PageNumber,
                PageSize = request.PageSize,
                TotalItems = total,
                TotalPages = (int)Math.Ceiling((double)total / request.PageSize),
                Items = result
            };
        }
    }
}
