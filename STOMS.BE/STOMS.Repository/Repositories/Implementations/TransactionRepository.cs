using Microsoft.EntityFrameworkCore;
using STOMS.Repository.DBContext;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Implementations
{
    public class TransactionRepository : EntityRepository<Transaction>, ITransactionRepository
    {
        private readonly STOMSContext _dbContext;

        public TransactionRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }
        public override async Task<(IReadOnlyList<Transaction> Items, int Total)>
GetPagedWithDetailsAsync(
    Transaction? filter,
    int pageNumber,
    int pageSize)
        {
            var query = _dbContext.Transactions
                .AsNoTracking()

                // ===== Include navigation =====


                .Include(x => x.TaskReport)

                .AsQueryable();

            if (filter != null)
            {
                // ===== TransactionId =====
                if (filter.TransactionId > 0)
                {
                    query = query.Where(x =>
                        x.TransactionId == filter.TransactionId);
                }

                // ===== Amount =====
                if (filter.Amount.HasValue &&
                    filter.Amount > 0)
                {
                    query = query.Where(x =>
                        x.Amount == filter.Amount);
                }

                // ===== FundTotal =====
                if (filter.FundTotal.HasValue &&
                    filter.FundTotal > 0)
                {
                    query = query.Where(x =>
                        x.FundTotal == filter.FundTotal);
                }

                // ===== UserId =====
                if (filter.UserId.HasValue &&
                    filter.UserId > 0)
                {
                    query = query.Where(x =>
                        x.UserId == filter.UserId);
                }

                // ===== TaskReportId =====
                if (filter.TaskReportId.HasValue &&
                    filter.TaskReportId > 0)
                {
                    query = query.Where(x =>
                        x.TaskReportId ==
                        filter.TaskReportId);
                }

                // ===== ApprovedByUserId =====
                if (filter.ApprovedByUserId.HasValue &&
                    filter.ApprovedByUserId > 0)
                {
                    query = query.Where(x =>
                        x.ApprovedByUserId ==
                        filter.ApprovedByUserId);
                }

                // ===== Type =====
                if (!string.IsNullOrWhiteSpace(
                        filter.Type))
                {
                    query = query.Where(x =>
                        x.Type.ToLower() ==
                        filter.Type.ToLower());
                }

                // ===== ApprovalStatus =====
                if (!string.IsNullOrWhiteSpace(
                        filter.ApprovalStatus))
                {
                    query = query.Where(x =>
                        x.ApprovalStatus.ToLower() ==
                        filter.ApprovalStatus.ToLower());
                }

                // ===== Description =====
                if (!string.IsNullOrWhiteSpace(
                        filter.Description))
                {
                    query = query.Where(x =>
                        x.Description.ToLower()
                            .Contains(
                                filter.Description.ToLower()));
                }

                // ===== RejectedReason =====
                if (!string.IsNullOrWhiteSpace(
                        filter.RejectedReason))
                {
                    query = query.Where(x =>
                        x.RejectedReason.ToLower()
                            .Contains(
                                filter.RejectedReason.ToLower()));
                }

                // ===== ApprovedAt =====
                if (filter.ApprovedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.ApprovedAt.HasValue &&
                        x.ApprovedAt.Value.Date ==
                        filter.ApprovedAt.Value.Date);
                }
            }

            // ===== Total =====
            var total = await query.CountAsync();

            // ===== Paging =====
            var items = await query
                .OrderByDescending(x => x.TransactionId)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

    }
}
