using AutoMapper;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class EquipmentService : CrudService<Equipment, EquipmentBM>, IEquipmentService
    {
        private readonly IMapper _mapper;

        public EquipmentService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<Equipment> GetRepository()
            => UnitOfWork.EquipmentRepository;

        public async Task<PagedResult<EquipmentBM>> GetPagedFilteredAsync(EquipmentBM filter, int pageNumber, int pageSize)
        {
            var repo = UnitOfWork.EquipmentRepository;
            var repositoryFilter = _mapper.Map<Equipment>(filter);

            var (entities, total) =
                await repo.GetPagedWithDetailsAsync(repositoryFilter, pageNumber, pageSize);

            var items = _mapper.Map<IReadOnlyList<EquipmentBM>>(entities);
            var totalPages = (int)Math.Ceiling((double)total / pageSize);

            return new PagedResult<EquipmentBM>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = total,
                TotalPages = totalPages,
                Items = items
            };
        }

    }
}
