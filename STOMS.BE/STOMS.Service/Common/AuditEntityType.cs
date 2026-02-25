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
        EquipmentBorrowing = 8,
        Reservation = 9,
        Event = 10,
        User = 11,
        Member = 12,
        Request = 13,
        Role = 14,
        Session = 15,
        Skill = 16,
        SubjectSession = 17,
        Subject = 18,
        TaskReport = 19,
        Team = 20,
        Topic = 21,
        Transaction = 22
    }
}

