using AutoMapper;
using AutoMapper.Execution;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations;

public class MemberSkillService : IMemberSkillService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly INotificationService _notificationService;

    public MemberSkillService(IUnitOfWork unitOfWork, IMapper mapper, INotificationService notificationService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _notificationService = notificationService;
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
            throw new NotFoundException("Member không tồn tại");

        var skillExists = await _unitOfWork.SkillRepository.GetByIdAsync(model.SkillId) != null;
        if (!skillExists)
            throw new NotFoundException("Skill không tồn tại");

        var existing = await _unitOfWork.MemberSkillRepository.GetByCompositeKeyAsync(model.MemberId, model.SkillId);
        if (existing != null)
            throw new ArgumentException("MemberSkill đã tồn tại với cặp MemberId và SkillId này");

        var entity = new MemberSkill
        {
            MemberId = model.MemberId,
            SkillId = model.SkillId,
            IsActive = true,
            CreatedAt = VietnamTimeHelper.Now()
        };
        await _unitOfWork.MemberSkillRepository.AddAsync(entity);
        await _unitOfWork.SaveChangesAsync();
        return _mapper.Map<MemberSkillBM>(entity);
    }

    public async Task<IReadOnlyList<MemberSkillBM>> AssignSkillsForMemberAsync(long memberId, IEnumerable<long> skillIds, long actorMemberId)
    {
        var skillIdList = skillIds?.Distinct().ToList() ?? new List<long>();
        if (skillIdList.Count == 0)
            return Array.Empty<MemberSkillBM>();

        var memberExists = await _unitOfWork.MemberRepository.GetByIdAsync(memberId);
        if (memberExists == null)
            throw new NotFoundException("Member không tồn tại");

        var actor = await _unitOfWork.MemberRepository.GetByIdAsync(actorMemberId);
        var actorName = actor?.FullName ?? "Unknown";

        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        try
        {
            var created = new List<MemberSkillBM>();
            var addedSkillsLog = new List<string>();

            foreach (var skillId in skillIdList)
            {
                var skillExists = await _unitOfWork.SkillRepository.GetByIdAsync(skillId);
                if (skillExists == null)
                    throw new NotFoundException($"SkillId {skillId} không tồn tại");

                var alreadyExists = await _unitOfWork.MemberSkillRepository.ExistsAsync(memberId, skillId);
                if (alreadyExists)
                    continue;

                var entity = new MemberSkill
                {
                    MemberId = memberId,
                    SkillId = skillId,
                    IsActive = true,
                    CreatedAt = VietnamTimeHelper.Now()
                };
                await _unitOfWork.MemberSkillRepository.AddAsync(entity);
                created.Add(_mapper.Map<MemberSkillBM>(entity));
                addedSkillsLog.Add(skillExists.SkillName);

            }

            // ===== AUDIT LOG =====
            var skillsText = string.Join(", ", addedSkillsLog);
            await _unitOfWork.AuditLogRepository.AddAuditLogAsync(
                actor.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                (short)AuditEntityType.Member,
                "ADD_MEMBER_SKILLS",
                $"{actorName} đã gán các kỹ năng [{skillsText}] cho member {memberExists.FullName} (ID: {memberId})",
                memberId
            );

            // ===== SEND NOTIFICATION =====
            await _notificationService.SendPushToMembersAsync(
                memberIds: new List<long> { memberId },
                type: "SKILL",
                title: "Bạn vừa được gán kỹ năng mới",
                message: $"{actorName} đã gán cho bạn các kỹ năng mới: [{skillsText}]. Hãy vào kiểm tra thông tin kỹ năng!"
            );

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

    public async Task ActivateManyAsync(long memberId, IEnumerable<long> skillIds, long actorMemberId)
    {
        var idList = skillIds?.Distinct().ToList() ?? new List<long>();
        if (idList.Count == 0) return;

        // Lấy skill của member từ repository
        var entities = await _unitOfWork.MemberSkillRepository.GetManyAsync(memberId, idList);

        // Chỉ lấy những skill đang inactive
        var toActivate = entities.Where(ms => !ms.IsActive).ToList();
        if (!toActivate.Any()) return; // không có gì thay đổi → không log, không noti

        var now = VietnamTimeHelper.Now();
        foreach (var e in toActivate)
        {
            e.IsActive = true;
            _unitOfWork.MemberSkillRepository.Update(e);
        }

        await _unitOfWork.SaveChangesAsync();

        // ===== AUDIT LOG =====
        var actor = await _unitOfWork.MemberRepository.GetByIdAsync(actorMemberId);
        var actorName = actor?.FullName ?? "Unknown";

        var member = await _unitOfWork.MemberRepository.GetByIdAsync(memberId);
        var memberName = member?.FullName ?? "Unknown";

        var skillsText = string.Join(", ", toActivate.Select(ms => ms.Skill.SkillName));
        await _unitOfWork.AuditLogRepository.AddAuditLogAsync(
            actorMemberId,
            (short)AuditEntityType.Member,
            "ACTIVATE_MEMBER_SKILLS",
            $"{actorName} đã kích hoạt các kỹ năng [{skillsText}] cho nhân sự {memberName} (ID: {memberId})",
            memberId
        );

        // ===== NOTIFICATION =====
        await _notificationService.SendPushToMembersAsync(
            memberIds: new List<long> { memberId },
            type: "SKILL",
            title: "Kỹ năng của bạn đã được kích hoạt",
            message: $"{actorName} đã kích hoạt các kỹ năng mới cho bạn: [{skillsText}]. Hãy vào kiểm tra thông tin kỹ năng!"
        );
    }

    public async Task DeactivateManyAsync(long memberId, IEnumerable<long> skillIds, long actorMemberId)
    {
        var idList = skillIds?.Distinct().ToList() ?? new List<long>();
        if (idList.Count == 0) return;

        // Lấy skill của member từ repository
        var entities = await _unitOfWork.MemberSkillRepository.GetManyAsync(memberId, idList);

        // Chỉ lấy những skill đang active
        var toDeactivate = entities.Where(ms => ms.IsActive).ToList();
        if (!toDeactivate.Any()) return; // không có gì thay đổi → không log, không noti

        var now = VietnamTimeHelper.Now();
        foreach (var e in toDeactivate)
        {
            e.IsActive = false;
            _unitOfWork.MemberSkillRepository.Update(e);
        }

        await _unitOfWork.SaveChangesAsync();

        // ===== AUDIT LOG =====
        var actor = await _unitOfWork.MemberRepository.GetByIdAsync(actorMemberId);
        var actorName = actor?.FullName ?? "Unknown";

        var member = await _unitOfWork.MemberRepository.GetByIdAsync(memberId);
        var memberName = member?.FullName ?? "Unknown";

        var skillsText = string.Join(", ", toDeactivate.Select(ms => ms.Skill.SkillName));
        await _unitOfWork.AuditLogRepository.AddAuditLogAsync(
            actorMemberId,
            (short)AuditEntityType.Member,
            "DEACTIVATE_MEMBER_SKILLS",
            $"{actorName} đã hủy kích hoạt các kỹ năng [{skillsText}] của nhân sự {memberName} (ID: {memberId})",
            memberId
        );

        // ===== NOTIFICATION =====
        await _notificationService.SendPushToMembersAsync(
            memberIds: new List<long> { memberId },
            type: "SKILL",
            title: "Kỹ năng của bạn đã bị hủy kích hoạt",
            message: $"{actorName} đã hủy kích hoạt các kỹ năng cho bạn: [{skillsText}]. Hãy vào kiểm tra thông tin kỹ năng!"
        );
    }
}
