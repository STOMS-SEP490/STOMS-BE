using AutoMapper;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;
using STOMS.Service.Services.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class TopicService : CrudService<Topic, TopicBM>, ITopicService
    {
        private readonly IMapper _mapper;

        public TopicService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<Topic> GetRepository()
            => UnitOfWork.TopicRepository;

        public override async Task<TopicBM> CreateAsync(TopicBM model)
        {
            model.IsActive ??= true;
            model.CreatedAt ??= VietnamTimeHelper.Now();
            return await base.CreateAsync(model);
        }

        public async Task<TopicBM?> ActivateAsync(long id)
        {
            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                return default;
            existing.IsActive = true;
            GetRepository().Update(existing);
            await UnitOfWork.SaveChangesAsync();
            return await GetByIdAsync(id, includeDetails: true);
        }

        public async Task<TopicBM?> DeactivateAsync(long id)
        {
            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                return default;

            // Deactivate Topic
            existing.IsActive = false;
            GetRepository().Update(existing);

            // Deactivate all TeamTopic (Team–Topic many-to-many) for this topic
            await UnitOfWork.TeamTopicRepository.DeactivateAllByTopicIdAsync(id);

            // Deactivate all EventSessionTopic (EventSession–Topic many-to-many) for this topic
            await UnitOfWork.EventSessionTopicRepository.DeactivateAllByTopicIdAsync(id);

            await UnitOfWork.SaveChangesAsync();
            return await GetByIdAsync(id, includeDetails: true);
        }
    }
}
