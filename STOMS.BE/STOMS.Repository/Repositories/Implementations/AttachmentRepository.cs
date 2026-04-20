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
    public class AttachmentRepository : EntityRepository<Attachment>, IAttachmentRepository
    {
        private readonly STOMSContext _dbContext;

        public AttachmentRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<(IReadOnlyList<Attachment> Items, int Total)>
    GetPagedWithDetailsAsync(
        Attachment? filter,
        int pageNumber,
        int pageSize)
        {
            var query = _dbContext.Attachments
                .AsNoTracking()
                .Include(x => x.Request)
                .AsQueryable();

            if (filter != null)
            {
                // Filter theo AttachmentId
                if (filter.AttachmentId > 0)
                    query = query.Where(x => x.AttachmentId == filter.AttachmentId);

                // Filter theo RequestId
                if (filter.RequestId > 0)
                    query = query.Where(x => x.RequestId == filter.RequestId);

                // Filter theo UploadedByMemberId
                if (filter.UploadedByMemberId > 0)
                    query = query.Where(x => x.UploadedByMemberId == filter.UploadedByMemberId);

                // Filter theo FileName (Contains + ignore case)
                if (!string.IsNullOrWhiteSpace(filter.FileName))
                    query = query.Where(x =>
                        x.FileName.ToLower()
                        .Contains(filter.FileName.ToLower()));

                // Filter theo UploadedAt (so sánh theo Date)
                if (filter.UploadedAt.HasValue)
                    query = query.Where(x =>
                        x.UploadedAt.HasValue &&
                        x.UploadedAt.Value.Date ==
                        filter.UploadedAt.Value.Date);
            }

            // Tổng record
            var total = await query.CountAsync();

            // Paging
            var items = await query
                .OrderByDescending(x => x.UploadedAt ?? DateTime.MinValue)
                .ThenByDescending(x => x.AttachmentId)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

    }
}
