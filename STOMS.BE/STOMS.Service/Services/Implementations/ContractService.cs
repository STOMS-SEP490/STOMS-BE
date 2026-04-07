using AutoMapper;
using Microsoft.EntityFrameworkCore;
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
    public class ContractService : CrudService<Contract, ContractBM>, IContractService
    {
        private readonly IMapper _mapper;
        private readonly IUnitOfWork _unitOfWork;

        public ContractService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
            _unitOfWork = unitOfWork;
        }

        protected override IEntityRepository<Contract> GetRepository()
            => UnitOfWork.ContractRepository;

        public async Task<PagedResult<ContractBM>> GetPagedFilteredByCreatedAtRangeAsync(
            ContractBM filter,
            DateTime? startAt,
            DateTime? endAt,
            int pageNumber,
            int pageSize)
        {
            var repoFilter = _mapper.Map<Contract>(filter);

            var (entities, total) =
                await _unitOfWork.ContractRepository.GetPagedWithDetailsByCreatedAtRangeAsync(
                    repoFilter,
                    startAt,
                    endAt,
                    pageNumber,
                    pageSize);

            var items = _mapper.Map<IReadOnlyList<ContractBM>>(entities);
            var totalPages = (int)Math.Ceiling((double)total / pageSize);

            return new PagedResult<ContractBM>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = total,
                TotalPages = totalPages,
                Items = items
            };
        }

        public override async Task<ContractBM> CreateAsync(ContractBM model)
        {
            // Validate Required + Trim
            if (model.CreatedByMemberId <= 0)
                throw new ArgumentException("CreatedByMemberId là bắt buộc");

            if (model.SessionId <= 0)
                throw new ArgumentException("SessionId là bắt buộc");

            if (string.IsNullOrWhiteSpace(model.ContractCode))
                throw new ArgumentException("ContractCode là bắt buộc");

            model.ContractCode = model.ContractCode.Trim();

            // Validate Length ≤ 255
            if (model.ContractCode.Length > 255)
                throw new ArgumentException("ContractCode tối đa 255 ký tự");

            // Validate Amount
            if (model.Amount.HasValue && model.Amount < 0)
                throw new ArgumentException("Amount phải ≥ 0");

            // Validate Duplicate ContractCode
            var codeExists = await UnitOfWork.ContractRepository.IsContractCodeExistsAsync(model.ContractCode);

            if (codeExists)
                throw new ArgumentException("ContractCode đã tồn tại");

            // Validate FK tồn tại
            var member = await UnitOfWork.MemberRepository.GetByIdAsync(model.CreatedByMemberId);

            if (member == null)
                throw new ArgumentException("CreatedByMemberId không tồn tại");

            var session = await UnitOfWork.SessionRepository.GetByIdAsync(model.SessionId);

            if (session == null)
                throw new ArgumentException("SessionId không tồn tại");

            // Check Session đã kết thúc chưa
            if (session.Status != (short)SessionStatus.Completed)
                throw new ArgumentException(
                    "Session chưa kết thúc, không thể tạo hợp đồng");

            // Check Assignment tồn tại
            var assigned = await UnitOfWork.AssignmentRepository.IsStaffAssignedToSessionAsync(model.SessionId, member.MemberId);

            if (!assigned)
                throw new ArgumentException(
                    "Member chưa được phân công dạy session này");

            // Check Attendance
            var attended = await UnitOfWork.AttendanceRepository.HasCompletedAttendanceAsync(model.SessionId, member.MemberId);

            if (!attended)
                throw new ArgumentException(
                    "Member chưa điểm danh nên không thể tạo hợp đồng");

            // Check Contract đã tồn tại chưa (1 member / 1 session)
            var contractExists = await UnitOfWork.ContractRepository.ExistsByMemberAndSessionAsync(model.SessionId, member.MemberId);

            if (contractExists)
                throw new ArgumentException(
                    "Member đã có hợp đồng cho session này");


            //  Default value
            model.IsPaid = false;
            model.CreatedAt = VietnamTimeHelper.Now();

            // Transaction
            await using var transaction =
                await UnitOfWork.BeginTransactionAsync();

            try
            {
                var created = await base.CreateAsync(model);

                if (created == null)
                    return null;

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                // Trả detail
                return await GetByIdAsync(created.ContractId);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public override async Task<ContractBM> UpdateAsync(long id, ContractBM model)
        {
            //  Lấy contract hiện tại
            var existing = await UnitOfWork.ContractRepository.GetByIdAsync(id);

            if (existing == null)
                throw new ArgumentException("Contract không tồn tại");

            // Check đã nhận tiền chưa
            if (existing.IsPaid == true)
                throw new ArgumentException(
                    "Hợp đồng đã ở trạng thái được thanh toán, không thể cập nhật");

            // Validate Required + Trim
            if (string.IsNullOrWhiteSpace(model.ContractCode))
                throw new ArgumentException("ContractCode là bắt buộc");

            model.ContractCode = model.ContractCode.Trim();

            if (model.ContractCode.Length > 255)
                throw new ArgumentException("ContractCode tối đa 255 ký tự");

            // Validate Amount
            if (model.Amount.HasValue && model.Amount < 0)
                throw new ArgumentException("Amount phải ≥ 0");

            // Check duplicate ContractCode (trừ chính nó)
            var duplicate = await UnitOfWork.ContractRepository.IsContractCodeDuplicateAsync(id, model.ContractCode);

            if (duplicate)
                throw new ArgumentException("ContractCode đã tồn tại");

            // Transaction 
            await using var transaction =
                await UnitOfWork.BeginTransactionAsync();

            try
            {

                // Map data update
                existing.ContractCode = model.ContractCode;
                existing.Amount = model.Amount;
                existing.UpdatedAt = VietnamTimeHelper.Now();

                UnitOfWork.ContractRepository.Update(existing);

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetByIdAsync(existing.ContractId);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<ContractBM> MarkAsPaidAsync(long id)
        {
            var contract = await UnitOfWork.ContractRepository.GetByIdAsync(id);

            if (contract == null)
                throw new ArgumentException("Contract không tồn tại");

            if (contract.IsPaid == true)
                throw new ArgumentException(
                    "Hợp đồng đã ở trạng thái được thanh toán");

            // Transaction 
            await using var transaction =
                await UnitOfWork.BeginTransactionAsync();

            try
            {

                contract.IsPaid = true;
                contract.UpdatedAt = VietnamTimeHelper.Now();

                UnitOfWork.ContractRepository.Update(contract);

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                return await GetByIdAsync(contract.ContractId);

            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }


    }
}
