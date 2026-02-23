using AutoMapper;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class EventSessionSkillService : CrudService<EventSessionSkill, EventSessionSkillBM>, IEventSessionSkillService
    {
        private readonly IMapper _mapper;

        public EventSessionSkillService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<EventSessionSkill> GetRepository()
            => UnitOfWork.EventSessionSkillRepository;

        private IEventSessionSkillRepository EventSessionSkillRepo => (IEventSessionSkillRepository)GetRepository();

        public async Task<EventSessionSkillBM?> GetByCompositeKeyAsync(long eventSessionId, long skillId)
        {
            var entity = await EventSessionSkillRepo.GetByCompositeKeyAsync(eventSessionId, skillId, trackChanges: false);
            return entity == null ? null : _mapper.Map<EventSessionSkillBM>(entity);
        }

        public override async Task<EventSessionSkillBM> CreateAsync(EventSessionSkillBM model)
        {
            var eventSessionExists = await UnitOfWork.DbContext.EventSessions
                .AsNoTracking()
                .AnyAsync(e => e.EventSessionId == model.EventSessionId);
            if (!eventSessionExists)
                throw new System.ArgumentException($"EventSession với Id {model.EventSessionId} không tồn tại.");

            var skillExists = await UnitOfWork.DbContext.Skills
                .AsNoTracking()
                .AnyAsync(s => s.SkillId == model.SkillId);
            if (!skillExists)
                throw new System.ArgumentException($"Skill với Id {model.SkillId} không tồn tại.");

            var duplicate = await UnitOfWork.DbContext.EventSessionSkills
                .AsNoTracking()
                .AnyAsync(ess => ess.EventSessionId == model.EventSessionId && ess.SkillId == model.SkillId);
            if (duplicate)
                throw new System.ArgumentException("Gán skill cho event session này đã tồn tại.");

            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                var entity = _mapper.Map<EventSessionSkill>(model);
                await EventSessionSkillRepo.AddAsync(entity);
                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                return (await GetByCompositeKeyAsync(model.EventSessionId, model.SkillId))!;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<bool> DeleteByCompositeKeyAsync(long eventSessionId, long skillId)
        {
            var entity = await EventSessionSkillRepo.GetByCompositeKeyAsync(eventSessionId, skillId, trackChanges: true);
            if (entity == null)
                return false;

            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                EventSessionSkillRepo.Delete(entity);
                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
