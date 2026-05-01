using AutoMapper;
using CloudinaryDotNet.Core;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Repository.Models;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Helpers;

namespace STOMS.API.Mapping
{
    public class MapperProfile : Profile
    {
        public MapperProfile()
        {
            // Assignment
            CreateMap<AssignmentCreateRequest, AssignmentBM>().ReverseMap();
            CreateMap<AssignmentFilterRequest, AssignmentBM>().ReverseMap();
            CreateMap<AssignmentUpdateRequest, AssignmentBM>().ReverseMap();
            CreateMap<AssignmentBM, AssignmentResponse>().ReverseMap();
            CreateMap<AssignMemberItemRequest, AssignMemberItemBM>().ReverseMap();

            // Attachment
            CreateMap<AttachmentFilterRequest, AttachmentBM>().ReverseMap();
            CreateMap<AttachmentCreateRequest, AttachmentBM>().ReverseMap();
            CreateMap<AttachmentUpdateRequest, AttachmentBM>().ReverseMap();
            CreateMap<AttachmentBM, AttachmentResponse>().ReverseMap();

            // Attendance
            CreateMap<AttendanceCreateRequest, AttendanceBM>().ReverseMap();
            CreateMap<AttendanceUpdateRequest, AttendanceBM>().ReverseMap();
            CreateMap<AttendanceFilterRequest, AttendanceBM>().ReverseMap();
            CreateMap<MemberBM, AttendanceMemberBasicResponse>()
                .ForMember(dest => dest.Email,
                    opt => opt.MapFrom(src => src.User != null ? src.User.Email : null));
            CreateMap<SessionBM, AttendanceSessionResponse>();
            CreateMap<AttendanceBM, AttendanceResponse>()
                .ForMember(dest => dest.Member,
                    opt => opt.MapFrom(src => src.Member))
                .ForMember(dest => dest.Session,
                    opt => opt.MapFrom(src => src.Session))
                .ReverseMap();

            // AuditLog
            CreateMap<AuditLogFilterRequest, AuditLogBM>().ReverseMap();
            CreateMap<AuditLogFilterRequest, AuditLogFilterBM>();
            CreateMap<AuditLogBM, AuditLogResponse>()
            .ForMember(dest => dest.User, opt => opt.MapFrom(src => new MemberBorrowingResponse
            {
                MemberId = src.User.Member.MemberId,
                UserId = src.User.UserId,
                Email = src.User.Email,
                AvatarUrl = src.User.Member.AvatarUrl,
                FullName = src.User.Member.FullName,
                Phone = src.User.Member.Phone,
            }));

            // AuthSession
            CreateMap<AuthSessionFilterRequest, AuthSessionBM>().ReverseMap();
            CreateMap<AuthSessionBM, AuthSessionResponse>().ReverseMap();

            // Borrowing
            CreateMap<BorrowingCreateRequest, BorrowingBM>()
                .ForMember(dest => dest.EquipmentBorrowings,
        opt => opt.MapFrom(src => src.EquipmentItems));
            CreateMap<BorrowingInfoUpdateRequest, BorrowingBM>();
            CreateMap<BorrowingStatusUpdateRequest, BorrowingBM>();

            CreateMap<BorrowingFilterRequest, BorrowingBM>()
                // Raw filter strings -> BM filter strings (service sẽ parse)
                .ForMember(dest => dest.StatusFilter, opt => opt.MapFrom(src => src.Status))
                .ForMember(dest => dest.ReturnedDueDateFilter, opt => opt.MapFrom(src => src.ReturnedDueDate))
                .ForMember(dest => dest.CreatedAtFilter, opt => opt.MapFrom(src => src.CreatedAt))
                .ForMember(dest => dest.EquipmentIdFilter, opt => opt.MapFrom(src => src.EquipmentId))
                // Prevent invalid auto-mapping (string -> enum/DateTime?)
                .ForMember(dest => dest.Status, opt => opt.Ignore())
                .ForMember(dest => dest.ReturnedDueDate, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ReverseMap();
            CreateMap<BorrowingBM, BorrowingResponse>()
                .ForMember(dest => dest.BorrowingEquipmentDetail,
            opt => opt.MapFrom(src => src.EquipmentBorrowings))
                .ForMember(dest => dest.TotalEquipments,
               opt => opt.MapFrom(src => (src.EquipmentBorrowings != null
                ? src.EquipmentBorrowings.Count
                : 0)))
                .ForMember(dest => dest.Session,
            opt => opt.MapFrom(src => src.Sessions));

            // Category
            CreateMap<CategoryCreateRequest, CategoryBM>().ReverseMap();
            CreateMap<CategoryUpdateRequest, CategoryBM>().ReverseMap();
            CreateMap<CategoryFilterRequest, CategoryBM>().ReverseMap();
            CreateMap<CategoryBM, CategoryResponse>()
                .ForMember(
                    dest => dest.TotalEquipment,
                    opt => opt.MapFrom(src => src.Equipment != null ? src.Equipment.Count : 0)
                );
            CreateMap<EquipmentBM, CategoryEquipmentItem>().ReverseMap();
            CreateMap<CategoryBM, CategoryFilterResponse>()
                .ForMember(
                    dest => dest.TotalEquipment,
                    opt => opt.MapFrom(src => src.Equipment != null ? src.Equipment.Count : 0)
                );
            // Contract
            CreateMap<ContractCreateRequest, ContractBM>().ReverseMap();
            CreateMap<ContractInfoUpdateRequest, ContractBM>().ReverseMap();
            CreateMap<ContractFilterRequest, ContractBM>().ReverseMap();
            CreateMap<ContractBM, ContractResponse>().ForMember(dest => dest.CreatedByUser, opt => opt.MapFrom(src => src.CreatedByMember.User))
                .ForMember(dest => dest.Request, opt => opt.MapFrom(src => src.Session.Request));
            CreateMap<ContractBM, ContractItemResponse>();

            // Course
            CreateMap<CourseCreateRequest, CourseBM>().ReverseMap();
            CreateMap<CourseUpdateRequest, CourseBM>().ReverseMap();
            CreateMap<CourseFilterRequest, CourseBM>().ReverseMap();
            CreateMap<CourseBM, CourseResponse>()
                .ForMember(dest => dest.Requests, opt => opt.MapFrom(src => src.Requests));
            CreateMap<CourseSubjectItemRequest, CourseSubjectBM>()
                .ForMember(dest => dest.CourseId, opt => opt.Ignore())
                .ForMember(dest => dest.Course, opt => opt.Ignore())
                .ForMember(dest => dest.Subject, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore());

            // CourseSubject
            CreateMap<CourseSubjectCreateRequest, CourseSubjectBM>().ReverseMap();
            CreateMap<CourseSubjectFilterRequest, CourseSubjectBM>().ReverseMap();
            CreateMap<CourseSubjectBM, CourseSubjectResponse>().ReverseMap();

            // Equipment
            CreateMap<EquipmentCreateRequest, EquipmentBM>().ReverseMap();
            CreateMap<EquipmentInfoUpdateRequest, EquipmentBM>().ReverseMap();
            CreateMap<EquipmentFilterRequest, EquipmentBM>().ReverseMap();
            CreateMap<EquipmentBM, EquipmentResponse>()
                .ForMember(dest => dest.CategoryName,
                    opt => opt.MapFrom(src => src.Category.CategoryName))
                //.ForMember(dest => dest.HistoryBorrowings,
                //    opt => opt.MapFrom(src => src.AllEquipmentBorrowings
                //        .Where(eb => eb.Borrowing != null)
                //        .Select(eb => eb.Borrowing)
                //        .DistinctBy(b => b.BorrowingId)
                //        .ToList()))
                .ForMember(dest => dest.CurrentBorrowings,
                    opt => opt.MapFrom(src => src.EquipmentBorrowings))
                .ForMember(dest => dest.UpcomingReservations,
                    opt => opt.MapFrom(src => src.UpcomingReservations));

            CreateMap<EquipmentBM, EquipmentBorrowingDetailResponse>()
                .ForMember(dest => dest.CategoryId,
                    opt => opt.MapFrom(src => src.Category.CategoryId))
                .ForMember(dest => dest.CategoryName,
                    opt => opt.MapFrom(src => src.Category.CategoryName));

            CreateMap<EquipmentBM, EquipmentItemResponse>()
               .ForMember(dest => dest.CategoryId,
                   opt => opt.MapFrom(src => src.Category.CategoryId))
               .ForMember(dest => dest.CategoryName,
                   opt => opt.MapFrom(src => src.Category.CategoryName));

            // Equipment Borrowing
            // Create request hiện là batch EquipmentIds -> controller gọi service trực tiếp, không map sang BM
            CreateMap<BorrowingEquipmentCreateItem, EquipmentBorrowingBM>().ReverseMap();
            CreateMap<EquipmentBorrowingUpdateRequest, EquipmentBorrowingBM>().ReverseMap();
            CreateMap<EquipmentBorrowingFilterRequest, EquipmentBorrowingBM>().ReverseMap();
            CreateMap<EquipmentBorrowingBM, EquipmentBorrowingResponse>().ReverseMap();
            CreateMap<EquipmentBorrowingBM, EquipmentBorrowingItemResponse>()
                .ForMember(dest => dest.ReceivedByMemberName,
                    opt => opt.MapFrom(src => src.ReceivedByMember != null ? src.ReceivedByMember.FullName : null))
                .ForMember(dest => dest.ReturnedDueDate,
                    opt => opt.MapFrom(src => src.Borrowing != null ? src.Borrowing.ReturnedDueDate : null))
                .ForMember(dest => dest.BorrowingDescription,
                    opt => opt.MapFrom(src => src.Borrowing != null ? src.Borrowing.Description : null))
                .ForMember(dest => dest.BorrowingNote,
                    opt => opt.MapFrom(src => src.Borrowing != null ? src.Borrowing.Note : null))
                .ForMember(dest => dest.BorrowedByMemberId,
                    opt => opt.MapFrom(src => src.Borrowing != null ? src.Borrowing.BorrowedByMemberId : (long?)null))
                .ForMember(dest => dest.BorrowedByMemberName,
                    opt => opt.MapFrom(src =>
                        src.Borrowing != null && src.Borrowing.BorrowedByMember != null
                            ? src.Borrowing.BorrowedByMember.FullName
                            : null))
                .ForMember(dest => dest.LentByMemberId,
                    opt => opt.MapFrom(src => src.Borrowing != null ? src.Borrowing.LentByMemberId : (long?)null))
                .ForMember(dest => dest.LentByMemberName,
                    opt => opt.MapFrom(src =>
                        src.Borrowing != null && src.Borrowing.LentByMember != null
                            ? src.Borrowing.LentByMember.FullName
                            : null))
                .ForMember(dest => dest.Sessions,
                    opt => opt.MapFrom(src => src.Borrowing != null ? src.Borrowing.Sessions : null));
            CreateMap<EquipmentBorrowingBM, BorrowingEquipmentItemResponse>();
            CreateMap<EquipmentBorrowingUpdateRequest, EquipmentBorrowingUpdateBM>();
            CreateMap<EquipmentBorrowingUpdateItem, EquipmentBorrowingUpdateItemBM>();

            // Equipment Reservation
            CreateMap<EquipmentReservationCreateRequest, EquipmentReservationBM>().ReverseMap();
            CreateMap<EquipmentReservationFilterRequest, EquipmentReservationBM>().ReverseMap();
            CreateMap<EquipmentReservationBM, EquipmentReservationResponse>().ReverseMap();
            CreateMap<EquipmentReservationBM, EquipmentReservationInfoResponse>()
                .ForMember(dest => dest.CreatedByMemberName,
                    opt => opt.MapFrom(src =>
                        src.Reservation != null && src.Reservation.CreatedByMember != null
                            ? src.Reservation.CreatedByMember.FullName
                            : null))
                .ForMember(dest => dest.StartAt,
                    opt => opt.MapFrom(src => src.Reservation != null ? src.Reservation.StartAt : null))
                .ForMember(dest => dest.EndAt,
                    opt => opt.MapFrom(src => src.Reservation != null ? src.Reservation.EndAt : null))
                .ForMember(dest => dest.CreatedAt,
                    opt => opt.MapFrom(src => src.Reservation != null ? src.Reservation.CreatedAt : null))
                .ForMember(dest => dest.CreatedByMemberId,
                    opt => opt.MapFrom(src => src.Reservation != null ? src.Reservation.CreatedByMemberId : null))
                .ForMember(dest => dest.Sessions,
                    opt => opt.MapFrom(src => src.Reservation != null ? src.Reservation.Sessions : null));
            CreateMap<EquipmentReservationBM, EquipmentReservationItemResponse>();

            // ReservationBM → EquipmentReservationInfoResponse (dùng cho UpcomingReservations)
            CreateMap<ReservationBM, EquipmentReservationInfoResponse>()
                .ForMember(dest => dest.ReservationId,
                    opt => opt.MapFrom(src => src.ReservationId))
                .ForMember(dest => dest.StartAt,
                    opt => opt.MapFrom(src => src.StartAt))
                .ForMember(dest => dest.EndAt,
                    opt => opt.MapFrom(src => src.EndAt))
                .ForMember(dest => dest.CreatedAt,
                    opt => opt.MapFrom(src => src.CreatedAt))
                .ForMember(dest => dest.CreatedByMemberId,
                    opt => opt.MapFrom(src => src.CreatedByMemberId))
                .ForMember(dest => dest.CreatedByMemberName,
                    opt => opt.MapFrom(src => src.CreatedByMember != null ? src.CreatedByMember.FullName : null))
                .ForMember(dest => dest.Sessions,
                    opt => opt.MapFrom(src => src.Sessions));

            CreateMap<SessionBM, EquipmentRelatedSessionResponse>()
                .ForMember(dest => dest.RequestCode,
                    opt => opt.MapFrom(src => src.Request != null ? src.Request.RequestCode : null))
                .ForMember(dest => dest.RequestId,
                    opt => opt.MapFrom(src => src.RequestId > 0 ? src.RequestId : (long?)null));


            // Event
            CreateMap<EventCreateRequest, EventBM>().ReverseMap();
            CreateMap<EventUpdateRequest, EventBM>().ReverseMap();
            CreateMap<EventFilterRequest, EventBM>()
                .ForMember(dest => dest.IsActiveFilter, opt => opt.MapFrom(src => src.IsActive))
                .ForMember(dest => dest.IsActive, opt => opt.Ignore());
            CreateMap<EventBM, EventResponse>().ReverseMap();

            // Event Session
            CreateMap<EventSessionItemRequest, EventSessionBM>();
            CreateMap<EventSessionCreateRequest, EventSessionBM>().ReverseMap();
            CreateMap<EventSessionUpdateRequest, EventSessionBM>().ReverseMap();
            CreateMap<EventSessionFilterRequest, EventSessionBM>().ReverseMap();
            CreateMap<EventSessionBM, EventSessionResponse>().ReverseMap();

            // Event Session Skill
            CreateMap<EventSessionSkillCreateRequest, EventSessionSkillBM>().ReverseMap();
            CreateMap<EventSessionSkillFilterRequest, EventSessionSkillBM>().ReverseMap();
            CreateMap<EventSessionSkillBM, EventSessionSkillResponse>()
                .ForMember(dest => dest.SkillName, opt => opt.MapFrom(src => src.Skill != null ? src.Skill.SkillName : null))
                .ReverseMap();

            // Event Session Topic
            CreateMap<EventSessionTopicCreateRequest, EventSessionTopicBM>().ReverseMap();
            CreateMap<EventSessionTopicFilterRequest, EventSessionTopicBM>().ReverseMap();
            CreateMap<EventSessionTopicBM, EventSessionTopicResponse>()
                .ForMember(dest => dest.TopicName, opt => opt.MapFrom(src => src.Topic != null ? src.Topic.TopicName : null))
                .ReverseMap();

            // Subject
            CreateMap<SubjectSessionItemRequest, SubjectSessionBM>();
            CreateMap<SubjectCreateRequest, SubjectBM>().ReverseMap();
            CreateMap<SubjectUpdateRequest, SubjectBM>().ReverseMap();
            CreateMap<SubjectFilterRequest, SubjectBM>().ReverseMap();
            CreateMap<SubjectBM, SubjectResponse>()
                .ForMember(dest => dest.TopicName, opt => opt.MapFrom(src => src.Topic != null ? src.Topic.TopicName : null))
                .ForMember(dest => dest.Requests, opt => opt.MapFrom(src => src.Requests));

            // Subject Session
            CreateMap<SubjectSessionCreateRequest, SubjectSessionBM>().ReverseMap();
            CreateMap<SubjectSessionUpdateRequest, SubjectSessionBM>().ReverseMap();
            CreateMap<SubjectSessionFilterRequest, SubjectSessionBM>().ReverseMap();
            CreateMap<SubjectSessionBM, SubjectSessionResponse>().ReverseMap();
            CreateMap<SubjectSessionBM, SubjectSessionLiteResponse>()
                 .ForMember(dest => dest.TopicName,
                     opt => opt.MapFrom(src =>
                         src.Subject != null && src.Subject.Topic != null
                             ? src.Subject.Topic.TopicName
                             : null));
            // Subject Skill
            CreateMap<SubjectSkillCreateRequest, SubjectSkillBM>().ReverseMap();
            CreateMap<SubjectSkillFilterRequest, SubjectSkillBM>().ReverseMap();
            CreateMap<SubjectSkillBM, SubjectSkillResponse>().ReverseMap();

            // Team
            CreateMap<TeamCreateRequest, TeamBM>().ReverseMap();
            CreateMap<TeamUpdateRequest, TeamBM>().ReverseMap();
            CreateMap<TeamFilterRequest, TeamBM>().ReverseMap();
            CreateMap<TeamBM, TeamResponse>()
                   .ForMember(dest => dest.TotalMembers, opt => opt.MapFrom(src => src.TotalMembers))
                .ForMember(dest => dest.LeaderMemberName, opt => opt.MapFrom(src => src.LeaderMember != null ? src.LeaderMember.FullName : null))
                .ReverseMap()
                .ForSourceMember(src => src.LeaderMemberName, opt => opt.DoNotValidate());
            CreateMap<TeamBM, TeamBorrowingResponse>().ReverseMap();
            CreateMap<TeamAttendanceBM, TeamBorrowingResponse>();
            CreateMap<TeamDetailBM, TeamDetailResponse>();
            CreateMap<TeamMemberBM, TeamMemberItem>();
            CreateMap<TeamTopicItemBM, TeamTopicItem>();
            // TeamBM -> TeamDetailResponse
            CreateMap<TeamBM, TeamDetailResponse>()
                   .ForMember(dest => dest.TotalMembers, opt => opt.MapFrom(src => src.TotalMembers))
             .ForMember(dest => dest.Members, opt => opt.MapFrom(src => src.Members.ToList()))
             .ForMember(dest => dest.LeaderMemberName, opt => opt.MapFrom(src => src.LeaderMember != null ? src.LeaderMember.FullName : null))
             .ForMember(dest => dest.Topics, opt => opt.MapFrom(src => src.TeamTopics));
            CreateMap<TeamTopicBM, TeamTopicItem>()
            .ForMember(dest => dest.TopicName,
                opt => opt.MapFrom(src => src.Topic.TopicName));
            CreateMap<MemberBM, TeamMemberItem>()
     .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.User.Email))
     .ForMember(dest => dest.RoleId, opt => opt.MapFrom(src => src.RoleId ?? (src.User != null ? src.User.RoleId : 0)))
     .ForMember(dest => dest.Skills, opt => opt.MapFrom(src => src.MemberSkills));
            CreateMap<MemberSkillBM, MemberSkillItem>()
    .ForMember(dest => dest.SkillId, opt => opt.MapFrom(src => src.Skill.SkillId))
    .ForMember(dest => dest.SkillName, opt => opt.MapFrom(src => src.Skill.SkillName))
    .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Skill.Description))
    .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => src.IsActive));
            // Team Session
            CreateMap<TeamSessionCreateRequest, TeamSessionBM>().ReverseMap();
            CreateMap<TeamSessionUpdateRequest, TeamSessionBM>().ReverseMap();
            CreateMap<TeamSessionFilterRequest, TeamSessionBM>().ReverseMap();
            CreateMap<TeamSessionBM, TeamSessionResponse>().ReverseMap();

            // Team Topic
            CreateMap<TeamTopicCreateRequest, TeamTopicBM>().ReverseMap();
            CreateMap<TeamTopicFilterRequest, TeamTopicBM>().ReverseMap();
            CreateMap<TeamTopicBM, TeamTopicResponse>()
                .ForMember(dest => dest.TopicName, opt => opt.MapFrom(src => src.Topic != null ? src.Topic.TopicName : null))
                .ReverseMap();

            // Topic
            CreateMap<TopicCreateRequest, TopicBM>().ReverseMap();
            CreateMap<TopicUpdateRequest, TopicBM>().ReverseMap();
            CreateMap<TopicFilterRequest, TopicBM>().ReverseMap();
            CreateMap<TopicBM, TopicResponse>().ReverseMap();
            CreateMap<TopicDetailBM, TopicDetailResponse>();
            CreateMap<TopicEventGroupItemBM, TopicEventGroupItemResponse>();
            CreateMap<TopicEventSessionItemBM, TopicEventSessionItemResponse>();
            CreateMap<TopicSubjectItemBM, TopicSubjectItemResponse>();
            CreateMap<TopicTeamItemBM, TopicTeamItemResponse>();
            CreateMap<TopicLeaderMemberItemBM, TopicLeaderMemberItemResponse>();

            // Skill
            CreateMap<SkillCreateRequest, SkillBM>().ReverseMap();
            CreateMap<SkillUpdateRequest, SkillBM>().ReverseMap();
            CreateMap<SkillFilterRequest, SkillBM>().ReverseMap();
            CreateMap<SkillBM, SkillResponse>().ReverseMap();
            CreateMap<SkillRelatedMemberBM, SkillRelatedMemberResponse>();
            CreateMap<SkillRelatedSubjectBM, SkillRelatedSubjectResponse>();
            CreateMap<SkillRelatedEventBM, SkillRelatedEventResponse>();

            // Session
            CreateMap<SessionCreateRequest, SessionBM>().ReverseMap();
            CreateMap<SessionUpdateRequest, SessionBM>().ReverseMap();
            CreateMap<SessionFilterRequest, SessionBM>().ReverseMap();
            CreateMap<SessionBM, SessionResponse>()
                    // Event Skills
                    .ForMember(dest => dest.EventSessionSkill,
                        opt => opt.MapFrom(src =>
                            src.EventSession != null
                                ? src.EventSession.EventSessionSkills
                                : new List<EventSessionSkillBM>()))

                    // Subject Skills
                    .ForMember(dest => dest.SubjectSkill,
                        opt => opt.MapFrom(src =>
                            src.SubjectSession != null && src.SubjectSession.Subject != null
                                ? src.SubjectSession.Subject.SubjectSkills
                                                : new List<SubjectSkillBM>()))
                    // SubjectSession (lite) 
                    .ForMember(dest => dest.SubjectSession,
                        opt => opt.MapFrom(src => src.SubjectSession))
                    // Event (lite)
                    .ForMember(dest => dest.EventSession,
                        opt => opt.MapFrom(src => src.EventSession))
                    // Request (lite)
                    .ForMember(dest => dest.Request,
                        opt => opt.MapFrom(src => src.Request));

            CreateMap<EventSessionTopicBM, EventSessionTopicLiteResponse>()
    .ForMember(dest => dest.TopicName,
        opt => opt.MapFrom(src => src.Topic.TopicName));

            CreateMap<EventSessionBM, EventSessionLiteResponse>()
                .ForMember(dest => dest.Topics,
                    opt => opt.MapFrom(src =>
                        src.EventSessionTopics ?? Enumerable.Empty<EventSessionTopicBM>()));

            CreateMap<UserBM, UserEmailOnlyResponse>()
                .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.Email ?? string.Empty));
            CreateMap<MemberSkillBM, MemberSkillLiteResponse>()
                .ForMember(dest => dest.SkillName, opt => opt.MapFrom(src => src.Skill != null ? src.Skill.SkillName ?? string.Empty : string.Empty));
            CreateMap<MemberBM, MemberWithEmailAndSkillsResponse>()
                .ForMember(dest => dest.FullName, opt => opt.MapFrom(src => src.FullName ?? string.Empty));
            CreateMap<AssignmentBM, AssignmentDetailsResponse>();
            CreateMap<SessionBM, SessionDetailsResponse>();
            CreateMap<SessionBM, SessionContractItemResponse>()
                         .ForMember(dest => dest.SessionTitle, opt => opt.MapFrom(src =>
                             src.SubjectSession != null && src.SubjectSession.Title != null
                                 ? src.SubjectSession.Title
                                 : src.EventSession != null && src.EventSession.Title != null
                                     ? src.EventSession.Title
                                         : string.Empty
                         ));
            CreateMap<SessionBM, SessionReservationResponse>();
            CreateMap<SessionBM, DashboardTeachingHistoryItemResponse>()
                 .ForMember(dest => dest.SessionTitle, opt => opt.MapFrom(src =>
                     src.SubjectSession != null && src.SubjectSession.Title != null
                         ? src.SubjectSession.Title
                         : src.EventSession != null && src.EventSession.Title != null
                             ? src.EventSession.Title
                             : string.Empty
                 ))
                 .ForMember(dest => dest.Request, opt => opt.MapFrom(src => src.Request))
                    .ForMember(dest => dest.Role,
                            opt => opt.MapFrom((src, dest, _, context) =>
                                src.Assignments
                                    .FirstOrDefault(a => a.StaffMemberId == (long)context.Items["memberId"])
                                    ?.StaffRole ?? string.Empty))
                  .ForMember(dest => dest.Contract,
                     opt => opt.MapFrom((src, dest, _, context) =>
                         src.Contracts.FirstOrDefault(c =>
                             c.CreatedByMemberId == (long)context.Items["memberId"])));
            CreateMap<SessionAttendanceBM, SessionAttendanceResponse>()
            .ForMember(
                dest => dest.Status,
                opt => opt.MapFrom(src => src.Status.ToString())
            );
            CreateMap<CancelSessionsRequest, CancelSessionsBM>();
            // TaskReport
            CreateMap<TaskReportCreateRequest, TaskReportBM>().ReverseMap();
            CreateMap<TaskReportUpdateRequest, TaskReportBM>().ReverseMap();
            CreateMap<TaskReportFilterRequest, TaskReportBM>().ReverseMap();
            CreateMap<MemberBM, TaskReportMemberBasicResponse>();
            CreateMap<TaskReportBM, TaskReportResponse>()
                .ForMember(dest => dest.ApprovedByMemberId,
                    opt => opt.MapFrom(src =>
                        src.ApprovedByMember != null ? (long?)src.ApprovedByMember.MemberId : null))
                .ForMember(dest => dest.SessionTitle, opt => opt.MapFrom(src =>
                    src.Session != null
                        ? (src.Session.SubjectSession != null
                            ? src.Session.SubjectSession.Title
                            : src.Session.EventSession != null
                                ? src.Session.EventSession.Title
                                : null)
                        : null
                ))
                .ForMember(dest => dest.RequestName, opt => opt.MapFrom(src =>
                    src.Request != null
                        ? src.Request.RequestName
                        : null
                ));
            CreateMap<TaskReportResponse, TaskReportBM>()
                .ForMember(dest => dest.ApprovedByMember, opt => opt.Ignore());

            // Notification
            CreateMap<NotificationCreateRequest, NotificationBM>().ReverseMap();
            CreateMap<NotificationUpdateRequest, NotificationBM>().ReverseMap();
            CreateMap<NotificationFilterRequest, NotificationBM>().ReverseMap();
            CreateMap<NotificationBM, NotificationResponse>().ReverseMap();

            // Request
            CreateMap<RequestSessionCreateItem, SessionBM>()
                .ForMember(dest => dest.StartAt,
                    opt => opt.MapFrom(src => src.StartAt ?? default))
                .ForMember(dest => dest.EndAt,
                    opt => opt.MapFrom(src => src.EndAt ?? default));
            CreateMap<RequestAttachmentCreateItem, AttachmentBM>()
                .ForMember(dest => dest.RequestId, opt => opt.Ignore())
                .ForMember(dest => dest.AttachmentId, opt => opt.Ignore())
                .ForMember(dest => dest.UploadedAt, opt => opt.Ignore())
                .ForMember(dest => dest.Request, opt => opt.Ignore())
                .ForMember(dest => dest.UploadedByMember, opt => opt.Ignore());
            CreateMap<RequestCreateRequest, RequestBM>()
                .ForMember(dest => dest.SessionsRequired, opt => opt.MapFrom(src => src.Sessions != null ? src.Sessions.Count : 0));
            CreateMap<RequestUpdateRequest, RequestBM>()
                .ForMember(dest => dest.SessionsRequired, opt => opt.MapFrom(src => src.Sessions != null ? src.Sessions.Count : 0))
                .ForMember(dest => dest.RequestCode, opt => opt.Ignore());
            CreateMap<RequestFilterRequest, RequestFilterBM>().ReverseMap();
            CreateMap<CourseBM, RequestCourseInfoResponse>();
            CreateMap<SubjectBM, RequestSubjectInfoResponse>();
            CreateMap<EventBM, RequestEventInfoResponse>();
            CreateMap<MemberBM, RequestProgramCoordinatorResponse>()
                .ForMember(dest => dest.Email,
                    opt => opt.MapFrom(src => src.User != null ? src.User.Email : null));
            CreateMap<RequestBM, RequestResponse>();
            CreateMap<RequestBM, RequestContractItemResponse>();

            // Reservation
            CreateMap<ReservationCreateRequest, ReservationBM>()
                .ForMember(dest => dest.EquipmentReservations, opt => opt.MapFrom(src => src.Equipment))
                .ForMember(dest => dest.StartAt, opt => opt.Ignore())
                .ForMember(dest => dest.EndAt, opt => opt.Ignore())
                .ForMember(dest => dest.StartAtInput, opt => opt.MapFrom(src => src.StartAt))
                .ForMember(dest => dest.EndAtInput, opt => opt.MapFrom(src => src.EndAt));
            CreateMap<ReservationUpdateRequest, ReservationBM>().ForMember(dest => dest.EquipmentReservations, opt => opt.MapFrom(src => src.Equipment));
            CreateMap<ReservationFilterRequest, ReservationBM>().ReverseMap();
            CreateMap<ReservationBM, ReservationResponse>().ForMember(dest => dest.CreatedByUser, opt => opt.MapFrom(src => src.CreatedByMember))
                .ForMember(dest => dest.EquipmentReservations, opt => opt.MapFrom(src => src.EquipmentReservations))
                .ForMember(dest => dest.Sessions, opt => opt.MapFrom(src => src.Sessions))
                .ForMember(dest => dest.TotalEquipments,
                    opt => opt.MapFrom(src =>
                        src.TotalEquipments > 0
                            ? src.TotalEquipments
                            : (src.EquipmentReservations != null
                                ? src.EquipmentReservations.Count
                                : 0)))
                .ForMember(dest => dest.IsTemporarilyCancelled,
                            opt => opt.MapFrom(src => src.IsTemporarilyCancelled));
            CreateMap<ReservationBM, EquipmentReservationInfoResponse>()
                .ForMember(dest => dest.CreatedByMemberName,
                    opt => opt.MapFrom(src => src.CreatedByMember != null ? src.CreatedByMember.FullName : null))
                .ForMember(dest => dest.Sessions,
                    opt => opt.MapFrom(src => src.Sessions));
            CreateMap<CheckAvailabilityRequest, CheckAvailabilityBM>();
            CreateMap<EquipmentReservationItemCreateRequest, EquipmentReservationBM>();

            // Role
            CreateMap<RoleFilterRequest, RoleBM>().ReverseMap();
            CreateMap<RoleCreateRequest, RoleBM>().ReverseMap();
            CreateMap<RoleUpdateRequest, RoleBM>().ReverseMap();
            // Tránh vòng lặp Role <-> User <-> Role khi serialize
            CreateMap<RoleBM, RoleResponse>()
                .ForMember(dest => dest.Users, opt => opt.Ignore())
                .ReverseMap();

            // Transaction
            CreateMap<TransactionCreateRequest, TransactionBM>().ReverseMap();
            CreateMap<TransactionUpdateRequest, TransactionBM>().ReverseMap();
            CreateMap<TransactionFilterRequest, TransactionBM>().ReverseMap();
            // Mapping mặc định (list/filter): không map các field detail (Contributions/Expenses lite)
            CreateMap<TransactionBM, TransactionResponse>()
                .ForMember(dest => dest.Contributions, opt => opt.Ignore())
                .ForMember(dest => dest.Expenses, opt => opt.Ignore())
                .ReverseMap()
                .ForMember(dest => dest.Contributions, opt => opt.Ignore())
                .ForMember(dest => dest.Expenses, opt => opt.Ignore());
            CreateMap<TransactionDetailBM, TransactionResponse>()
                .ForMember(dest => dest.Contributions,
                    opt => opt.MapFrom(src => src.ContributionItems))
                .ForMember(dest => dest.Expenses,
                    opt => opt.MapFrom(src => src.ExpenseItems));
            CreateMap<TransactionContributionItemBM, TransactionContributionItemResponse>();
            CreateMap<TransactionExpenseItemBM, TransactionExpenseItemResponse>();
            CreateMap<TransactionExpenseTaskReportItemBM, TransactionExpenseTaskReportItemResponse>();

            // Expense
            CreateMap<ExpenseCreateRequest, ExpenseBM>().ReverseMap();
            CreateMap<ExpenseUpdateRequest, ExpenseBM>();
            CreateMap<ExpenseFilterRequest, ExpenseBM>().ReverseMap();
            CreateMap<ExpenseBM, ExpenseResponse>()
                .ForMember(dest => dest.TaskReport, opt => opt.MapFrom(src => (TaskReportResponse)null))
                 .ForMember(dest => dest.CreateByMember, opt => opt.MapFrom(src => src.TaskReport.Member))
                .ReverseMap();

            // Wallet
            CreateMap<WalletCreateRequest, WalletBM>().ReverseMap();
            CreateMap<WalletUpdateRequest, WalletBM>().ReverseMap();
            CreateMap<WalletFilterRequest, WalletBM>().ReverseMap();
            // Mapping mặc định: không map Wallet.Transactions để tránh map sâu/vòng lặp khi Wallet lồng trong TransactionResponse
            CreateMap<WalletBM, WalletResponse>()
                .ForMember(dest => dest.Transactions, opt => opt.Ignore())
                .ReverseMap()
                .ForMember(dest => dest.Transactions, opt => opt.Ignore());

            CreateMap<WalletDetailBM, WalletResponse>()
                .ForMember(dest => dest.Transactions,
                    opt => opt.MapFrom(src => src.TransactionItems));

            // Contribution
            CreateMap<ContributionCreateRequest, ContributionBM>().ReverseMap();
            CreateMap<ContributionUpdateRequest, ContributionBM>().ReverseMap();
            CreateMap<ContributionFilterRequest, ContributionBM>().ReverseMap();
            CreateMap<ContributionBM, ContributionResponse>().ReverseMap();

            // Member
            CreateMap<MemberCreateRequest, MemberBM>()
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.MemberId, opt => opt.Ignore())
                .ForMember(dest => dest.RoleId, opt => opt.MapFrom(src => src.RoleId))
                .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.Email))
                .ForMember(dest => dest.FullName, opt => opt.MapFrom(src => src.FullName))
                .ForMember(dest => dest.Phone, opt => opt.MapFrom(src => src.Phone ?? string.Empty))
                .ForMember(dest => dest.Address, opt => opt.MapFrom(src => src.Address ?? string.Empty))
                .ForMember(dest => dest.Cin, opt => opt.MapFrom(src => src.Cin ?? string.Empty))
                .ForMember(dest => dest.BankCode, opt => opt.MapFrom(src => src.BankCode ?? string.Empty))
                .ForMember(dest => dest.BankName, opt => opt.MapFrom(src => src.BankName ?? string.Empty))
                .ForMember(dest => dest.TaxNumber, opt => opt.MapFrom(src => src.TaxNumber ?? string.Empty))
                .ForMember(dest => dest.TeamId, opt => opt.Ignore())
                .ForMember(dest => dest.AvatarUrl, opt => opt.Ignore());
            CreateMap<MemberUpdateRequest, MemberBM>()
                .ForMember(dest => dest.TeamId, opt => opt.Ignore())
                .ForMember(dest => dest.AvatarUrl, opt => opt.Ignore());
            CreateMap<MemberManagerUpdateRequest, MemberBM>()
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.MemberId, opt => opt.Ignore())
                .ForMember(dest => dest.Email, opt => opt.Ignore())
                .ForMember(dest => dest.RoleId, opt => opt.Ignore())
                .ForMember(dest => dest.TeamId, opt => opt.Ignore())
                .ForMember(dest => dest.AvatarUrl, opt => opt.Ignore())
                .ForMember(dest => dest.TaxNumber, opt => opt.MapFrom(src => src.TaxNumber ?? string.Empty));
            CreateMap<MemberFilterRequest, MemberBM>().ReverseMap();
            CreateMap<MemberBM, MemberResponse>()
                .ForMember(dest => dest.Email,
                    opt => opt.MapFrom(src => src.Email ?? (src.User != null ? src.User.Email : null)))
                 .ForMember(dest => dest.IsActive,
                    opt => opt.MapFrom(src => src.User != null && src.User.IsActive == true))
                .ForMember(dest => dest.UserCreatedAt,
                    opt => opt.MapFrom(src => src.User != null ? src.User.CreatedAt : null))
                .ForMember(dest => dest.UserUpdatedAt,
                    opt => opt.MapFrom(src => src.User != null ? src.User.UpdatedAt : null))
                .ForMember(dest => dest.UserLockedAt,
                    opt => opt.MapFrom(src => src.User != null ? src.User.LockedAt : null))
                .ForMember(dest => dest.RoleId,
                    opt => opt.MapFrom(src => src.RoleId))
                .ForMember(dest => dest.Skills,
                    opt => opt.MapFrom(src =>
                        (src.MemberSkills ?? Array.Empty<MemberSkillBM>())
                            .Where(ms => ms.Skill != null && ms.Skill.IsActive == true)))
                .ReverseMap()
                .ForMember(dest => dest.User, opt => opt.Ignore());

            CreateMap<MemberSuggestionSkillBM, MemberSuggestionSkillResponse>().ReverseMap();
            CreateMap<MemberConflictSessionBM, MemberConflictSessionResponse>().ReverseMap();
            CreateMap<MemberSuggestionItemBM, MemberSuggestionItemResponse>().ReverseMap();
            CreateMap<SuggestedStaffBM, SuggestedStaffResponse>().ReverseMap();
            CreateMap<SuitableTeamSuggestionBM, SuitableTeamSuggestionResponse>()
                .ForMember(dest => dest.Topics, opt => opt.MapFrom(src => src.Topics))
                .ReverseMap();
            
            // Member -> SuggestedStaffBM mapping for staff suggestions
            CreateMap<Member, SuggestedStaffBM>()
                .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.User != null ? src.User.Email : null))
                .ForMember(dest => dest.RoleId, opt => opt.MapFrom(src => src.RoleId))
                .ForMember(dest => dest.RoleName, opt => opt.MapFrom(src => src.Role != null ? src.Role.RoleName : string.Empty))
                .ForMember(dest => dest.TeamId, opt => opt.MapFrom(src => src.TeamId))
                .ForMember(dest => dest.TeamName, opt => opt.MapFrom(src => src.Team != null ? src.Team.TeamName : null))
                .ForMember(dest => dest.Skills, opt => opt.MapFrom(src => 
                    src.MemberSkills != null 
                        ? src.MemberSkills.Where(ms => ms.Skill != null).Select(ms => new MemberSuggestionSkillBM
                        {
                            SkillId = ms.Skill.SkillId,
                            SkillName = ms.Skill.SkillName
                        }).ToList()
                        : new List<MemberSuggestionSkillBM>()))
                .ForMember(dest => dest.SkillMatchCount, opt => opt.Ignore())
                .ForMember(dest => dest.AssignmentCountIn30Days, opt => opt.Ignore());
            
            // Request Approval Warning mappings
            CreateMap<RequestApprovalWarningBM, RequestApprovalWarningResponse>();
            CreateMap<SessionStaffWarningBM, SessionStaffWarningResponse>();
            CreateMap<TeamAvailabilityBM, TeamAvailabilityResponse>();
            CreateMap<MemberBM, Member>()
                .ForMember(dest => dest.MemberId, opt => opt.Ignore())
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.MapFrom(_ => VietnamTimeHelper.Now()))
                .ForMember(dest => dest.TeamId, opt =>
                {
                    opt.PreCondition(src => src.TeamId > 0);
                    opt.MapFrom(src => src.TeamId);
                })
                .ForMember(dest => dest.AvatarUrl, opt =>
                {
                    opt.PreCondition(src => !string.IsNullOrEmpty(src.AvatarUrl));
                    opt.MapFrom(src => src.AvatarUrl);
                });

            CreateMap<MemberAttendanceBM, MemberBorrowingResponse>();
            CreateMap<MemberTeachingScheduleRequest, MemberTeachingScheduleBM>();
            CreateMap<MemberTeachingScheduleBMResponse, MemberTeachingScheduleResponse>();
            CreateMap<RequestScheduleBM, RequestScheduleItem>();
            CreateMap<MemberScheduleBM, MemberScheduleItem>();
            CreateMap<RequestBM, RequestScheduleItem>();

            // MemberSkill
            CreateMap<MemberSkillFilterRequest, MemberSkillBM>()
                .ForMember(dest => dest.MemberId, opt => opt.MapFrom(src => src.MemberId ?? 0))
                .ForMember(dest => dest.SkillId, opt => opt.MapFrom(src => src.SkillId ?? 0));
            CreateMap<MemberSkillCreateRequest, MemberSkillBM>().ReverseMap();
            CreateMap<MemberSkillBM, MemberSkillResponse>().ReverseMap();
            CreateMap<MemberBM, MemberContractItemResponse>();
            CreateMap<MemberBM, MemberBorrowingResponse>()
             .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.Email ?? (src.User != null ? src.User.Email : null)));
            CreateMap<MemberBM, CreateByUserReservationResponse>()
            .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.Email ?? (src.User != null ? src.User.Email : null)));
            CreateMap<EventSessionSkillBM, EventSessionSkillResponse>()
                .ForMember(dest => dest.SkillName,
                    opt => opt.MapFrom(src => src.Skill.SkillName))
                .ForMember(dest => dest.Skill, opt => opt.Ignore());
            CreateMap<SubjectSkillBM, SubjectSkillResponse>()
    .ForMember(dest => dest.SkillName,
        opt => opt.MapFrom(src => src.Skill.SkillName))
     .ForMember(dest => dest.Skill, opt => opt.Ignore())
    .ForMember(dest => dest.Subject, opt => opt.Ignore());
            // User
            CreateMap<UserCreateRequest, UserBM>().ReverseMap();
            CreateMap<UserUpdateRequest, UserBM>()
                .ForMember(dest => dest.PasswordHash, opt => opt.Ignore())
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.LockedAt, opt => opt.Ignore());
            CreateMap<UserFilterRequest, UserBM>().ReverseMap();
            CreateMap<UserBulkItemRequest, UserBulkItemBM>();
            CreateMap<UserBM, UserResponse>()
                .ForMember(dest => dest.MemberId, opt => opt.MapFrom(src => src.Member.MemberId))
                .ForMember(dest => dest.AvatarUrl, opt => opt.MapFrom(src => src.Member.AvatarUrl))
                .ForMember(dest => dest.Member, opt => opt.Ignore())
                .ReverseMap();
            // Khi Map(userBM, existing) trong UpdateAsync: không ghi đè khóa chính và mật khẩu (PUT user chỉ Email, Role, IsActive)
            CreateMap<UserBM, User>()
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                // Không cho phép map/mutation các navigation để tránh EF hiểu là xóa Member khi PUT user
                .ForMember(dest => dest.Member, opt => opt.Ignore())
                .ForMember(dest => dest.Role, opt => opt.Ignore())
                .ForMember(dest => dest.UserDevices, opt => opt.Ignore())
                .ForMember(dest => dest.AuditLogs, opt => opt.Ignore())
                .ForMember(dest => dest.AuthSessions, opt => opt.Ignore())
                .ForMember(dest => dest.UserDevices, opt => opt.Ignore())
                .ForMember(dest => dest.PasswordHash, opt => opt.Condition(src => !string.IsNullOrEmpty(src.PasswordHash)));
            CreateMap<UserBM, UserContractItemResponse>().ForMember(dest => dest.Member, opt => opt.MapFrom(src => src.Member));

            // User Device
            CreateMap<UserDeviceFilterRequest, UserDeviceBM>().ReverseMap();
            CreateMap<UserDeviceBM, UserDeviceResponse>().ReverseMap();

            // Dashboard
            CreateMap<DashboardUsersSummaryBM, DashboardUsersSummaryResponse>().ReverseMap();
            CreateMap<DashboardUserRoleDistributionBM, DashboardUserRoleDistributionResponse>().ReverseMap();
            CreateMap<DashboardUsersOverviewBM, DashboardUsersOverviewResponse>().ReverseMap();
            CreateMap<DashboardTeachingHistoryItemBM, DashboardTeachingHistoryItemResponse>()
                .ForMember(dest => dest.Request, opt => opt.MapFrom(src => src.Request))
                 .ForMember(dest => dest.Contract, opt => opt.MapFrom(src => src.Contract)); ;
            CreateMap<DashboardUserWorkloadBM, DashboardUserWorkloadResponse>().ReverseMap();
            CreateMap<DashboardAttendanceHistoryItemBM, DashboardAttendanceHistoryItemResponse>();
            CreateMap<DashboardTeamStatisticsBM, DashboardTeamStatisticsResponse>();
            CreateMap<DashboardTeamTopicDistributionBM, DashboardTeamTopicDistributionResponse>();
            CreateMap<DashboardEquipmentStatisticsBM, DashboardEquipmentStatisticsResponse>();
            CreateMap<DashboardEquipmentCategoryDistributionBM, DashboardEquipmentCategoryDistributionResponse>();
            CreateMap<DashboardCourseSummaryBM, DashboardCourseSummaryResponse>();
            CreateMap<DashboardSubjectTopicDistributionBM, DashboardSubjectTopicDistributionResponse>();
            CreateMap<DashboardSubjectSessionStatisticsBM, DashboardSubjectSessionStatisticsResponse>();
            CreateMap<DashboardSessionDistributionBM, DashboardSessionDistributionResponse>();
            CreateMap<DashboardPopularCourseBM, DashboardPopularCourseResponse>();
            CreateMap<DashboardEventSummaryBM, DashboardEventSummaryResponse>();
            CreateMap<DashboardEventStatusDistributionBM, DashboardEventStatusDistributionResponse>();
            CreateMap<DashboardEventSessionStatisticsBM, DashboardEventSessionStatisticsResponse>();
            CreateMap<DashboardEventSessionDistributionBM, DashboardEventSessionDistributionResponse>();
            CreateMap<DashboardUpcomingEventBM, DashboardUpcomingEventResponse>();
            CreateMap<DashboardContractSummaryBM, DashboardContractSummaryResponse>();
            CreateMap<DashboardContractValueStatisticsBM, DashboardContractValueStatisticsResponse>();
            CreateMap<DashboardMemberContractSummaryRequest, DashboardMemberContractBM>();
            CreateMap<DashboardMemberInfoBM, DashboardMemberInfoResponse>();
            CreateMap<DashboardMemberContractItemBM, DashboardMemberContractItemResponse>();
            CreateMap<DashboardMemberContractSummaryBM, DashboardMemberContractSummaryResponse>();
            CreateMap<DashboardSkillStatisticsBM, DashboardSkillStatisticsResponse>();
            CreateMap<SkillDistributionItemBM, SkillDistributionItem>();
            CreateMap<DashboardWalletSummaryBM, DashboardWalletSummaryResponse>();
            CreateMap<DashboardWalletRequest, DashboardWalletBMRequest>();
            CreateMap<DashboardWalletMetricsBM, DashboardWalletMetricsResponse>();
            CreateMap<DashboardWalletTopContributorsRequest, DashboardWalletTopContributorsBM>();
            CreateMap<DashboardWalletTopContributorsResultBM, DashboardWalletTopContributorsResponse>();
            CreateMap<DashboardWalletContributorBM, DashboardWalletContributorResponse>();
            CreateMap<DashboardRequestSummaryBM, DashboardRequestSummaryResponse>();
            CreateMap<DashboardSessionSummaryBM, DashboardSessionSummaryResponse>();
            CreateMap<DashboardSessionRequestRequest, DashboardSessionRequestBM>();

            CreateMap(typeof(PagedResult<>), typeof(PagedResponse<>));

        }
    }
}
