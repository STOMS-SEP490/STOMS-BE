using AutoMapper;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class RequestService : CrudService<Request, RequestBM>, IRequestService
    {
        private readonly IMapper _mapper;

        public RequestService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<Request> GetRepository()
            => UnitOfWork.RequestRepository;

        public async Task<RequestBM?> CancelAsync(long id, string? reason = null)
        {
            var repo = UnitOfWork.RequestRepository;
            var entity = await repo.GetByIdAsync(id, trackChanges: true);

            if (entity == null)
                return null;

            entity.Status = RequestStatus.Canceled;
            if (!string.IsNullOrWhiteSpace(reason))
                entity.Reason = reason;
            entity.UpdatedAt = DateTime.Now;

            repo.Update(entity);
            await UnitOfWork.SaveChangesAsync();

            return _mapper.Map<RequestBM>(entity);
        }

        public async Task<RequestBM?> ApproveAsync(long id, long? approvedByUserId = null)
        {
            var entity = await UnitOfWork.DbContext.Requests
                .Include(r => r.Sessions)
                    .ThenInclude(s => s.TeamSessions)
                .FirstOrDefaultAsync(r => r.RequestId == id);

            if (entity == null)
                return null;

            var sessionWithoutTeam = entity.Sessions?
                .FirstOrDefault(s => s.TeamSessions == null || !s.TeamSessions.Any());

            if (sessionWithoutTeam != null)
                throw new ArgumentException(
                    "Phải gán đội cho tất cả các phiên trước khi duyệt.");

            entity.Status = RequestStatus.Approved;
            entity.ApprovedAt = DateTime.Now;
            entity.ApprovedByUserId = approvedByUserId;
            entity.UpdatedAt = DateTime.Now;

            UnitOfWork.RequestRepository.Update(entity);
            await UnitOfWork.SaveChangesAsync();

            return _mapper.Map<RequestBM>(entity);
        }
    }
}
