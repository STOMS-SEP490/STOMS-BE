using AutoMapper;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations;

public class MemberSkillService : IMemberSkillService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public MemberSkillService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<PagedResult<MemberSkillBM>> GetPagedFilteredAsync(MemberSkillBM filter, int pageNumber, int pageSize)
    {
        var filterEntity = filter == null ? null : new MemberSkill
        {
            MemberId = filter.MemberId,
            SkillId = filter.SkillId
        };
        var (items, total) = await _unitOfWork.MemberSkillRepository.GetPagedWithDetailsAsync(filterEntity, pageNumber, pageSize);
        var itemsBM = _mapper.Map<IReadOnlyList<MemberSkillBM>>(items);
        var totalPages = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 0;
        return new PagedResult<MemberSkillBM>
        {
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalItems = total,
            TotalPages = totalPages,
            Items = itemsBM
        };
    }

    public async Task<MemberSkillBM> GetByCompositeKeyAsync(long memberId, long skillId)
    {
        var entity = await _unitOfWork.MemberSkillRepository.GetByCompositeKeyAsync(memberId, skillId);
        if (entity == null)
            return null;
        return _mapper.Map<MemberSkillBM>(entity);
    }

    public async Task<MemberSkillBM> CreateAsync(MemberSkillBM model)
    {
        if (model == null)
            throw new ArgumentNullException(nameof(model));

        var memberExists = await _unitOfWork.MemberRepository.GetByIdAsync(model.MemberId) != null;
        if (!memberExists)
            throw new ArgumentException("Member không tồn tại");

        var skillExists = await _unitOfWork.SkillRepository.GetByIdAsync(model.SkillId) != null;
        if (!skillExists)
            throw new ArgumentException("Skill không tồn tại");

        var existing = await _unitOfWork.MemberSkillRepository.GetByCompositeKeyAsync(model.MemberId, model.SkillId);
        if (existing != null)
            throw new ArgumentException("MemberSkill đã tồn tại với cặp MemberId và SkillId này");

        var entity = new MemberSkill
        {
            MemberId = model.MemberId,
            SkillId = model.SkillId,
            IsActive = true,
            CreatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified)
        };
        await _unitOfWork.MemberSkillRepository.AddAsync(entity);
        await _unitOfWork.SaveChangesAsync();
        return _mapper.Map<MemberSkillBM>(entity);
    }

    public async Task<IReadOnlyList<MemberSkillBM>> CreateManyForMemberAsync(long memberId, IEnumerable<long> skillIds)
    {
        var skillIdList = skillIds?.Distinct().ToList() ?? new List<long>();
        if (skillIdList.Count == 0)
            return Array.Empty<MemberSkillBM>();

        var memberExists = await _unitOfWork.MemberRepository.GetByIdAsync(memberId) != null;
        if (!memberExists)
            throw new ArgumentException("Member không tồn tại");

        await using var transaction = await _unitOfWork.DbContext.Database.BeginTransactionAsync();
        try
        {
            var created = new List<MemberSkillBM>();
            foreach (var skillId in skillIdList)
            {
                var skillExists = await _unitOfWork.SkillRepository.GetByIdAsync(skillId) != null;
                if (!skillExists)
                    throw new ArgumentException($"SkillId {skillId} không tồn tại");

                var alreadyExists = await _unitOfWork.DbContext.MemberSkills
                    .AnyAsync(ms => ms.MemberId == memberId && ms.SkillId == skillId);
                if (alreadyExists)
                    throw new ArgumentException($"Member đã có SkillId {skillId}");

                var entity = new MemberSkill
                {
                    MemberId = memberId,
                    SkillId = skillId,
                    IsActive = true,
                    CreatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified)
                };
                await _unitOfWork.MemberSkillRepository.AddAsync(entity);
                created.Add(_mapper.Map<MemberSkillBM>(entity));
            }

            await _unitOfWork.SaveChangesAsync();
            await transaction.CommitAsync();
            return created;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<bool> DeleteAsync(long memberId, long skillId)
    {
        var entity = await _unitOfWork.MemberSkillRepository.GetByCompositeKeyAsync(memberId, skillId, trackChanges: true);
        if (entity == null)
            return false;
        _unitOfWork.MemberSkillRepository.Delete(entity);
        await _unitOfWork.SaveChangesAsync();
        return true;
    }

    public async Task<MemberSkillBM> ActivateAsync(long memberId, long skillId)
    {
        var entity = await _unitOfWork.MemberSkillRepository.GetByCompositeKeyAsync(memberId, skillId, trackChanges: true);
        if (entity == null)
            return null;
        entity.IsActive = true;
        _unitOfWork.MemberSkillRepository.Update(entity);
        await _unitOfWork.SaveChangesAsync();
        return _mapper.Map<MemberSkillBM>(entity);
    }

    public async Task<MemberSkillBM> DeactivateAsync(long memberId, long skillId)
    {
        var entity = await _unitOfWork.MemberSkillRepository.GetByCompositeKeyAsync(memberId, skillId, trackChanges: true);
        if (entity == null)
            return null;
        entity.IsActive = false;
        _unitOfWork.MemberSkillRepository.Update(entity);
        await _unitOfWork.SaveChangesAsync();
        return _mapper.Map<MemberSkillBM>(entity);
    }

    public async Task ActivateManyAsync(long memberId, IEnumerable<long> skillIds)
    {
        var idList = skillIds?.Distinct().ToList() ?? new List<long>();
        if (idList.Count == 0)
            return;
        var entities = await _unitOfWork.DbContext.MemberSkills
            .Where(ms => ms.MemberId == memberId && idList.Contains(ms.SkillId))
            .ToListAsync();
        foreach (var e in entities)
        {
            e.IsActive = true;
            _unitOfWork.MemberSkillRepository.Update(e);
        }
        if (entities.Count > 0)
            await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeactivateManyAsync(long memberId, IEnumerable<long> skillIds)
    {
        var idList = skillIds?.Distinct().ToList() ?? new List<long>();
        if (idList.Count == 0)
            return;
        var entities = await _unitOfWork.DbContext.MemberSkills
            .Where(ms => ms.MemberId == memberId && idList.Contains(ms.SkillId))
            .ToListAsync();
        foreach (var e in entities)
        {
            e.IsActive = false;
            _unitOfWork.MemberSkillRepository.Update(e);
        }
        if (entities.Count > 0)
            await _unitOfWork.SaveChangesAsync();
    }
}
