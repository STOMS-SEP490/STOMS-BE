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
            var db = UnitOfWork.DbContext;

            IQueryable<TeamSession> query = db.TeamSessions;

            if (includeDetails)
            {
                query = query
                    .Include(ts => ts.Team)
                    .Include(ts => ts.Session);
            }

            var entity = await query.FirstOrDefaultAsync(ts =>
                ts.TeamId == teamId && ts.SessionId == sessionId);

            return _mapper.Map<TeamSessionBM>(entity);
        }

        public async Task<TeamSessionBM> UpdateAsync(long teamId, long sessionId, TeamSessionBM model)
        {
            var db = UnitOfWork.DbContext;

            var existing = await db.TeamSessions
                .FirstOrDefaultAsync(ts => ts.TeamId == teamId && ts.SessionId == sessionId);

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
            var db = UnitOfWork.DbContext;

            var existing = await db.TeamSessions
                .FirstOrDefaultAsync(ts => ts.TeamId == teamId && ts.SessionId == sessionId);

            if (existing == null)
            {
                return false;
            }

            db.TeamSessions.Remove(existing);
            await UnitOfWork.SaveChangesAsync();

            return true;
        }
    }
}
