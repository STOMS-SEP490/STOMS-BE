using Microsoft.EntityFrameworkCore.Storage;
using STOMS.Repository.DBContext;
using STOMS.Repository.Repositories.Implementations;
using STOMS.Repository.Repositories.Interfaces;
using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;

namespace STOMS.Repository.UnitOfWork;

public class UnitOfWork : IUnitOfWork
{
    private readonly STOMSContext _dbContext;
    private readonly ConcurrentDictionary<Type, object> _repositories = new();

    // Strong-typed repositories backing fields
    private IAssignmentRepository _assignmentRepository;
    private IAttachmentRepository _attachmentRepository;
    private IAttendanceRepository _attendanceRepository;
    private IAuditLogRepository _auditLogRepository;
    private IAuthSessionRepository _authSessionRepository;
    private IBorrowingRepository _borrowingRepository;
    private ICategoryRepository _categoryRepository;
    private IContractRepository _contractRepository;
    private ICourseRepository _courseRepository;
    private ICourseSubjectRepository _courseSubjectRepository;
    private IEquipmentBorrowingRepository _equipmentBorrowingRepository;
    private IEquipmentRepository _equipmentRepository;
    private IEquipmentReservationRepository _equipmentReservationRepository;
    private IEventRepository _eventRepository;
    private IEventSessionRepository _eventSessionRepository;
    private IEventSessionSkillRepository _eventSessionSkillRepository;
    private IEventSessionTopicRepository _eventSessionTopicRepository;
    private IMemberRepository _memberRepository;
    private IMemberSkillRepository _memberSkillRepository;
    private INotificationRepository _notificationRepository;
    private IRequestRepository _requestRepository;
    private IReservationRepository _reservationRepository;
    private IRoleRepository _roleRepository;
    private ISessionRepository _sessionRepository;
    private ISkillRepository _skillRepository;
    private ISubjectRepository _subjectRepository;
    private ISubjectSessionRepository _subjectSessionRepository;
    private ISubjectSkillRepository _subjectSkillRepository;
    private ITaskReportRepository _taskReportRepository;
    private ITeamRepository _teamRepository;
    private ITeamSessionRepository _teamSessionRepository;
    private ITeamTopicRepository _teamTopicRepository;
    private ITopicRepository _topicRepository;
    private ITransactionRepository _transactionRepository;
    private IExpenseRepository _expenseRepository;
    private IWalletRepository _walletRepository;
    private IContributionRepository _contributionRepository;
    private IUserDeviceRepository _userDeviceRepository;
    private IUserRepository _userRepository;
    private IDashboardRepository _dashboardRepository;


    public UnitOfWork(STOMSContext dbContext)
    {
        _dbContext = dbContext;
    }

    public STOMSContext DbContext => _dbContext;

    public IGenericRepository<TEntity> Repository<TEntity>() where TEntity : class
    {
        var type = typeof(TEntity);
        if (_repositories.ContainsKey(type))
        {
            return (IGenericRepository<TEntity>)_repositories[type];
        }

        var repository = new GenericRepository<TEntity>(_dbContext);
        _repositories[type] = repository;
        return repository;
    }

    // Strong-typed repositories properties (lazy load)

    public IAssignmentRepository AssignmentRepository
        => _assignmentRepository ??= new AssignmentRepository(_dbContext);

    public IAttachmentRepository AttachmentRepository
        => _attachmentRepository ??= new AttachmentRepository(_dbContext);

    public IAttendanceRepository AttendanceRepository
        => _attendanceRepository ??= new AttendanceRepository(_dbContext);

    public IAuditLogRepository AuditLogRepository
        => _auditLogRepository ??= new AuditLogRepository(_dbContext);

    public IAuthSessionRepository AuthSessionRepository
        => _authSessionRepository ??= new AuthSessionRepository(_dbContext);

    public IBorrowingRepository BorrowingRepository
        => _borrowingRepository ??= new BorrowingRepository(_dbContext);

    public ICategoryRepository CategoryRepository
        => _categoryRepository ??= new CategoryRepository(_dbContext);

    public IContractRepository ContractRepository
        => _contractRepository ??= new ContractRepository(_dbContext);

    public ICourseRepository CourseRepository
        => _courseRepository ??= new CourseRepository(_dbContext);

    public ICourseSubjectRepository CourseSubjectRepository
        => _courseSubjectRepository ??= new CourseSubjectRepository(_dbContext);

    public IEquipmentBorrowingRepository EquipmentBorrowingRepository
        => _equipmentBorrowingRepository ??= new EquipmentBorrowingRepository(_dbContext);

    public IEquipmentRepository EquipmentRepository
        => _equipmentRepository ??= new EquipmentRepository(_dbContext);

    public IEquipmentReservationRepository EquipmentReservationRepository
        => _equipmentReservationRepository ??= new EquipmentReservationRepository(_dbContext);

    public IEventRepository EventRepository
        => _eventRepository ??= new EventRepository(_dbContext);

    public IEventSessionRepository EventSessionRepository
        => _eventSessionRepository ??= new EventSessionRepository(_dbContext);

    public IEventSessionSkillRepository EventSessionSkillRepository
        => _eventSessionSkillRepository ??= new EventSessionSkillRepository(_dbContext);

    public IEventSessionTopicRepository EventSessionTopicRepository
        => _eventSessionTopicRepository ??= new EventSessionTopicRepository(_dbContext);

    public IMemberRepository MemberRepository
        => _memberRepository ??= new MemberRepository(_dbContext);

    public IMemberSkillRepository MemberSkillRepository
        => _memberSkillRepository ??= new MemberSkillRepository(_dbContext);

    public INotificationRepository NotificationRepository
        => _notificationRepository ??= new NotificationRepository(_dbContext);

    public IRequestRepository RequestRepository
        => _requestRepository ??= new RequestRepository(_dbContext);

    public IReservationRepository ReservationRepository
        => _reservationRepository ??= new ReservationRepository(_dbContext);

    public IRoleRepository RoleRepository
        => _roleRepository ??= new RoleRepository(_dbContext);

    public ISessionRepository SessionRepository
        => _sessionRepository ??= new SessionRepository(_dbContext);

    public ISkillRepository SkillRepository
        => _skillRepository ??= new SkillRepository(_dbContext);

    public ISubjectRepository SubjectRepository
        => _subjectRepository ??= new SubjectRepository(_dbContext);

    public ISubjectSessionRepository SubjectSessionRepository
        => _subjectSessionRepository ??= new SubjectSessionRepository(_dbContext);

    public ISubjectSkillRepository SubjectSkillRepository
        => _subjectSkillRepository ??= new SubjectSkillRepository(_dbContext);

    public ITaskReportRepository TaskReportRepository
        => _taskReportRepository ??= new TaskReportRepository(_dbContext);

    public ITeamRepository TeamRepository
        => _teamRepository ??= new TeamRepository(_dbContext);

    public ITeamSessionRepository TeamSessionRepository
        => _teamSessionRepository ??= new TeamSessionRepository(_dbContext);

    public ITeamTopicRepository TeamTopicRepository
        => _teamTopicRepository ??= new TeamTopicRepository(_dbContext);

    public ITopicRepository TopicRepository
        => _topicRepository ??= new TopicRepository(_dbContext);

    public ITransactionRepository TransactionRepository
        => _transactionRepository ??= new TransactionRepository(_dbContext);

    public IExpenseRepository ExpenseRepository
        => _expenseRepository ??= new ExpenseRepository(_dbContext);

    public IWalletRepository WalletRepository
        => _walletRepository ??= new WalletRepository(_dbContext);

    public IContributionRepository ContributionRepository
        => _contributionRepository ??= new ContributionRepository(_dbContext);

    public IUserDeviceRepository UserDeviceRepository
        => _userDeviceRepository ??= new UserDeviceRepository(_dbContext);

    public IUserRepository UserRepository
        => _userRepository ??= new UserRepository(_dbContext);

    public IDashboardRepository DashboardRepository
        => _dashboardRepository ??= new DashboardRepository(_dbContext);

    public Task<IDbContextTransaction> BeginTransactionAsync()
    {
        return _dbContext.Database.BeginTransactionAsync();
    }

    public Task<int> SaveChangesAsync()
    {
        return _dbContext.SaveChangesAsync();
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }
}


