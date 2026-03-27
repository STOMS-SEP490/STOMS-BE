using AutoMapper;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Interfaces;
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
        private readonly IUnitOfWork _unitOfWork;

        public TopicService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
            _unitOfWork = unitOfWork;
        }

        protected override IEntityRepository<Topic> GetRepository()
            => UnitOfWork.TopicRepository;

        public async Task<PagedResult<TopicBM>> GetPagedFilteredWithIsActiveAsync(
            TopicBM filter,
            bool? isActive,
            int pageNumber,
            int pageSize)
        {
            var repoFilter = _mapper.Map<Topic>(filter);
            var (entities, total) = await _unitOfWork.TopicRepository.GetPagedBasicAsync(
                repoFilter,
                isActive,
                pageNumber,
                pageSize);

            var items = _mapper.Map<IReadOnlyList<TopicBM>>(entities);
            var totalPages = (int)Math.Ceiling((double)total / pageSize);

            return new PagedResult<TopicBM>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = total,
                TotalPages = totalPages,
                Items = items
            };
        }

        public async Task<TopicDetailBM?> GetDetailAsync(long id, bool isManager)
        {
            var topic = await UnitOfWork.TopicRepository.GetByIdWithDetailIncludesAsync(id);
            if (topic == null)
                return null;

            // Non-manager chỉ thấy topic active
            if (!isManager && !topic.IsActive)
                return null;

            var eventItems = topic.EventSessionTopics?
                .Where(est =>
                    est.EventSession != null &&
                    est.EventSession.Event != null &&
                    (isManager || (est.IsActive && est.EventSession.Event.IsActive)))
                .GroupBy(est => new
                {
                    est.EventSession!.EventId,
                    EventCode = est.EventSession!.Event!.EventCode,
                    EventName = est.EventSession!.Event!.EventName
                })
                .Select(g => new TopicEventGroupItemBM
                {
                    EventId = g.Key.EventId,
                    EventCode = g.Key.EventCode,
                    EventName = g.Key.EventName,
                    IsActive = g.Any(x => x.EventSession?.Event?.IsActive == true),
                    EventSessions = g
                        .GroupBy(x => x.EventSessionId)
                        .Select(sg => sg.First())
                        .Select(est => new TopicEventSessionItemBM
                        {
                            EventSessionNo = est.EventSession?.SessionNo,
                            Title = est.EventSession?.Title
                        })
                        .OrderBy(x => x.EventSessionNo)
                        .ToList()
                })
                .OrderBy(x => x.EventCode)
                .ToList() ?? new List<TopicEventGroupItemBM>();

            var subjectItems = topic.Subjects?
                .Where(s => isManager || s.IsActive)
                .Select(s => new TopicSubjectItemBM
                {
                    SubjectId = s.SubjectId,
                    SubjectCode = s.SubjectCode,
                    SubjectName = s.SubjectName,
                    IsActive = s.IsActive
                })
                .ToList() ?? new List<TopicSubjectItemBM>();

            var teamItems = topic.TeamTopics?
                .Where(tt => isManager || tt.IsActive)
                .Select(tt => new TopicTeamItemBM
                {
                    TeamId = tt.TeamId,
                    TeamName = tt.Team?.TeamName,
                    TeamTopicIsActive = tt.IsActive,
                    TeamTopicCreatedAt = tt.CreatedAt,
                    LeaderMember = tt.Team?.LeaderMember == null
                        ? null
                        : new TopicLeaderMemberItemBM
                        {
                            MemberId = tt.Team.LeaderMember.MemberId,
                            FullName = tt.Team.LeaderMember.FullName,
                            AvatarUrl = tt.Team.LeaderMember.AvatarUrl,
                            Email = tt.Team.LeaderMember.User?.Email
                        }
                })
                .ToList() ?? new List<TopicTeamItemBM>();

            return new TopicDetailBM
            {
                TopicId = topic.TopicId,
                TopicName = topic.TopicName,
                Description = topic.Description,
                IsActive = topic.IsActive,
                CreatedAt = topic.CreatedAt,
                Events = eventItems,
                Subjects = subjectItems,
                Teams = teamItems
            };
        }

        public async Task<TopicBM> CreateAsync(TopicBM model, long userId)
        {
            // ===== VALIDATE =====
            if (model == null)
                throw new ArgumentNullException(nameof(model));

            if (string.IsNullOrWhiteSpace(model.TopicName))
                throw new ArgumentException("Tên topic không được để trống.");

            // Check duplicate (optional - nếu bạn cần)
            var isExists = await UnitOfWork.TopicRepository.IsTopicNameExistsAsync(model.TopicName);

            if (isExists)
                throw new ArgumentException("Topic đã tồn tại.");
            // ===== SET DEFAULT =====
            model.IsActive ??= true;
            model.CreatedAt ??= VietnamTimeHelper.Now();

            // ===== CREATE =====
            var created = await base.CreateAsync(model);

            // ===== GET ACTOR =====
            var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);
            var actorName = member?.FullName ?? "Unknown";

            // ===== AUDIT LOG =====
            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                userId,
                (short)AuditEntityType.Topic,
                "CREATE_TOPIC",
                $"{actorName} đã tạo topic \"{created.TopicName}\" " +
                $"(ID: {created.TopicId})",
                created.TopicId
            );

            await UnitOfWork.SaveChangesAsync();
            return await GetByIdAsync(created.TopicId, includeDetails: true);
        }
        public async Task<TopicBM?> ActivateAsync(long id, long userId)
        {
            var repo = GetRepository();

            // ===== GET =====
            var existing = await repo.GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                throw new ArgumentException("Không tìm thấy topic này");

            // ===== CHECK CURRENT STATE =====
            if (existing.IsActive)
                throw new ArgumentException("Topic đã ở trạng thái Active.");

            // ===== UPDATE =====
            existing.IsActive = true;

            // ===== GET ACTOR =====
            var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);
            var actorName = member?.FullName ?? "Unknown";

            // ===== AUDIT LOG =====
            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                userId,
                (short)AuditEntityType.Topic,
                "ACTIVATE_TOPIC",
                $"{actorName} đã kích hoạt topic \"{existing.TopicName}\" (ID: {existing.TopicId})",
                existing.TopicId
            );

            // ===== SAVE =====
            await UnitOfWork.SaveChangesAsync();

            return await GetByIdAsync(id, includeDetails: true);
        }

        public async Task<TopicBM?> DeactivateAsync(long id, long userId)
        {
            var repo = GetRepository();

            // ===== GET =====
            var existing = await repo.GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                throw new ArgumentException("Không tìm thấy topic này");

            // ===== CHECK CURRENT STATE =====
            if (!existing.IsActive)
                throw new ArgumentException("Topic đã ở trạng thái Inactive.");

            // ===== UPDATE =====
            existing.IsActive = false;

            // ===== CASCADE DEACTIVATE + COUNT =====
            var subjectCount = await UnitOfWork.SubjectRepository
                .DeactivateAllByTopicIdAsync(id);

            var teamCount = await UnitOfWork.TeamTopicRepository
                .DeactivateAllByTopicIdAsync(id);

            var eventSessionCount = await UnitOfWork.EventSessionTopicRepository
                .DeactivateAllByTopicIdAsync(id);

            // ===== GET ACTOR =====
            var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);
            var actorName = member?.FullName ?? "Unknown";

            // ===== BUILD DESCRIPTION =====
            var description =
                $"{actorName} đã vô hiệu hóa topic \"{existing.TopicName}\" (ID: {existing.TopicId}). " +
                $"Liên kết bị ảnh hưởng: " +
                $"Subject: {subjectCount}, Team: {teamCount}, EventSession: {eventSessionCount}";

            // ===== AUDIT LOG =====
            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                userId,
                (short)AuditEntityType.Topic,
                "DEACTIVATE_TOPIC",
                description,
                existing.TopicId
            );


            // ===== SAVE =====
            await UnitOfWork.SaveChangesAsync();

            return await GetByIdAsync(id, includeDetails: true);
        }

        public async Task<TopicBM?> UpdateAsync(long id, TopicBM model, long userId)
        {
            // ===== VALIDATE INPUT =====
            if (model == null)
                throw new ArgumentNullException(nameof(model));

            if (string.IsNullOrWhiteSpace(model.TopicName))
                throw new ArgumentException("Tên topic không được để trống.");

            // ===== GET CURRENT =====
            var repo = UnitOfWork.TopicRepository;
            var existing = await repo.GetByIdAsync(id, trackChanges: true);

            if (existing == null)
                throw new ArgumentException("Không tìm thấy topic này");

            // ===== CHECK NO CHANGE (tránh spam log) =====
            var isSameName = existing.TopicName == model.TopicName;
            var isSameDescription = existing.Description == model.Description;

            if (isSameName && isSameDescription)
                throw new ArgumentException("Không có thay đổi nào để cập nhật.");

            // ===== CHECK DUPLICATE NAME =====
            var isExists = await repo.IsTopicNameExistsAsync(model.TopicName, id);
            if (isExists)
                throw new ArgumentException("Tên Topic đã tồn tại.");

            // ===== SAVE OLD VALUES =====
            var oldName = existing.TopicName;
            var oldDescription = existing.Description;

            // ===== UPDATE DATA =====
            existing.TopicName = model.TopicName;
            existing.Description = model.Description;

            // ===== GET ACTOR =====
            var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);
            var actorName = member?.FullName ?? "Unknown";

            // ===== BUILD CHANGE DESCRIPTION =====
            var changes = new List<string>();

            if (!isSameName)
            {
                changes.Add($"Tên chủ đề: \"{oldName}\" thành \"{model.TopicName}\"");
            }

            if (!isSameDescription)
            {
                changes.Add($"Mô tả: \"{oldDescription}\" thành \"{model.Description}\"");
            }

            // ===== CHECK NO CHANGE =====
            if (!changes.Any())
                throw new ArgumentException("Không có thay đổi nào để cập nhật.");

            // ===== AUDIT LOG =====
            var changeText = string.Join(", ", changes);

            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                userId,
                (short)AuditEntityType.Topic,
                "UPDATE_TOPIC",
                $"{actorName} đã cập nhật topic (ID: {existing.TopicId}). Thay đổi: {changeText}",
                existing.TopicId
            );

            // ===== SAVE =====
            await UnitOfWork.SaveChangesAsync();

            // ===== RETURN =====
            return _mapper.Map<TopicBM>(existing);
        }

        public async Task<bool> DeleteAsync(long id, long userId)
        {
            var repo = GetRepository();

            // ===== GET =====
            var existing = await repo.GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                throw new ArgumentException("Không tìm thấy topic này");

            // ===== CHECK RELATIONS =====

            // 1. Check SubjectTopic (Topic thuộc Subject)
            var hasSubject = await UnitOfWork.SubjectRepository.ExistsByTopicIdAsync(id);

            if (hasSubject)
                throw new ArgumentException("Không thể xóa topic vì đang thuộc Subject.");

            // 2. Check TeamTopic
            var hasTeam = await UnitOfWork.TeamTopicRepository.ExistsByTopicIdAsync(id);

            if (hasTeam)
                throw new ArgumentException("Không thể xóa topic vì đang được gán cho Team.");

            // 3. Check EventSessionTopic
            var hasEventSession = await UnitOfWork.EventSessionTopicRepository.ExistsByTopicIdAsync(id);

            if (hasEventSession)
                throw new ArgumentException("Không thể xóa topic vì đang thuộc Event Session.");

            // ===== GET ACTOR =====
            var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);
            var actorName = member?.FullName ?? "Unknown";

            // ===== AUDIT LOG =====
            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                userId,
                (short)AuditEntityType.Topic,
                "DELETE_TOPIC",
                $"{actorName} đã xóa topic \"{existing.TopicName}\" (ID: {existing.TopicId})",
                existing.TopicId
            );

            // ===== DELETE =====
            repo.Delete(existing);

            // ===== SAVE =====
            await UnitOfWork.SaveChangesAsync();

            return true;
        }
    }
}
