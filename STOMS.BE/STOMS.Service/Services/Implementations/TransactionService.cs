using AutoMapper;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class TransactionService : CrudService<Transaction, TransactionBM>, ITransactionService
    {
        private readonly IMapper _mapper;
        private readonly IUnitOfWork _unitOfWork;

        public TransactionService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
            _unitOfWork = unitOfWork;
        }

        protected override IEntityRepository<Transaction> GetRepository()
            => UnitOfWork.TransactionRepository;

        public async Task<PagedResult<TransactionBM>> GetPagedFilteredByTransactionDateRangeAsync(
            TransactionBM filter,
            DateTime? startAt,
            DateTime? endAt,
            int pageNumber,
            int pageSize)
        {
            var repoFilter = _mapper.Map<Transaction>(filter);

            var (entities, total) =
                await _unitOfWork.TransactionRepository.GetPagedWithDetailsByTransactionDateRangeAsync(
                    repoFilter,
                    startAt,
                    endAt,
                    pageNumber,
                    pageSize);

            var items = _mapper.Map<IReadOnlyList<TransactionBM>>(entities);
            var totalPages = (int)Math.Ceiling((double)total / pageSize);

            return new PagedResult<TransactionBM>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = total,
                TotalPages = totalPages,
                Items = items
            };
        }

        public async Task<TransactionDetailBM?> GetDetailAsync(long id)
        {
            var entity = await _unitOfWork.TransactionRepository.GetByIdWithDetailsAsync(id);
            if (entity == null)
                return null;

            var baseBm = _mapper.Map<TransactionBM>(entity);

            var detail = new TransactionDetailBM
            {
                TransactionId = baseBm.TransactionId,
                WalletId = baseBm.WalletId,
                Amount = baseBm.Amount,
                TransactionType = baseBm.TransactionType,
                Description = baseBm.Description,
                TransactionDate = baseBm.TransactionDate,
                CreatedBy = baseBm.CreatedBy,
                CreatedAt = baseBm.CreatedAt,
                Wallet = baseBm.Wallet,
                CreatedByMember = baseBm.CreatedByMember,
                Contributions = baseBm.Contributions,
                Expenses = baseBm.Expenses,
            };

            detail.ContributionItems = entity.Contributions?
                .Select(c => new TransactionContributionItemBM
                {
                    ContributionId = c.ContributionId,
                    MemberId = c.MemberId,
                    FullName = c.Member?.FullName,
                    Amount = c.Amount,
                    Description = c.Description,
                    PaymentImg = c.PaymentImg,
                    CreatedAt = c.CreatedAt
                })
                .ToList();

            detail.ExpenseItems = entity.Expenses?
                .Select(e => new TransactionExpenseItemBM
                {
                    ExpenseId = e.ExpenseId,
                    TaskReportId = e.TaskReportId,
                    TaskReport = e.TaskReport == null ? null : new TransactionExpenseTaskReportItemBM
                    {
                        TaskReportId = e.TaskReport.TaskReportId,
                        Title = e.TaskReport.Title,
                        Description = e.TaskReport.Description,
                        StartAt = e.TaskReport.StartAt,
                        EndAt = e.TaskReport.EndAt,
                        SessionId = e.TaskReport.SessionId,
                        SessionNo = e.TaskReport.Session?.SessionNo,
                        RequestCode = e.TaskReport.Session?.Request?.RequestCode
                    },
                    PaymentImg = e.PaymentImg,
                    ApprovedByMemberId = e.ApprovedByMemberId,
                    ApprovedByMemberFullName = e.ApprovedByMember?.FullName,
                    ApprovedAt = e.ApprovedAt,
                    CreatedAt = e.CreatedAt
                })
                .ToList();

            return detail;
        }
    }
}
