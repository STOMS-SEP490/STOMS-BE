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
    public class EventSessionTopicService : CrudService<EventSessionTopic, EventSessionTopicBM>, IEventSessionTopicService
    {
        private readonly IMapper _mapper;

        public EventSessionTopicService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<EventSessionTopic> GetRepository()
            => UnitOfWork.EventSessionTopicRepository;

        private IEventSessionTopicRepository EventSessionTopicRepo => (IEventSessionTopicRepository)GetRepository();

        public async Task<EventSessionTopicBM?> GetByCompositeKeyAsync(long eventSessionId, long topicId)
        {
            var entity = await EventSessionTopicRepo.GetByCompositeKeyAsync(eventSessionId, topicId, trackChanges: false);
            return entity == null ? null : _mapper.Map<EventSessionTopicBM>(entity);
        }

        public override async Task<EventSessionTopicBM> CreateAsync(EventSessionTopicBM model)
        {
            var eventSessionExists = await UnitOfWork.DbContext.EventSessions
                .AsNoTracking()
                .AnyAsync(e => e.EventSessionId == model.EventSessionId);
            if (!eventSessionExists)
                throw new System.ArgumentException($"EventSession với Id {model.EventSessionId} không tồn tại.");

            var topicExists = await UnitOfWork.DbContext.Topics
                .AsNoTracking()
                .AnyAsync(t => t.TopicId == model.TopicId);
            if (!topicExists)
                throw new System.ArgumentException($"Topic với Id {model.TopicId} không tồn tại.");

            var duplicate = await UnitOfWork.DbContext.EventSessionTopics
                .AsNoTracking()
                .AnyAsync(est => est.EventSessionId == model.EventSessionId && est.TopicId == model.TopicId);
            if (duplicate)
                throw new System.ArgumentException("Gán topic cho event session này đã tồn tại.");

            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                var entity = _mapper.Map<EventSessionTopic>(model);
                entity.IsActive = true;
                await EventSessionTopicRepo.AddAsync(entity);
                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                return (await GetByCompositeKeyAsync(model.EventSessionId, model.TopicId))!;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<bool> DeleteByCompositeKeyAsync(long eventSessionId, long topicId)
        {
            var entity = await EventSessionTopicRepo.GetByCompositeKeyAsync(eventSessionId, topicId, trackChanges: true);
            if (entity == null)
                return false;

            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                entity.IsActive = false;
                EventSessionTopicRepo.Update(entity);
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

        public async Task<EventSessionTopicBM?> ReactivateByCompositeKeyAsync(long eventSessionId, long topicId)
        {
            var entity = await UnitOfWork.DbContext.EventSessionTopics
                .Include(x => x.EventSession)
                .Include(x => x.Topic)
                .FirstOrDefaultAsync(est => est.EventSessionId == eventSessionId && est.TopicId == topicId && !est.IsActive);

            if (entity == null)
                return null;

            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                entity.IsActive = true;
                EventSessionTopicRepo.Update(entity);
                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                return (await GetByCompositeKeyAsync(eventSessionId, topicId))!;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
