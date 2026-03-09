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
            CreateMap<Attachment, AttachmentBM>().ReverseMap();
            CreateMap<Attendance, AttendanceBM>().ReverseMap();
            CreateMap<AuditLog, AuditLogBM>().ReverseMap();
            CreateMap<AuthSession, AuthSessionBM>().ReverseMap();
            CreateMap<Borrowing, BorrowingBM>().ReverseMap();
            CreateMap<Category, CategoryBM>().ReverseMap();
            CreateMap<Contract, ContractBM>().ReverseMap();
            CreateMap<Course, CourseBM>().ReverseMap();
            CreateMap<CourseSubject, CourseSubjectBM>().ReverseMap();
            CreateMap<Equipment, EquipmentBM>()
                .ForMember(dest => dest.EquipmentBorrowings,
                    opt => opt.MapFrom(src =>
                        src.EquipmentBorrowings
                            .Where(b => b.Status == (short)STOMS.Service.Common.EquipmentBorrowingStatus.Borrowed)
                    ))
                .ForMember(dest => dest.UpcomingReservations,
                    opt => opt.MapFrom(src =>
                        src.EquipmentReservations
                            .Where(r =>
                                r.Reservation != null &&
                                r.Reservation.EndAt >= VietnamTimeHelper.Now() &&
                                r.IsTemporarilyCancelled == false)
                            .Select(r => r.Reservation)
                    ));
            CreateMap<EquipmentBM, Equipment>();
            CreateMap<EquipmentBorrowing, EquipmentBorrowingBM>().ReverseMap();
            CreateMap<EquipmentReservation, EquipmentReservationBM>().ReverseMap();
            CreateMap<Event, EventBM>().ReverseMap();
            CreateMap<EventSession, EventSessionBM>().ReverseMap();
            CreateMap<EventSessionSkill, EventSessionSkillBM>().ReverseMap();
            CreateMap<EventSessionTopic, EventSessionTopicBM>().ReverseMap();
            CreateMap<Member, MemberBM>().ReverseMap();
            CreateMap<Member, MemberSuggestionItemBM>()
                .ForMember(dest => dest.FullName, opt => opt.MapFrom(src => src.FullName ?? string.Empty))
                .ForMember(dest => dest.RoleName, opt => opt.MapFrom(src => src.User != null && src.User.Role != null ? src.User.Role.RoleName ?? string.Empty : string.Empty))
                .ForMember(dest => dest.AvatarUrl, opt => opt.MapFrom(src => src.AvatarUrl ?? string.Empty))
                .ForMember(dest => dest.Skills, opt => opt.MapFrom(src =>
                    src.MemberSkills
                        .Where(ms => ms.IsActive && ms.Skill != null)
                        .Select(ms => ms.Skill)))
                .ForMember(dest => dest.ScheduleConflictNote, opt => opt.MapFrom(_ => string.Empty))
                .ForMember(dest => dest.ConflictSessions, opt => opt.MapFrom(_ => Array.Empty<MemberConflictSessionBM>()));
            CreateMap<Member, SuggestedStaffBM>()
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
            CreateMap<Skill, SkillBM>();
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
            CreateMap<Team, TeamBM>().ReverseMap();
            CreateMap<TeamSession, TeamSessionBM>().ReverseMap();
            CreateMap<TeamTopic, TeamTopicBM>().ReverseMap();
            CreateMap<Topic, TopicBM>();
            CreateMap<TopicBM, Topic>()
                .ForMember(dest => dest.TopicId, opt => opt.Ignore())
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
            CreateMap<Transaction, TransactionBM>().ReverseMap();
            CreateMap<User, UserBM>().ReverseMap();
            CreateMap<UserDevice, UserDeviceBM>().ReverseMap();
        }
    }
}
