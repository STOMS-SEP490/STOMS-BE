using System;
using System.Collections.Generic;

namespace STOMS.API.Models.ResponseModel;

/// <summary>
/// Response trả về khi isConfirmed = false: chứa thông tin cảnh báo về khả năng đáp ứng nhân viên
/// </summary>
public class RequestApprovalWarningResponse
{
    public long RequestId { get; set; }
    public string RequestCode { get; set; }
    public string RequestName { get; set; }
    public List<SessionStaffWarningResponse> SessionWarnings { get; set; }
}

/// <summary>
/// Cảnh báo cho từng session về khả năng đáp ứng nhân viên
/// </summary>
public class SessionStaffWarningResponse
{
    public long SessionId { get; set; }
    public int SessionNo { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public string Location { get; set; }
    
    public int TeachersRequired { get; set; }
    public int TasRequired { get; set; }
    
    /// <summary>
    /// Số giảng viên khả dụng
    /// </summary>
    public int AvailableTeacherCount { get; set; }
    
    /// <summary>
    /// Số trợ giảng khả dụng (tổng từ tất cả teams)
    /// </summary>
    public int AvailableTaCount { get; set; }
    
    /// <summary>
    /// Có đủ nhân viên để đáp ứng yêu cầu hay không
    /// </summary>
    public bool CanFulfillRequirement { get; set; }
    
    /// <summary>
    /// Thông báo cảnh báo tổng quan
    /// </summary>
    public string WarningMessage { get; set; }
}
