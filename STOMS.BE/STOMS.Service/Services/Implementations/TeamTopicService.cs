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
    public class TeamTopicService : CrudService<TeamTopic, TeamTopicBM>, ITeamTopicService
    {
        private readonly IMapper _mapper;

        public TeamTopicService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<TeamTopic> GetRepository()
            => UnitOfWork.TeamTopicRepository;

        private ITeamTopicRepository TeamTopicRepo => (ITeamTopicRepository)GetRepository();

        public async Task<TeamTopicBM?> GetByCompositeKeyAsync(long teamId, long topicId)
        {
            var entity = await TeamTopicRepo.GetByCompositeKeyAsync(teamId, topicId, trackChanges: false);
            return entity == null ? null : _mapper.Map<TeamTopicBM>(entity);
        }

        public override async Task<TeamTopicBM> CreateAsync(TeamTopicBM model)
        {
            var teamExists = await UnitOfWork.DbContext.Teams
                .AsNoTracking()
                .AnyAsync(t => t.TeamId == model.TeamId);
            if (!teamExists)
                throw new System.ArgumentException($"Team với Id {model.TeamId} không tồn tại.");

            var topicExists = await UnitOfWork.DbContext.Topics
                .AsNoTracking()
                .AnyAsync(t => t.TopicId == model.TopicId);
            if (!topicExists)
                throw new System.ArgumentException($"Topic với Id {model.TopicId} không tồn tại.");

            var duplicate = await UnitOfWork.DbContext.TeamTopics
                .AsNoTracking()
                .AnyAsync(tt => tt.TeamId == model.TeamId && tt.TopicId == model.TopicId);
            if (duplicate)
                throw new System.ArgumentException("Gán topic cho team này đã tồn tại.");

            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                var entity = _mapper.Map<TeamTopic>(model);
                await TeamTopicRepo.AddAsync(entity);
                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                return (await GetByCompositeKeyAsync(model.TeamId, model.TopicId))!;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<bool> DeleteByCompositeKeyAsync(long teamId, long topicId)
        {
            var entity = await TeamTopicRepo.GetByCompositeKeyAsync(teamId, topicId, trackChanges: true);
            if (entity == null)
                return false;

            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                TeamTopicRepo.Delete(entity);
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
