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
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class SubjectSkillService : CrudService<SubjectSkill, SubjectSkillBM>, ISubjectSkillService
    {
        private readonly IMapper _mapper;

        public SubjectSkillService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<SubjectSkill> GetRepository()
            => UnitOfWork.SubjectSkillRepository;

        public async Task<IReadOnlyList<SubjectSkillBM>> CreateManyForSubjectAsync(long subjectId, IEnumerable<long> skillIds)
        {
            var skillIdList = skillIds?.Distinct().ToList() ?? new List<long>();
            if (skillIdList.Count == 0)
                return Array.Empty<SubjectSkillBM>();

            var subjectExists = await UnitOfWork.SubjectRepository.GetByIdAsync(subjectId) != null;
            if (!subjectExists)
                throw new ArgumentException("Subject không tồn tại");

            await using var transaction = await UnitOfWork.DbContext.Database.BeginTransactionAsync();
            try
            {
                var created = new List<SubjectSkillBM>();
                foreach (var skillId in skillIdList)
                {
                    var skillExists = await UnitOfWork.SkillRepository.GetByIdAsync(skillId) != null;
                    if (!skillExists)
                        throw new ArgumentException($"SkillId {skillId} không tồn tại");

                    var alreadyExists = await UnitOfWork.DbContext.SubjectSkills
                        .AnyAsync(ss => ss.SubjectId == subjectId && ss.SkillId == skillId);
                    if (alreadyExists)
                        throw new ArgumentException($"Subject đã có SkillId {skillId}");

                    var entity = new SubjectSkill
                    {
                        SubjectId = subjectId,
                        SkillId = skillId,
                        IsActive = true,
                        CreatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified)
                    };
                    await UnitOfWork.SubjectSkillRepository.AddAsync(entity);
                    created.Add(_mapper.Map<SubjectSkillBM>(entity));
                }

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                return created;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<bool> RemoveSkillFromSubjectAsync(long subjectId, long skillId)
        {
            var entity = await UnitOfWork.DbContext.SubjectSkills
                .FirstOrDefaultAsync(ss => ss.SubjectId == subjectId && ss.SkillId == skillId);
            if (entity == null)
                return false;

            GetRepository().Delete(entity);
            await UnitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<int> RemoveSkillsFromSubjectAsync(long subjectId, IEnumerable<long> skillIds)
        {
            var idList = skillIds?.Distinct().ToList() ?? new List<long>();
            if (idList.Count == 0)
                return 0;

            var toRemove = await UnitOfWork.DbContext.SubjectSkills
                .Where(ss => ss.SubjectId == subjectId && idList.Contains(ss.SkillId))
                .ToListAsync();
            foreach (var entity in toRemove)
                GetRepository().Delete(entity);
            if (toRemove.Count > 0)
                await UnitOfWork.SaveChangesAsync();
            return toRemove.Count;
        }

        public async Task<int> DeactivateManyAsync(long subjectId, IEnumerable<long> skillIds)
        {
            var idList = skillIds?.Distinct().ToList() ?? new List<long>();
            if (idList.Count == 0)
                return 0;

            var toUpdate = await UnitOfWork.DbContext.SubjectSkills
                .Where(ss => ss.SubjectId == subjectId && idList.Contains(ss.SkillId))
                .ToListAsync();

            foreach (var entity in toUpdate)
            {
                entity.IsActive = false;
                GetRepository().Update(entity);
            }

            if (toUpdate.Count > 0)
                await UnitOfWork.SaveChangesAsync();

            return toUpdate.Count;
        }

        public async Task<int> ActivateManyAsync(long subjectId, IEnumerable<long> skillIds)
        {
            var idList = skillIds?.Distinct().ToList() ?? new List<long>();
            if (idList.Count == 0)
                return 0;

            var toUpdate = await UnitOfWork.DbContext.SubjectSkills
                .Where(ss => ss.SubjectId == subjectId && idList.Contains(ss.SkillId))
                .ToListAsync();

            foreach (var entity in toUpdate)
            {
                entity.IsActive = true;
                GetRepository().Update(entity);
            }

            if (toUpdate.Count > 0)
                await UnitOfWork.SaveChangesAsync();

            return toUpdate.Count;
        }

        public async Task<SubjectSkillBM> DeactivateAsync(long subjectId, long skillId)
        {
            var existing = await UnitOfWork.DbContext.SubjectSkills
                .FirstOrDefaultAsync(ss => ss.SubjectId == subjectId && ss.SkillId == skillId);
            if (existing == null)
                return default;
            existing.IsActive = false;
            GetRepository().Update(existing);
            await UnitOfWork.SaveChangesAsync();
            var updated = await UnitOfWork.DbContext.SubjectSkills
                .AsNoTracking()
                .Include(ss => ss.Skill)
                .Include(ss => ss.Subject)
                .FirstOrDefaultAsync(ss => ss.SubjectId == subjectId && ss.SkillId == skillId);
            return _mapper.Map<SubjectSkillBM>(updated);
        }

        public async Task<SubjectSkillBM> ActivateAsync(long subjectId, long skillId)
        {
            var existing = await UnitOfWork.DbContext.SubjectSkills
                .FirstOrDefaultAsync(ss => ss.SubjectId == subjectId && ss.SkillId == skillId);
            if (existing == null)
                return default;
            existing.IsActive = true;
            GetRepository().Update(existing);
            await UnitOfWork.SaveChangesAsync();
            var updated = await UnitOfWork.DbContext.SubjectSkills
                .AsNoTracking()
                .Include(ss => ss.Skill)
                .Include(ss => ss.Subject)
                .FirstOrDefaultAsync(ss => ss.SubjectId == subjectId && ss.SkillId == skillId);
            return _mapper.Map<SubjectSkillBM>(updated);
        }
    }
}
