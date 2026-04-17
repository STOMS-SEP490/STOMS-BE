using AutoMapper;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Interfaces;
using STOMS.Service.Services.Helpers;
using System;
using System.IO;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations;

public class ContributionService : CrudService<Contribution, ContributionBM>, IContributionService
{
    private readonly IMapper _mapper;
    private readonly IImageStorageService _imageStorageService;
    private readonly INotificationService _notificationService;
    public ContributionService(IUnitOfWork unitOfWork, IMapper mapper, IImageStorageService imageStorageService, INotificationService notificationService)
        : base(unitOfWork, mapper)
    {
        _mapper = mapper;
        _imageStorageService = imageStorageService;
        _notificationService = notificationService;
    }

    protected override IEntityRepository<Contribution> GetRepository()
        => UnitOfWork.ContributionRepository;

    public async Task<ContributionBM> SubmitContributionAsync(
        long walletId,
        long memberId,
        decimal amount,
        string? description,
        Stream paymentImgStream,
        string fileName,
        string contentType,
        long contentLength)
    {
        if (walletId <= 0)
            throw new ArgumentException("WalletId không hợp lệ.");
        if (memberId <= 0)
            throw new ArgumentException("MemberId không hợp lệ.");
        if (amount <= 0)
            throw new ArgumentException("Số tiền đóng góp phải lớn hơn 0.");

        var wallet = await UnitOfWork.WalletRepository.GetByIdAsync(walletId, trackChanges: false);
        if (wallet == null)
            throw new ArgumentException($"Wallet với Id {walletId} không tồn tại.");

        var member = await UnitOfWork.MemberRepository.GetByIdAsync(memberId, trackChanges: false);
        if (member == null)
            throw new ArgumentException("Member không tồn tại.");

        var finalDescription = string.IsNullOrWhiteSpace(description)
            ? $"{member.FullName} đóng góp tiền"
            : description.Trim();

        // Upload payment image via shared ImageStorageService
        var paymentImgUrl = await _imageStorageService.UploadContributionPaymentAsync(
            walletId,
            memberId,
            paymentImgStream,
            fileName,
            contentType,
            contentLength);

        var now = VietnamTimeHelper.Now();

        // Create transaction (type = 2 - CONTRIBUTION per requirement)
        var transaction = new Transaction
        {
            WalletId = walletId,
            Amount = amount,
            Transactiontype = (short)TransactionType.Contribute,
            Description = finalDescription,
            TransactionDate = now,
            CreatedBy = memberId,
            CreatedAt = now
        };
        await UnitOfWork.TransactionRepository.AddAsync(transaction);

        // Create contribution referencing transaction
        var contribution = new Contribution
        {
            MemberId = memberId,
            Transaction = transaction,
            Amount = amount,
            Description = finalDescription,
            PaymentImg = paymentImgUrl,
            CreatedAt = now
        };
        await UnitOfWork.ContributionRepository.AddAsync(contribution);
        await UnitOfWork.SaveChangesAsync();

        // ===== Audit log =====
        var memberDetail = await UnitOfWork.MemberRepository.GetByIdWithDetailsAsync(memberId);
        var actorName = memberDetail?.FullName ?? "Unknown";

        await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
            memberDetail?.UserId ?? throw new NotFoundException("UserId không tồn tại."),
            (short)AuditEntityType.Transaction,
            "CREATE_TRANSACTION",
            $"{actorName} đã đóng góp {amount} vào ví \"{wallet.WalletName}\" (WalletId: {walletId}) " +
            $"(TransactionId: {transaction.TransactionId})",
            transaction.TransactionId
        );

        await UnitOfWork.SaveChangesAsync();

        var managers = await UnitOfWork.MemberRepository.GetMembersByRoleAsync((short)StaffRole.Manager);

        var managerIds = managers.Select(m => m.MemberId)
            .Where(id => id != memberId) // loại người đóng góp nếu cần
            .ToList();

        if (managerIds.Any())
        {
            await _notificationService.SendPushToMembersAsync(
                memberIds: managerIds,
                type: "TRANSACTION",
                title: "Có đóng góp mới",
                message: $"{member.FullName} đã đóng góp {amount:N0} VNĐ vào quỹ \"{wallet.WalletName}\"."
            );
        }

        return _mapper.Map<ContributionBM>(contribution);
    }
}

