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
    public class RoleService : CrudService<Role, RoleBM>, IRoleService
    {
        private readonly IMapper _mapper;

        public RoleService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<Role> GetRepository()
            => UnitOfWork.RoleRepository;

        public override async Task<RoleBM> UpdateAsync(long id, RoleBM model)
        {
            var repo = GetRepository();
            var existing = await repo.GetByIdAsync(id, trackChanges: true);
            if (existing == null)
            {
                return default;
            }

            // Chỉ cho phép sửa tên role, không đụng tới khóa chính hoặc navigation
            if (!string.IsNullOrWhiteSpace(model.RoleName))
            {
                existing.RoleName = model.RoleName;
            }

            repo.Update(existing);
            await UnitOfWork.SaveChangesAsync();
            return _mapper.Map<RoleBM>(existing);
        }

        public async Task<bool> HasAnyUserAsync(long roleId)
        {
            // Kiểm tra xem có user nào đang dùng role này không
            var anyUser = await UnitOfWork.UserRepository
                .GetPagedWithDetailsAsync(
                    new User { RoleId = roleId },
                    pageNumber: 1,
                    pageSize: 1,
                    isActiveFilter: null);

            return anyUser.Total > 0;
        }
    }
}
