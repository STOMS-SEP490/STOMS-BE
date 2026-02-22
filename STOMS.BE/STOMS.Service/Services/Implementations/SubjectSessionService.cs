using AutoMapper;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class SubjectSessionService : CrudService<SubjectSession, SubjectSessionBM>, ISubjectSessionService
    {
        private readonly IMapper _mapper;

        public SubjectSessionService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<SubjectSession> GetRepository()
            => UnitOfWork.SubjectSessionRepository;

        public override async Task<SubjectSessionBM> CreateAsync(SubjectSessionBM model)
        {
            if (model.SubjectId == null || model.SubjectId <= 0)
                throw new ArgumentException("SubjectId là bắt buộc");
            var subject = await UnitOfWork.SubjectRepository.GetByIdAsync(model.SubjectId.Value, trackChanges: true);
            if (subject == null)
                throw new ArgumentException("Subject không tồn tại");

            var existingCount = await UnitOfWork.DbContext.SubjectSessions
                .CountAsync(s => s.SubjectId == model.SubjectId);
            if (existingCount > 0)
            {
                var maxSessionNo = await UnitOfWork.DbContext.SubjectSessions
                    .Where(s => s.SubjectId == model.SubjectId)
                    .MaxAsync(s => (int?)s.SessionNo) ?? 0;
                model.SessionNo = maxSessionNo + 1;
            }
            else if (!model.SessionNo.HasValue || model.SessionNo <= 0)
            {
                model.SessionNo = 1;
            }

            var created = await base.CreateAsync(model);
            if (created == null)
                return default;

            subject.NumberOfSession += 1;
            UnitOfWork.SubjectRepository.Update(subject);
            await UnitOfWork.SaveChangesAsync();
            return await GetByIdAsync(created.SubjectSessionId);
        }

        public override async Task<SubjectSessionBM> UpdateAsync(long id, SubjectSessionBM model)
        {
            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                return default;

            if (model.Title != null)
                existing.Title = model.Title;
            if (model.Description != null)
                existing.Description = model.Description;
            if (model.Duration.HasValue)
                existing.Duration = model.Duration;

            existing.UpdatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

            GetRepository().Update(existing);
            await UnitOfWork.SaveChangesAsync();
            return await GetByIdAsync(id);
        }
    }
}
