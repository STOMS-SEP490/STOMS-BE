using System.ComponentModel.DataAnnotations.Schema;
using System.Collections.Generic;

namespace STOMS.Repository.Models;

/// <summary>
/// Extended filter properties for Request - không map DB, chỉ dùng khi filter.
/// </summary>
public partial class Request
{
    [NotMapped]
    public List<string>? Statuses { get; set; }
}
