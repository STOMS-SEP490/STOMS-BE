using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface ISessionRepository : IEntityRepository<Session>
    {
        Task<Session?> GetByIdAsync(long sessionId);

        /// <summary>
        /// Gets session by id with EventSession (skills, topics) or SubjectSession (subject with skills and topic) for suggest-team logic.
        /// </summary>
        Task<Session?> GetByIdWithTopicAndSkillDataAsync(long sessionId);

        Task<IReadOnlyList<Session>> GetOverlappingSessionsForSuggestedTeamsAsync(
            long currentSessionId,
            DateTime startAt,
            DateTime endAt,
            IReadOnlyList<long> teamIds);

        Task<List<Session>> GetByIdsAsync(List<long> ids);
        Task<List<Session>> GetByReservationIdAsync(long reservationId);
        Task<List<Session>> GetSessionsForMemberWithContractFilterAsync(
     long memberId,
     bool? hasContract);

        Task<IReadOnlyList<Session>> GetByTeamIdAsync(long teamId);

        Task<Session?> GetByIdWithDetailsForAssignmentStaffAsync(long id);

        Task<IReadOnlyList<Session>> GetByRequestAndTeamAsync(long requestId, long teamId);

        Task<IReadOnlyList<Session>> GetByRequestAndMemberAsync(long requestId, long memberId);

        Task<bool> AreAllSessionsAssigningForRequestAsync(long requestId, short assigningStatus);
        Task<List<Session>> GetSessionsForCancelAsync(List<long> sessionIds);


        Task<(IReadOnlyList<Session> Items, int Total)> GetPublishedAsync(
            int pageNumber,
            int pageSize);

        Task<(IReadOnlyList<Session> Items, int Total)> GetPublishedByTeamAsync(
            long teamId,
            int pageNumber,
            int pageSize);

        Task<(IReadOnlyList<Session> Items, int Total)> GetPagedFilteredWithExtrasAsync(
            SessionExtrasFilter filter,
            int pageNumber,
            int pageSize);

        Task<List<Session>> GetSessionsForAutoProcessAsync(Expression<Func<Session, bool>> predicate);

        Task<List<Session>> GetAssignedSessionsToStartAsync(DateTime now);
        Task<Session?> GetByIdWithFullDetailsAsync(long id);
        Task<List<Session>> GetOngoingSessionsToCompleteAsync(DateTime now);
        Task<IReadOnlyList<Session>> GetSessionsWithDetailsForTodayAsync(DateTime today);

        Task<bool> AreAllSessionsAssigningOrCancelledAsync(long requestId);

        Task<List<Session>> GetSessionsForExportAsync(DateTime? startAt, DateTime? endAt);

        /// <summary>
        /// Lấy sessions "sẽ diễn ra" trùng giờ với session hiện tại
        /// Bao gồm EventSession, SubjectSession, TeamSessions để tính reserved slots
        /// </summary>
        Task<IReadOnlyList<Session>> GetApprovedConflictingSessionsAsync(
            long excludeSessionId,
            DateTime sessionStart,
            DateTime sessionEnd);

        /// <summary>
        /// Lấy sessions trùng giờ theo danh sách statuses
        /// </summary>
        Task<IReadOnlyList<Session>> GetConflictingSessionsByStatusAsync(
            long excludeSessionId,
            DateTime sessionStart,
            DateTime sessionEnd,
            short[] statuses);

    }
}
