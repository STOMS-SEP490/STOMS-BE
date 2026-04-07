using Microsoft.EntityFrameworkCore.Storage;
using STOMS.Repository.DBContext;
using STOMS.Repository.Repositories.Interfaces;
using System;
using System.Threading.Tasks;

namespace STOMS.Repository.UnitOfWork;

public interface IUnitOfWork : IDisposable
{
    STOMSContext DbContext { get; }
    
    IGenericRepository<TEntity> Repository<TEntity>() where TEntity : class;

    // Strong-typed repositories (based on your image)

    IAssignmentRepository AssignmentRepository { get; }
    IAttachmentRepository AttachmentRepository { get; }
    IAttendanceRepository AttendanceRepository { get; }
    IAuditLogRepository AuditLogRepository { get; }
    IAuthSessionRepository AuthSessionRepository { get; }
    IBorrowingRepository BorrowingRepository { get; }
    ICategoryRepository CategoryRepository { get; }
    IContractRepository ContractRepository { get; }
    ICourseRepository CourseRepository { get; }
    ICourseSubjectRepository CourseSubjectRepository { get; }
    IEquipmentBorrowingRepository EquipmentBorrowingRepository { get; }
    IEquipmentRepository EquipmentRepository { get; }
    IEquipmentReservationRepository EquipmentReservationRepository { get; }
    IEventRepository EventRepository { get; }
    IEventSessionRepository EventSessionRepository { get; }
    IEventSessionSkillRepository EventSessionSkillRepository { get; }
    IEventSessionTopicRepository EventSessionTopicRepository { get; }
    IMemberRepository MemberRepository { get; }
    IMemberSkillRepository MemberSkillRepository { get; }
    INotificationRepository NotificationRepository { get; }
    IRequestRepository RequestRepository { get; }
    IReservationRepository ReservationRepository { get; }
    IRoleRepository RoleRepository { get; }
    ISessionRepository SessionRepository { get; }
    ISkillRepository SkillRepository { get; }
    ISubjectRepository SubjectRepository { get; }
    ISubjectSessionRepository SubjectSessionRepository { get; }
    ISubjectSkillRepository SubjectSkillRepository { get; }
    ITaskReportRepository TaskReportRepository { get; }
    ITeamRepository TeamRepository { get; }
    ITeamSessionRepository TeamSessionRepository { get; }
    ITeamTopicRepository TeamTopicRepository { get; }
    ITopicRepository TopicRepository { get; }
    ITransactionRepository TransactionRepository { get; }
    IExpenseRepository ExpenseRepository { get; }
    IWalletRepository WalletRepository { get; }
    IContributionRepository ContributionRepository { get; }
    IUserDeviceRepository UserDeviceRepository { get; }
    IUserRepository UserRepository { get; }
    IDashboardRepository DashboardRepository { get; }

    Task<IDbContextTransaction> BeginTransactionAsync();

    Task<int> SaveChangesAsync();
}


