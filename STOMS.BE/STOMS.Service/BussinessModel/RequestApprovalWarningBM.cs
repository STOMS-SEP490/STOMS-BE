using System;
using System.Collections.Generic;

namespace STOMS.Service.BussinessModel;

/// <summary>
/// Business model cho cảnh báo phê duyệt request
/// </summary>
public class RequestApprovalWarningBM
{
    public long RequestId { get; set; }
    public string RequestCode { get; set; }
    public string RequestName { get; set; }
    public List<SessionStaffWarningBM> SessionWarnings { get; set; }
}

/// <summary>
/// Cảnh báo cho từng session về khả năng đáp ứng nhân viên
/// </summary>
public class SessionStaffWarningBM
{
    public long SessionId { get; set; }
    public int SessionNo { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public string Location { get; set; }
    
    public int TeachersRequired { get; set; }
    public int TasRequired { get; set; }
    
    /// <summary>
    /// Danh sách giảng viên được gợi ý (theo từng member)
    /// </summary>
    public List<SuggestedStaffBM> SuggestedTeachers { get; set; }
    
    /// <summary>
    /// Danh sách các team được gợi ý cho TAs
    /// </summary>
    public List<TeamAvailabilityBM> SuggestedTeams { get; set; }
    
    /// <summary>
    /// Có đủ nhân viên để đáp ứng yêu cầu hay không
    /// </summary>
    public bool CanFulfillRequirement { get; set; }
    
    /// <summary>
    /// Thông báo cảnh báo tổng quan
    /// </summary>
    public string WarningMessage { get; set; }
}

/// <summary>
/// Thông tin về khả năng đáp ứng của từng team
/// </summary>
public class TeamAvailabilityBM
{
    public long TeamId { get; set; }
    public string TeamName { get; set; }
    public int TotalTaCount { get; set; }
    public int AvailableTaCount { get; set; }
    public int MatchingSkillTaCount { get; set; }
    
    /// <summary>
    /// Team này có đủ TA để đáp ứng yêu cầu hay không
    /// </summary>
    public bool CanMeetRequirement { get; set; }
    
    /// <summary>
    /// Danh sách members có sẵn
    /// </summary>
    public List<MemberSuggestionItemBM> AvailableMembers { get; set; }
}
