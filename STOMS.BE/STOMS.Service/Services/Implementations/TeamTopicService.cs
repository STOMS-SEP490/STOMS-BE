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
                entity.IsActive = true;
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

        public async Task<IReadOnlyList<TeamTopicBM>> CreateManyForTeamAsync(long teamId, IEnumerable<long> topicIds)
        {
            var topicIdList = topicIds?.Distinct().ToList() ?? new List<long>();
            if (topicIdList.Count == 0)
                return Array.Empty<TeamTopicBM>();

            var teamExists = await UnitOfWork.DbContext.Teams
                .AsNoTracking()
                .AnyAsync(t => t.TeamId == teamId);
            if (!teamExists)
                throw new ArgumentException($"Team với Id {teamId} không tồn tại.");

            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                foreach (var topicId in topicIdList)
                {
                    var topicExists = await UnitOfWork.DbContext.Topics
                        .AsNoTracking()
                        .AnyAsync(t => t.TopicId == topicId);
                    if (!topicExists)
                        throw new ArgumentException($"Topic với Id {topicId} không tồn tại.");

                    var alreadyExists = await UnitOfWork.DbContext.TeamTopics
                        .AnyAsync(tt => tt.TeamId == teamId && tt.TopicId == topicId);
                    if (alreadyExists)
                        throw new ArgumentException($"Team đã có TopicId {topicId}");

                    var entity = new TeamTopic
                    {
                        TeamId = teamId,
                        TopicId = topicId,
                        IsActive = true,
                        CreatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified)
                    };
                    await TeamTopicRepo.AddAsync(entity);
                }

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                var created = await UnitOfWork.DbContext.TeamTopics
                    .AsNoTracking()
                    .Include(x => x.Team)
                    .Include(x => x.Topic)
                    .Where(x => x.TeamId == teamId && x.IsActive && topicIdList.Contains(x.TopicId))
                    .ToListAsync();

                return created.Select(_mapper.Map<TeamTopicBM>).ToList();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<int> RemoveTopicsFromTeamAsync(long teamId, IEnumerable<long> topicIds)
        {
            var topicIdList = topicIds?.Distinct().ToList() ?? new List<long>();
            if (topicIdList.Count == 0)
                return 0;

            var teamExists = await UnitOfWork.DbContext.Teams
                .AsNoTracking()
                .AnyAsync(t => t.TeamId == teamId);
            if (!teamExists)
                throw new ArgumentException($"Team với Id {teamId} không tồn tại.");

            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                var toDeactivate = await UnitOfWork.DbContext.TeamTopics
                    .Where(tt => tt.TeamId == teamId && topicIdList.Contains(tt.TopicId))
                    .ToListAsync();

                if (toDeactivate.Count > 0)
                {
                    foreach (var entity in toDeactivate)
                    {
                        TeamTopicRepo.Delete(entity);
                    }

                    await UnitOfWork.SaveChangesAsync();
                }

                await transaction.CommitAsync();
                return toDeactivate.Count;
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
                entity.IsActive = false;
                TeamTopicRepo.Update(entity);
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

        public async Task<TeamTopicBM?> ReactivateByCompositeKeyAsync(long teamId, long topicId)
        {
            var entity = await UnitOfWork.DbContext.TeamTopics
                .Include(x => x.Team)
                .Include(x => x.Topic)
                .FirstOrDefaultAsync(tt => tt.TeamId == teamId && tt.TopicId == topicId && !tt.IsActive);

            if (entity == null)
                return null;

            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                entity.IsActive = true;
                TeamTopicRepo.Update(entity);
                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                return (await GetByCompositeKeyAsync(teamId, topicId))!;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task ActivateManyAsync(long teamId, IEnumerable<long> topicIds)
        {
            var idList = topicIds?.Distinct().ToList() ?? new List<long>();
            if (idList.Count == 0)
                return;
            var entities = await UnitOfWork.DbContext.TeamTopics
                .Where(tt => tt.TeamId == teamId && idList.Contains(tt.TopicId))
                .ToListAsync();
            foreach (var e in entities)
            {
                e.IsActive = true;
                TeamTopicRepo.Update(e);
            }
            if (entities.Count > 0)
                await UnitOfWork.SaveChangesAsync();
        }

        public async Task DeactivateManyAsync(long teamId, IEnumerable<long> topicIds)
        {
            var idList = topicIds?.Distinct().ToList() ?? new List<long>();
            if (idList.Count == 0)
                return;
            var entities = await UnitOfWork.DbContext.TeamTopics
                .Where(tt => tt.TeamId == teamId && idList.Contains(tt.TopicId))
                .ToListAsync();
            foreach (var e in entities)
            {
                e.IsActive = false;
                TeamTopicRepo.Update(e);
            }
            if (entities.Count > 0)
                await UnitOfWork.SaveChangesAsync();
        }
    }
}
