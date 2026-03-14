using AutoMapper;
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
    public class SkillService : CrudService<Skill, SkillBM>, ISkillService
    {
        private readonly IMapper _mapper;

        public SkillService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<Skill> GetRepository()
            => UnitOfWork.SkillRepository;

        public override async Task<SkillBM> CreateAsync(SkillBM model)
        {
            var entity = _mapper.Map<Skill>(model);
            entity.IsActive = model.IsActive ?? true;
            await GetRepository().AddAsync(entity);
            await UnitOfWork.SaveChangesAsync();
            return _mapper.Map<SkillBM>(entity);
        }

        public async Task<SkillBM?> ActivateAsync(long id)
        {
            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                return default;
            existing.IsActive = true;
            GetRepository().Update(existing);
            await UnitOfWork.SaveChangesAsync();
            return await GetByIdAsync(id, includeDetails: true);
        }

        public async Task<SkillBM?> DeactivateAsync(long id)
        {
            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                return default;

            await using var tran = await UnitOfWork.BeginTransactionAsync();

            // Deactivate Skill
            existing.IsActive = false;
            GetRepository().Update(existing);
            await UnitOfWork.SaveChangesAsync();

            // Deactivate all SubjectSkill (Subject–Skill many-to-many) for this skill
            await UnitOfWork.SubjectSkillRepository.DeactivateAllBySkillIdAsync(id);

            // Deactivate all EventSessionSkill (EventSession–Skill many-to-many) for this skill
            await UnitOfWork.EventSessionSkillRepository.DeactivateAllBySkillIdAsync(id);

            // Deactivate all MemberSkill (Member–Skill many-to-many) for this skill
            await UnitOfWork.MemberSkillRepository.DeactivateAllBySkillIdAsync(id);

            await UnitOfWork.SaveChangesAsync();
            await tran.CommitAsync();
            return await GetByIdAsync(id, includeDetails: true);
        }
    }
}
