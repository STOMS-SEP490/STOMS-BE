

    using STOMS.Repository.Models;

    namespace STOMS.API.Models.ResponseModel;

    public class TeamResponse
    {
        public long TeamId { get; set; }

        public string TeamName { get; set; }

        public DateTime? CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public long? LeaderMemberId { get; set; }

        public string LeaderMemberName { get; set; }
        public int TotalMembers { get; set; }

        public IReadOnlyList<TeamSessionResponse> TeamSessions { get; set; }
        public IReadOnlyList<TeamTopicResponse> TeamTopics { get; set; } 

    }

    public class TeamDetailResponse
    {
        public long TeamId { get; set; }

        public string TeamName { get; set; }
        public DateTime? CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public long? LeaderMemberId { get; set; }

        public string LeaderMemberName { get; set; }

        public int TotalMembers { get; set; }
        public List<TeamMemberItem> Members { get; set; }

        public List<TeamTopicItem> Topics { get; set; }
    }

    public class TeamMemberItem
    {
        public long MemberId { get; set; }

        public long UserId { get; set; }
        public long RoleId { get; set; }

        public long? TeamId { get; set; }

        public string AvatarUrl { get; set; }

        public string FullName { get; set; }

        public string Phone { get; set; }

        public string Address { get; set; }

        public string Cin { get; set; }

        public string BankCode { get; set; }

        public string BankName { get; set; }

        public string TaxNumber { get; set; }

        public string Email { get; set; }
        public List<MemberSkillItem> Skills { get; set; } = new List<MemberSkillItem>();

    }

    public class TeamTopicItem
    {
        public long TopicId { get; set; }

        public string TopicName { get; set; }
    }

    public class MemberSkillItem
    {
        public long SkillId { get; set; }

        public string SkillName { get; set; }

        public bool IsActive { get; set; }

    }