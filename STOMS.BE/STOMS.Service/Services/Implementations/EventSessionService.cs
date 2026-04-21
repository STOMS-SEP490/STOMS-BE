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
    public class EventSessionService : CrudService<EventSession, EventSessionBM>, IEventSessionService
    {
        private readonly IMapper _mapper;

        public EventSessionService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<EventSession> GetRepository()
            => UnitOfWork.EventSessionRepository;

        public override async Task<EventSessionBM> CreateAsync(EventSessionBM model)
        {
            ValidateDuration(model?.Duration);
            return await base.CreateAsync(model);
        }

        public override async Task<EventSessionBM> UpdateAsync(long id, EventSessionBM model)
        {
            ValidateDuration(model?.Duration);
            return await base.UpdateAsync(id, model);
        }

        private static void ValidateDuration(TimeSpan? duration)
        {
            if (!duration.HasValue)
                return;

            if (duration.Value <= TimeSpan.Zero)
                throw new ArgumentException("Duration phải lớn hơn 0.");
        }
    }
}
