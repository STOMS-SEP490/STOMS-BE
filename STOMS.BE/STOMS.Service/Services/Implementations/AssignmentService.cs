using AutoMapper;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class AssignmentService : CrudService<Assignment, AssignmentBM>, IAssignmentService
    {
        private readonly IMapper _mapper;

        public AssignmentService(IUnitOfWork unitOfWork, IMapper mapper) : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<Assignment> GetRepository() => UnitOfWork.AssignmentRepository;

        public async Task<IReadOnlyList<AssignmentBM>> AssignMembersAsync(
            long sessionId,
            IReadOnlyList<AssignMemberItemBM> items,
            long currentMemberId)
        {
            if (items == null || !items.Any())
                throw new ArgumentException("Danh sách phân công không được để trống.");

            var session = await UnitOfWork.SessionRepository.GetByIdAsync(sessionId);
            if (session == null)
                throw new ArgumentException($"Session với Id {sessionId} không tồn tại.");

            var allowedStatuses = new[] { (short)SessionStatus.Approved, (short)SessionStatus.Assigning };
            if (!allowedStatuses.Contains(session.Status))
                throw new ArgumentException("Chỉ có thể phân công khi Session ở trạng thái Approved hoặc Assigning.");

            var now = VietnamTimeHelper.Now();
            var assignmentRepo = UnitOfWork.AssignmentRepository;
            var updatedList = new List<Assignment>();

            foreach (var item in items)
            {
                var assignment = await assignmentRepo.GetByIdAsync(item.AssignmentId, trackChanges: true);
                if (assignment == null)
                    throw new ArgumentException($"Assignment với Id {item.AssignmentId} không tồn tại.");

                if (assignment.SessionId != sessionId)
                    throw new ArgumentException($"Assignment {item.AssignmentId} không thuộc Session {sessionId}.");

                if (assignment.AssignedByMemberId != currentMemberId)
                    throw new ArgumentException($"Chỉ được phân công các assignment thuộc team của bạn (Assignment {item.AssignmentId}).");

                var member = await UnitOfWork.MemberRepository.GetByIdAsync(item.StaffMemberId);
                if (member == null)
                    throw new ArgumentException($"Member với Id {item.StaffMemberId} không tồn tại.");

                assignment.StaffMemberId = item.StaffMemberId;
                assignment.AssignedAt = now;
                assignmentRepo.Update(assignment);
                updatedList.Add(assignment);
            }

            await UnitOfWork.SaveChangesAsync();

            // Sau khi lưu, kiểm tra tất cả assignment của session đã được gán StaffMemberId chưa
            var allAssignments = await assignmentRepo.GetBySessionIdAsync(sessionId);
            var anyUnassigned = allAssignments.Any(a => a.StaffMemberId == null);
            if (!anyUnassigned)
            {
                var sessionEntity = await UnitOfWork.SessionRepository.GetByIdAsync(sessionId, trackChanges: true);
                if (sessionEntity != null)
                {
                    sessionEntity.Status = (short)SessionStatus.Assigning;
                    sessionEntity.UpdatedAt = now;
                    UnitOfWork.SessionRepository.Update(sessionEntity);
                    await UnitOfWork.SaveChangesAsync();
                }
            }

            return _mapper.Map<IReadOnlyList<AssignmentBM>>(updatedList);
        }
    }
}
