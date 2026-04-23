using AutoMapper;
using STOMS.Repository.Models;
using STOMS.Service.BussinessModel;
using System;
namespace STOMS.Service.Services.Helpers
{
    public class ServiceMappingProfile : Profile
    {
        public ServiceMappingProfile()
        {
            CreateMap<Assignment, AssignmentBM>().ReverseMap();
            // TeamId trên BM chỉ dùng filter, không có cột trên entity Assignment
            CreateMap<AssignmentBM, Assignment>()
                .ForSourceMember(s => s.TeamId, opt => opt.DoNotValidate());
            CreateMap<Attachment, AttachmentBM>().ReverseMap();
            CreateMap<Attendance, AttendanceBM>();
            // TeamId trên BM chỉ dùng filter, không có cột trên entity Attendance
            CreateMap<AttendanceBM, Attendance>()
                .ForSourceMember(s => s.TeamId, opt => opt.DoNotValidate());
            CreateMap<AuditLog, AuditLogBM>().ReverseMap();
            CreateMap<AuthSession, AuthSessionBM>().ReverseMap();
            CreateMap<Borrowing, BorrowingBM>().ReverseMap();
            CreateMap<Category, CategoryBM>().ReverseMap();
            // CategoryId là PK tự tăng từ DB, không map từ client/BM khi create/update
            CreateMap<CategoryBM, Category>()
                .ForMember(dest => dest.CategoryId, opt => opt.Ignore());
            CreateMap<Contract, ContractBM>().ReverseMap();
            CreateMap<Course, CourseBM>().ReverseMap();
            CreateMap<CourseSubject, CourseSubjectBM>().ReverseMap();
            CreateMap<Equipment, EquipmentBM>()
                .ForMember(dest => dest.AllEquipmentBorrowings,
                    opt => opt.MapFrom(src => src.EquipmentBorrowings))
                .ForMember(dest => dest.EquipmentBorrowings,
                    opt => opt.MapFrom(src =>
                        src.EquipmentBorrowings
                            .Where(b => b.Status == (short)STOMS.Service.Common.EquipmentBorrowingStatus.Borrowed)
                    ))
                .ForMember(dest => dest.EquipmentReservations,
                    opt => opt.MapFrom(src => src.EquipmentReservations))
                .ForMember(dest => dest.UpcomingReservations,
                    opt => opt.MapFrom(src =>
                        src.EquipmentReservations
                            .Where(r =>
                                r.Reservation != null &&
                                r.Reservation.EndAt >= VietnamTimeHelper.Now() &&
                                r.IsTemporarilyCancelled != true)
                            .Select(r => r.Reservation)
                    ));
            CreateMap<EquipmentBM, Equipment>();
            CreateMap<EquipmentBorrowing, EquipmentBorrowingBM>().ReverseMap();
            CreateMap<EquipmentReservation, EquipmentReservationBM>().ReverseMap();
            CreateMap<Event, EventBM>().ReverseMap();
            CreateMap<TeamTopic, TeamTopicBM>();
            // EventSession: khi update (PUT) chỉ cho sửa Title/Description,
            // không được phép map đè key (EventSessionId) hay FK (EventId).
            CreateMap<EventSession, EventSessionBM>();
            CreateMap<EventSessionBM, EventSession>()
                .ForMember(dest => dest.EventSessionId, opt => opt.Ignore())
                // EventId: cho phép map khi create (có giá trị),
                // nhưng không được overwrite thành null khi update (request không gửi).
                .ForMember(dest => dest.EventId, opt =>
                {
                    opt.PreCondition(src => src.EventId.HasValue);
                    opt.MapFrom(src => src.EventId);
                })
                // Duration/SessionNo: cho phép map khi create (có giá trị),
                // nhưng không được overwrite thành null khi update (request không gửi).
                .ForMember(dest => dest.Duration, opt =>
                {
                    opt.PreCondition(src => src.Duration.HasValue);
                    opt.MapFrom(src => src.Duration);
                })
                .ForMember(dest => dest.SessionNo, opt =>
                {
                    opt.PreCondition(src => src.SessionNo.HasValue);
                    opt.MapFrom(src => src.SessionNo);
                })
                .ForMember(dest => dest.Event, opt => opt.Ignore())
                .ForMember(dest => dest.EventSessionSkills, opt => opt.Ignore())
                .ForMember(dest => dest.EventSessionTopics, opt => opt.Ignore())
                .ForMember(dest => dest.Sessions, opt => opt.Ignore());
            CreateMap<EventSessionSkill, EventSessionSkillBM>().ReverseMap();
            CreateMap<EventSessionTopic, EventSessionTopicBM>().ReverseMap();
            CreateMap<Member, MemberBM>()
                .ForMember(dest => dest.UserRoleId,
                    opt => opt.MapFrom(src => src.User != null ? src.User.RoleId : (long?)null));
            CreateMap<Member, MemberSuggestionItemBM>()
                .ForMember(dest => dest.Email,
                    opt => opt.MapFrom(src => src.Email ?? (src.User != null ? src.User.Email ?? string.Empty : string.Empty)))
                .ForMember(dest => dest.FullName,
                    opt => opt.MapFrom(src => src.FullName ?? string.Empty))
                .ForMember(dest => dest.RoleName,
                    opt => opt.MapFrom(src => src.User != null && src.User.Role != null
                        ? src.User.Role.RoleName ?? string.Empty
                        : string.Empty))
                .ForMember(dest => dest.AvatarUrl,
                    opt => opt.MapFrom(src => src.AvatarUrl ?? string.Empty))
                .ForMember(dest => dest.Skills, opt => opt.MapFrom(src =>
                    src.MemberSkills
                        .Where(ms => ms.IsActive && ms.Skill != null)
                        .Select(ms => ms.Skill)))
                .ForMember(dest => dest.ScheduleConflictNote,
                    opt => opt.MapFrom(_ => string.Empty))
                .ForMember(dest => dest.ConflictSessions,
                    opt => opt.MapFrom(_ => Array.Empty<MemberConflictSessionBM>()));
            CreateMap<Member, SuggestedStaffBM>()
                .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.Email ?? (src.User != null ? src.User.Email ?? string.Empty : string.Empty)))
                .ForMember(dest => dest.FullName, opt => opt.MapFrom(src => src.FullName ?? string.Empty))
                .ForMember(dest => dest.RoleName, opt => opt.MapFrom(src => src.User != null && src.User.Role != null ? src.User.Role.RoleName ?? string.Empty : string.Empty))
                .ForMember(dest => dest.AvatarUrl, opt => opt.MapFrom(src => src.AvatarUrl ?? string.Empty))
                .ForMember(dest => dest.Skills, opt => opt.MapFrom(src =>
                    src.MemberSkills
                        .Where(ms => ms.IsActive && ms.Skill != null)
                        .Select(ms => ms.Skill)))
                .ForMember(dest => dest.SkillMatchCount, opt => opt.Ignore())
                .ForMember(dest => dest.AssignmentCountIn30Days, opt => opt.Ignore());
            CreateMap<Skill, MemberSuggestionSkillBM>()
                .ForMember(dest => dest.SkillId, opt => opt.MapFrom(src => src.SkillId))
                .ForMember(dest => dest.SkillName, opt => opt.MapFrom(src => src.SkillName ?? string.Empty));
            CreateMap<MemberSkill, MemberSkillBM>().ReverseMap();
            CreateMap<Notification, NotificationBM>().ReverseMap();
            CreateMap<Request, RequestBM>().ReverseMap();
            CreateMap<Reservation, ReservationBM>().ReverseMap();
            CreateMap<Role, RoleBM>().ReverseMap();
            CreateMap<Session, SessionBM>().ReverseMap();
            CreateMap<Skill, SkillBM>()
                .ForMember(dest => dest.MembersWithSkill, opt => opt.Ignore())
                .ForMember(dest => dest.SubjectsRequiringSkill, opt => opt.Ignore())
                .ForMember(dest => dest.EventsRequiringSkill, opt => opt.Ignore());
            CreateMap<SkillBM, Skill>()
                .ForMember(dest => dest.SkillId, opt => opt.Ignore())
                // Preserve DB-created timestamp on update (requests don't send it)
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.IsActive, opt =>
                {
                    opt.PreCondition(src => src.IsActive.HasValue);
                    opt.MapFrom(src => src.IsActive!.Value);
                })
                .ForMember(dest => dest.EventSessionSkills, opt => opt.Ignore())
                .ForMember(dest => dest.SubjectSkills, opt => opt.Ignore())
                .ForMember(dest => dest.MemberSkills, opt => opt.Ignore());
            CreateMap<Subject, SubjectBM>();
            CreateMap<SubjectBM, Subject>()
                .ForMember(dest => dest.SubjectId, opt => opt.Ignore())
                .ForMember(dest => dest.CourseSubjects, opt => opt.Ignore())
                .ForMember(dest => dest.Requests, opt => opt.Ignore())
                .ForMember(dest => dest.SubjectSessions, opt => opt.Ignore())
                .ForMember(dest => dest.SubjectSkills, opt => opt.Ignore())
                .ForMember(dest => dest.Topic, opt => opt.Ignore());
            CreateMap<SubjectSession, SubjectSessionBM>();
            CreateMap<SubjectSessionBM, SubjectSession>()
                .ForMember(dest => dest.SubjectSessionId, opt => opt.Ignore())
                .ForMember(dest => dest.Sessions, opt => opt.Ignore())
                .ForMember(dest => dest.Subject, opt => opt.Ignore());
            CreateMap<SubjectSkill, SubjectSkillBM>().ReverseMap();
            CreateMap<TaskReport, TaskReportBM>().ReverseMap();

            // Team
            CreateMap<Team, TeamBM>();
            CreateMap<TeamBM, Team>()
                .ForMember(dest => dest.TeamId, opt => opt.Ignore())
                // Preserve CreatedAt (DB-generated) when updating
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                // Only map UpdatedAt when có giá trị trong BM (update path)
                .ForMember(dest => dest.UpdatedAt, opt =>
                {
                    opt.PreCondition(src => src.UpdatedAt.HasValue);
                    opt.MapFrom(src => src.UpdatedAt);
                })
                .ForMember(dest => dest.Members, opt => opt.Ignore())
                .ForMember(dest => dest.TeamSessions, opt => opt.Ignore())
                .ForMember(dest => dest.TeamTopics, opt => opt.Ignore())
                .ForMember(dest => dest.LeaderMember, opt => opt.Ignore());

            // Team Session / Topic
            CreateMap<TeamSession, TeamSessionBM>().ReverseMap();
            CreateMap<TeamTopic, TeamTopicBM>().ReverseMap();
            CreateMap<Topic, TopicBM>();
            CreateMap<TopicBM, Topic>()
                // Preserve DB-created timestamp on update (requests don't send it)
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.IsActive, opt =>
                {
                    opt.PreCondition(src => src.IsActive.HasValue);
                    opt.MapFrom(src => src.IsActive!.Value);
                })
                .ForMember(dest => dest.EventSessionTopics, opt => opt.Ignore())
                .ForMember(dest => dest.Subjects, opt => opt.Ignore())
                .ForMember(dest => dest.TeamTopics, opt => opt.Ignore());
            // Map tường minh để đảm bảo `CreatedByNavigation` (Entity) -> `CreatedByMember` (BM).
            // Nếu không, AutoMapper có thể không map do lệch tên property.
            CreateMap<Transaction, TransactionBM>()
                .ForMember(dest => dest.CreatedByMember,
                    opt => opt.MapFrom(src => src.CreatedByNavigation))
                .ReverseMap();
            CreateMap<Expense, ExpenseBM>().ReverseMap();
            CreateMap<Wallet, WalletBM>().ReverseMap();
            CreateMap<Contribution, ContributionBM>().ReverseMap();
            CreateMap<User, UserBM>().ReverseMap();
            CreateMap<UserDevice, UserDeviceBM>().ReverseMap();
        }
    }
}
