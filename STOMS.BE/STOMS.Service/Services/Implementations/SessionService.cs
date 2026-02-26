using AutoMapper;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Interfaces;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class SessionService : CrudService<Session, SessionBM>, ISessionService
    {
        private readonly IMapper _mapper;

        public SessionService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<Session> GetRepository()
            => UnitOfWork.SessionRepository;

        public override async Task<bool> DeleteAsync(long id)
        {
            var session = await UnitOfWork.DbContext.Sessions
                .AsNoTracking()
                .Include(s => s.Request)
                .FirstOrDefaultAsync(s => s.SessionId == id);

            if (session == null)
                return false;

            if (session.Request != null &&
                session.Request.Status == (short)RequestStatus.Completed)
                throw new System.ArgumentException(
                    "Không thể xóa phiên khi yêu cầu đã hoàn thành. Hãy xóa cả yêu cầu nếu cần.");

            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                var result = await base.DeleteAsync(id);
                await transaction.CommitAsync();
                return result;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
