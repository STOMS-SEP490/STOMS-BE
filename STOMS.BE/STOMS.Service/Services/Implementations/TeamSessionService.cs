using AutoMapper;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class TeamSessionService : CrudService<TeamSession, TeamSessionBM>, ITeamSessionService
    {
        private readonly IMapper _mapper;

        public TeamSessionService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<TeamSession> GetRepository()
            => UnitOfWork.TeamSessionRepository;

        public async Task<TeamSessionBM> GetByKeyAsync(long teamId, long sessionId, bool includeDetails = true)
        {
            var entity = await UnitOfWork.TeamSessionRepository
                .GetByKeyAsync(teamId, sessionId, includeDetails);

            return _mapper.Map<TeamSessionBM>(entity);
        }

        public async Task<TeamSessionBM> UpdateAsync(long teamId, long sessionId, TeamSessionBM model)
        {
            var existing = await UnitOfWork.TeamSessionRepository
                .GetByKeyAsync(teamId, sessionId, includeDetails: false);

            if (existing == null)
            {
                return default;
            }

            _mapper.Map(model, existing);
            existing.TeamId = teamId;
            existing.SessionId = sessionId;

            await UnitOfWork.SaveChangesAsync();

            return _mapper.Map<TeamSessionBM>(existing);
        }

        public async Task<bool> DeleteAsync(long teamId, long sessionId)
        {
            var existing = await UnitOfWork.TeamSessionRepository
                .GetByKeyAsync(teamId, sessionId, includeDetails: false);

            if (existing == null)
            {
                return false;
            }

            UnitOfWork.TeamSessionRepository.Delete(existing);
            await UnitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<IReadOnlyList<TeamSessionBM>> BulkCreateAsync(long sessionId, IReadOnlyList<TeamSessionBM> items)
        {
            if (items == null || !items.Any())
                throw new ArgumentException("Danh sách team cho phiên không được để trống.");

            // Đảm bảo tất cả items đều thuộc cùng một session
            if (items.Any(x => x.SessionId != 0 && x.SessionId != sessionId))
                throw new ArgumentException("Tất cả TeamSession phải thuộc cùng một session.");

            var session = await UnitOfWork.SessionRepository.GetByIdAsync(sessionId);

            if (session == null)
                throw new ArgumentException($"Session với Id {sessionId} không tồn tại.");

            // Nếu phiên đã có TeamSession thì không cho tạo mới bằng bulk
            var hasExisting = await UnitOfWork.TeamSessionRepository
                .CountBySessionAsync(sessionId) > 0;
            if (hasExisting)
                throw new ArgumentException("Phiên này đã có TeamSession. Vui lòng cập nhật hoặc xóa các phân công đội hiện tại trước khi gán lại.");

            var sessionTeachersRequired = session.TeachersRequired ?? 0;
            var sessionTasRequired = session.TasRequired ?? 0;

            var totalTeachers = items.Sum(x => x.TeachersRequired ?? 0);
            var totalTas = items.Sum(x => x.TasRequired ?? 0);

            if (totalTeachers != sessionTeachersRequired || totalTas != sessionTasRequired)
                throw new ArgumentException(
                    $"Tổng TeachersRequired ({totalTeachers}) và TasRequired ({totalTas}) của các team phải bằng cấu hình phiên (TeachersRequired={sessionTeachersRequired}, TasRequired={sessionTasRequired}).");

            var entities = items.Select(x => new TeamSession
            {
                TeamId = x.TeamId,
                SessionId = sessionId,
                TeachersRequired = x.TeachersRequired ?? 0,
                TasRequired = x.TasRequired ?? 0
            }).ToList();

            await using var transaction = await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                foreach (var entity in entities)
                {
                    await UnitOfWork.TeamSessionRepository.AddAsync(entity);
                }

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                // Map lại sang BM (không include details để tránh query dư)
                return _mapper.Map<IReadOnlyList<TeamSessionBM>>(entities);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<IReadOnlyList<TeamSessionBM>> ReplaceForSessionAsync(long sessionId, IReadOnlyList<TeamSessionBM> items)
        {
            if (items == null || !items.Any())
                throw new ArgumentException("Danh sách team cho phiên không được để trống.");

            if (items.Any(x => x.SessionId != 0 && x.SessionId != sessionId))
                throw new ArgumentException("Tất cả TeamSession phải thuộc cùng một session.");

            var session = await UnitOfWork.SessionRepository.GetByIdAsync(sessionId);

            if (session == null)
                throw new ArgumentException($"Session với Id {sessionId} không tồn tại.");

            var sessionTeachersRequired = session.TeachersRequired ?? 0;
            var sessionTasRequired = session.TasRequired ?? 0;

            var totalTeachers = items.Sum(x => x.TeachersRequired ?? 0);
            var totalTas = items.Sum(x => x.TasRequired ?? 0);

            if (totalTeachers != sessionTeachersRequired || totalTas != sessionTasRequired)
                throw new ArgumentException(
                    $"Tổng TeachersRequired ({totalTeachers}) và TasRequired ({totalTas}) của các team phải bằng cấu hình phiên (TeachersRequired={sessionTeachersRequired}, TasRequired={sessionTasRequired}).");

            var existingTeamSessions = await UnitOfWork.TeamSessionRepository
                .GetBySessionAsync(sessionId);

            var entities = items.Select(x => new TeamSession
            {
                TeamId = x.TeamId,
                SessionId = sessionId,
                TeachersRequired = x.TeachersRequired ?? 0,
                TasRequired = x.TasRequired ?? 0
            }).ToList();

            await using var transaction = await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                if (existingTeamSessions.Any())
                {
                    foreach (var ts in existingTeamSessions)
                    {
                        UnitOfWork.TeamSessionRepository.Delete(ts);
                    }
                }

                foreach (var entity in entities)
                {
                    await UnitOfWork.TeamSessionRepository.AddAsync(entity);
                }

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return _mapper.Map<IReadOnlyList<TeamSessionBM>>(entities);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
