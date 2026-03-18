namespace STOMS.Service.Common
{
    /// <summary>
    /// AuditLogs.entity_type (SMALLINT):
    /// 1 - ASSIGNMENT
    /// 2 - ATTENDANCE
    /// 3 - AUTH SESSION
    /// 4 - BORROWING
    /// 5 - CATEGORY
    /// 6 - COURSE
    /// 7 - EQUIPMENT
    /// 8 - EQUIPMENT BORROWING
    /// 9 - RESERVATION
    /// 10 - EVENT
    /// 11 - USER
    /// 12 - MEMBER
    /// 13 - REQUEST
    /// 14 - ROLE
    /// 15 - SESSION
    /// 16 - SKILL
    /// 17 - SUBJECT SESSION
    /// 18 - SUBJECT
    /// 19 - TASK REPORT
    /// 20 - TEAM
    /// 21 - TOPIC
    /// 22 - TRANSACTION
    /// </summary>
    public enum AuditEntityType : short
    {
        Assignment = 1,
        Attendance = 2,
        AuthSession = 3,
        Borrowing = 4,
        Category = 5,
        Course = 6,
        Equipment = 7,
        Reservation = 8,
        Event = 9,
        User = 10,
        Member = 11,
        Request = 12,
        Role = 13,
        Session = 14,
        Skill = 15,
        SubjectSession = 16,
        Subject = 17,
        TaskReport = 18,
        Team = 19,
        Topic = 20,
        Transaction = 21
    }
}

