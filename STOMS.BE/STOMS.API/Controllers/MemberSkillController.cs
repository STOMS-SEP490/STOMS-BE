using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

namespace STOMS.API.Controllers;

[ApiController]
[Route("api/member-skills")]
public class MemberSkillController : ControllerBase
{
    private readonly IMemberSkillService _service;
    private readonly IMapper _mapper;

    public MemberSkillController(IMemberSkillService service, IMapper mapper)
    {
        _service = service;
        _mapper = mapper;
    }

    /// <summary>Lọc phân trang theo MemberId, SkillId (tùy chọn). Chỉ trả về thông tin MemberSkill, không kèm Member và Skill.</summary>
    [HttpGet("filter")]
    public async Task<ActionResult<PagedResponse<MemberSkillResponse>>> GetFilter([FromQuery] MemberSkillFilterRequest request)
    {
        var filter = _mapper.Map<MemberSkillBM>(request);
        var paged = await _service.GetPagedFilteredAsync(filter, request.PageNumber, request.PageSize);
        var response = _mapper.Map<PagedResponse<MemberSkillResponse>>(paged);
        if (response?.Items != null)
            foreach (var item in response.Items)
            {
                item.Member = null;
                item.Skill = null;
            }
        return Ok(response);
    }

    /// <summary>Lấy theo cặp MemberId, SkillId.</summary>
    [HttpGet("{memberId:long}/{skillId:long}")]
    public async Task<ActionResult<MemberSkillResponse>> GetByCompositeKey(long memberId, long skillId)
    {
        var item = await _service.GetByCompositeKeyAsync(memberId, skillId);
        if (item == null)
            return NotFound();
        return Ok(_mapper.Map<MemberSkillResponse>(item));
    }

    /// <summary>Tạo một MemberSkill (gán 1 skill cho member).</summary>
    [HttpPost]
    public async Task<ActionResult<MemberSkillResponse>> Create([FromBody] MemberSkillCreateRequest request)
    {
        var model = _mapper.Map<MemberSkillBM>(request);
        var created = await _service.CreateAsync(model);
        var response = _mapper.Map<MemberSkillResponse>(created);
        return CreatedAtAction(
            nameof(GetByCompositeKey),
            new { memberId = response.MemberId, skillId = response.SkillId },
            response);
    }

    /// <summary>Tạo nhiều MemberSkill: gán nhiều skill cho 1 member.</summary>
    [HttpPost("bulk")]
    [Authorize(Roles = "1")]
    public async Task<ActionResult<IReadOnlyList<MemberSkillResponse>>> CreateManyForMember([FromBody] MemberSkillBulkCreateRequest request)
    {
        var memberId = GetMemberIdFromClaims();
        if (memberId == null)
            return Unauthorized("Token không chứa thông tin member");
        if (request == null)
            return BadRequest("Request không hợp lệ");
        if (request.SkillIds == null || request.SkillIds.Count == 0)
            return BadRequest("SkillIds không được rỗng");

        var created = await _service.AssignSkillsForMemberAsync(request.MemberId, request.SkillIds, memberId.Value);
        var response = created.Select(_mapper.Map<MemberSkillResponse>).ToList();
        return Ok(response);
    }

    [HttpDelete("{memberId:long}/{skillId:long}")]
    public async Task<IActionResult> Delete(long memberId, long skillId)
    {
        var ok = await _service.DeleteAsync(memberId, skillId);
        if (!ok)
            return NotFound();
        return NoContent();
    }

    //[HttpPut("{memberId:long}/{skillId:long}/activate")]
    //public async Task<ActionResult<MemberSkillResponse>> Activate(long memberId, long skillId)
    //{
    //    var result = await _service.ActivateAsync(memberId, skillId);
    //    if (result == null)
    //        return NotFound();
    //    return Ok(_mapper.Map<MemberSkillResponse>(result));
    //}

    //[HttpPut("{memberId:long}/{skillId:long}/deactivate")]
    //public async Task<ActionResult<MemberSkillResponse>> Deactivate(long memberId, long skillId)
    //{
    //    var result = await _service.DeactivateAsync(memberId, skillId);
    //    if (result == null)
    //        return NotFound();
    //    return Ok(_mapper.Map<MemberSkillResponse>(result));
    //}

    /// <summary>Bật nhiều skill của member (PUT api/member-skills/member/{memberId}/skills/activate).</summary>
    [HttpPut("member/{memberId:long}/skills/activate")]
    [Authorize(Roles = "1")]

    public async Task<IActionResult> ActivateMany(long memberId, [FromBody] MemberSkillBulkSkillIdsRequest request)
    {
        var actorMemberId = GetMemberIdFromClaims();
        if (actorMemberId == null)
            return Unauthorized("Token không chứa thông tin member");
        var skillIds = request?.SkillIds ?? new List<long>();
        if (skillIds.Count == 0)
            return BadRequest("skillIds không được rỗng");
        await _service.ActivateManyAsync(memberId, skillIds,actorMemberId.Value);
        return NoContent();
    }

    /// <summary>Tắt nhiều skill của member (PUT api/member-skills/member/{memberId}/skills/deactivate).</summary>
    [HttpPut("member/{memberId:long}/skills/deactivate")]
    [Authorize(Roles = "1")]

    public async Task<IActionResult> DeactivateMany(long memberId, [FromBody] MemberSkillBulkSkillIdsRequest request)
    {
        var actorMemberId = GetMemberIdFromClaims();
        if (actorMemberId == null)
            return Unauthorized("Token không chứa thông tin member");
        var skillIds = request?.SkillIds ?? new List<long>();
        if (skillIds.Count == 0)
            return BadRequest("skillIds không được rỗng");
        await _service.DeactivateManyAsync(memberId, skillIds,actorMemberId.Value);
        return NoContent();
    }
    private long? GetMemberIdFromClaims()
    {
        var memberClaim = User.FindFirst("memberId");
        if (memberClaim == null)
            return null;

        return long.TryParse(memberClaim.Value, out var id) ? id : null;
    }
}
